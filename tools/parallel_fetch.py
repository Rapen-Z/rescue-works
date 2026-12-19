#!/usr/bin/env python3
"""Resumable multi-connection HTTP fetch for large installer packages.

Each job keeps its existing on-disk prefix (verified against the server by
re-downloading the last 1 MiB of that prefix), downloads the remaining byte
range in fixed-size chunks over several connections, appends the chunks in
order, and finally checks the whole file against an expected MD5.

Part files live next to the target in "<name>.parts/" so an interrupted run
resumes without re-downloading finished chunks.

Usage:
  python3 -I tools/parallel_fetch.py --workers 10 --chunk-mb 32 \
      url=<url> out=<path> size=<bytes> md5=<hex> [url=... out=... size=... md5=...]
"""
import concurrent.futures
import hashlib
import os
import subprocess
import sys
import threading
import time

MIB = 1024 * 1024
UA = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15"
_lock = threading.Lock()
_done_bytes = 0


def log(msg):
    print(time.strftime("%H:%M:%S"), msg, flush=True)


def head(url):
    out = subprocess.run(["curl", "-sIL", "-m", "60", "-A", UA, url],
                         capture_output=True, text=True).stdout
    length = None
    for line in out.splitlines():
        if line.lower().startswith("content-length:"):
            length = int(line.split(":", 1)[1].strip())
    return length


def fetch_range(url, start, end, tries=10):
    """Return the bytes for [start, end] inclusive, retrying with fresh connections."""
    last = None
    for attempt in range(1, tries + 1):
        # generous per-chunk time budget: 40 s connect/TLS + 18 s per MiB
        budget = int(40 + 18 * ((end - start + 1) / MIB))
        proc = subprocess.run(
            ["curl", "-s", "--fail", "-m", str(budget), "--connect-timeout", "25",
             "-A", UA, "-r", "%d-%d" % (start, end), "--output", "-", url],
            capture_output=True)
        data = proc.stdout
        if proc.returncode == 0 and len(data) == end - start + 1:
            return data
        last = "rc=%s got=%d want=%d" % (proc.returncode, len(data), end - start + 1)
        log("  chunk %d-%d attempt %d failed (%s)" % (start, end, attempt, last))
        time.sleep(min(2 * attempt, 15))
    raise RuntimeError("chunk %d-%d failed after %d tries: %s" % (start, end, tries, last))


def chunk_worker(url, start, end, part_path):
    global _done_bytes
    if os.path.exists(part_path) and os.path.getsize(part_path) == end - start + 1:
        with _lock:
            _done_bytes += end - start + 1
        return part_path
    data = fetch_range(url, start, end)
    tmp = part_path + ".tmp"
    with open(tmp, "wb") as fh:
        fh.write(data)
    os.replace(tmp, part_path)
    with _lock:
        _done_bytes += len(data)
    return part_path


def run_job(job, pool, chunk):
    url, out, size, md5 = job["url"], job["out"], int(job["size"]), job["md5"]
    remote = head(url)
    if remote is not None and remote != size:
        raise SystemExit("remote size %s != expected %s for %s" % (remote, size, url))
    prefix = os.path.getsize(out) if os.path.exists(out) else 0
    if prefix > size:
        raise SystemExit("existing file %s is larger than expected" % out)
    if prefix == size:
        log("already complete: %s" % out)
        return prefix, []
    if prefix >= MIB:
        tail = fetch_range(url, prefix - MIB, prefix - 1, tries=3)
        with open(out, "rb") as fh:
            fh.seek(prefix - MIB)
            local = fh.read(MIB)
        if local != tail:
            raise SystemExit("existing prefix of %s does not match the server; delete it and retry" % out)
        log("prefix verified: %s (%d bytes)" % (os.path.basename(out), prefix))
    parts_dir = out + ".parts"
    os.makedirs(parts_dir, exist_ok=True)
    futures = []
    for start in range(prefix, size, chunk):
        end = min(start + chunk, size) - 1
        futures.append(pool.submit(chunk_worker, url, start, end,
                                   os.path.join(parts_dir, "%012d.part" % start)))
    log("queued %d chunks for %s (%.0f MB remaining)" % (len(futures), os.path.basename(out), (size - prefix) / MIB))
    return prefix, futures


def main(argv):
    opts = {"workers": "10", "chunk-mb": "32"}
    jobs = []
    for arg in argv:
        if arg.startswith("--"):
            continue
        key, _, value = arg.partition("=")
        if key in ("url", "out", "size", "md5"):
            if key == "url":
                jobs.append({})
            jobs[-1][key] = value
        else:
            opts[key] = value
    for job in jobs:
        if len(job) != 4:
            raise SystemExit(__doc__)
    workers = int(opts["workers"])
    chunk = int(opts["chunk-mb"]) * MIB
    pool = concurrent.futures.ThreadPoolExecutor(max_workers=workers)
    submitted = []
    for job in jobs:
        prefix, futures = run_job(job, pool, chunk)
        submitted.append((job, prefix, futures))

    # progress loop while all chunks are in flight
    pending = [f for _, _, fs in submitted for f in fs]
    last_bytes, last_time = 0, time.time()
    while True:
        done, not_done = concurrent.futures.wait(pending, timeout=30,
                                                 return_when=concurrent.futures.FIRST_EXCEPTION)
        if any(f.exception() for f in done):
            for f in done:
                if f.exception():
                    raise SystemExit("download failed: %s" % f.exception())
        now = time.time()
        rate = (_done_bytes - last_bytes) / max(now - last_time, 1e-6) / MIB
        last_bytes, last_time = _done_bytes, now
        total = sum(int(j["size"]) for j, _, _ in submitted)
        left = total - sum(p for _, p, _ in submitted) - _done_bytes
        log("progress %.0f/%.0f MB  %.2f MB/s  eta %.0f min" % (
            (total - left) / MIB, total / MIB, rate, left / MIB / rate / 60 if rate > 0.01 else -1))
        if not not_done:
            break
        pending = not_done

    # assemble in order and verify
    ok = True
    for job, prefix, futures in submitted:
        out = job["out"]
        if not futures:
            continue
        with open(out, "r+b") as fh:
            fh.truncate(prefix)
            fh.seek(prefix)
            for f in futures:
                part = f.result()
                with open(part, "rb") as pf:
                    while True:
                        block = pf.read(8 * MIB)
                        if not block:
                            break
                        fh.write(block)
        h = hashlib.md5()
        with open(out, "rb") as fh:
            for block in iter(lambda: fh.read(16 * MIB), b""):
                h.update(block)
        digest = h.hexdigest()
        good = digest == job["md5"] and os.path.getsize(out) == int(job["size"])
        ok = ok and good
        log("VERIFY %s size=%d md5=%s expected=%s -> %s" % (
            os.path.basename(out), os.path.getsize(out), digest, job["md5"], "OK" if good else "MISMATCH"))
        if good:
            parts_dir = out + ".parts"
            for name in os.listdir(parts_dir):
                os.remove(os.path.join(parts_dir, name))
            os.rmdir(parts_dir)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
