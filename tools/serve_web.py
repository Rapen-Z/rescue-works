#!/usr/bin/env python3
"""Static HTTP server for a Unity WebGL build, for local smoke tests.

Unity's Brotli/Gzip builds are shipped as *.br / *.gz files that the browser only
decodes when the server sends the matching Content-Encoding header (this is exactly
how CrazyGames serves them). Plain `python -m http.server` does not, so the build
fails to start there. This server:

- serves <name>.br / <name>.gz with Content-Encoding and the MIME type of the inner file
  (application/wasm for the WebAssembly module, which Unity's loader needs to stream-compile)
- answers a request for the un-suffixed name with the compressed file as well
- sends no-store so every test run measures a cold load
- appends one JSON line per request to a log file (path, status, bytes, ms) so the
  initial download and total transfer can be reported from real traffic
- keeps serving while the build directory is deleted and rebuilt underneath it

Usage:
  python3 -I tools/serve_web.py <build_dir> --port 8080 [--log evidence/logs/web_requests.jsonl]
"""
import argparse
import http.server
import json
import os
import socketserver
import sys
import threading
import time

MIME = {
    ".js": "application/javascript",
    ".mjs": "application/javascript",
    ".wasm": "application/wasm",
    ".data": "application/octet-stream",
    ".json": "application/json",
    ".html": "text/html; charset=utf-8",
    ".png": "image/png",
    ".jpg": "image/jpeg",
    ".svg": "image/svg+xml",
    ".css": "text/css",
    ".ico": "image/x-icon",
    ".txt": "text/plain; charset=utf-8",
    ".symbols.json": "application/json",
}
ENCODINGS = {".br": "br", ".gz": "gzip"}


def content_type(name):
    if name.endswith(".symbols.json"):
        return MIME[".symbols.json"]
    root, ext = os.path.splitext(name)
    if ext in ENCODINGS:
        # <file>.wasm.br: the type is the inner file's. Unity's loader needs
        # application/wasm to compile the module while it streams.
        root, ext = os.path.splitext(root)
    return MIME.get(ext, "application/octet-stream")


class Handler(http.server.SimpleHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    log_path = None
    log_lock = threading.Lock()
    root = "."
    # close an idle keep-alive connection (a browser tab left open) after this many seconds
    timeout = 120

    def __init__(self, *args, **kwargs):
        # Serve from the stored path instead of chdir-ing into it: a rebuild deletes and
        # recreates the build directory, and a server whose working directory vanished
        # would reset every connection until restarted.
        kwargs["directory"] = Handler.root
        super().__init__(*args, **kwargs)

    def log_message(self, fmt, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), fmt % args))

    def resolve(self):
        """Return (path on disk, content-encoding or None) for the request path."""
        clean = self.path.split("?", 1)[0].split("#", 1)[0]
        clean = clean.replace("\\", "/")
        parts = [p for p in clean.split("/") if p and p not in (".", "..")]
        base = os.path.join(self.directory, *parts) if parts else self.directory + os.sep
        if base.endswith(os.sep) or os.path.isdir(base):
            base = os.path.join(base, "index.html")
        root, ext = os.path.splitext(base)
        if ext in ENCODINGS:
            if os.path.isfile(base):
                return base, ENCODINGS[ext]
            return base, None
        for suffix, enc in ((".br", "br"), (".gz", "gzip")):
            if os.path.isfile(base + suffix):
                return base + suffix, enc
        if os.path.isfile(base):
            return base, None
        return base, None

    def send_head(self):
        started = time.time()
        path, enc = self.resolve()
        size = 0
        status = 200
        if enc is None and not os.path.isfile(path):
            status = 404
            self.send_error(404, "Not Found")
            self.record(status, size, started)
            return None
        try:
            f = open(path, "rb")
        except OSError:
            status = 404
            self.send_error(404, "Not Found")
            self.record(status, size, started)
            return None
        fs = os.fstat(f.fileno())
        size = fs.st_size
        self.send_response(200)
        self.send_header("Content-Type", content_type(path))
        self.send_header("Content-Length", str(fs.st_size))
        self.send_header("Last-Modified", self.date_time_string(fs.st_mtime))
        self.send_header("Cache-Control", "no-store")
        if enc:
            self.send_header("Content-Encoding", enc)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.end_headers()
        self.record(status, size, started)
        return f

    def record(self, status, size, started):
        if not Handler.log_path:
            return
        line = {
            "t": round(time.time(), 3),
            "method": self.command,
            "path": self.path,
            "status": status,
            "bytes": size,
            "ms": round((time.time() - started) * 1000.0, 2),
        }
        with Handler.log_lock:
            with open(Handler.log_path, "a", encoding="utf-8") as fh:
                fh.write(json.dumps(line) + "\n")


class Server(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True
    allow_reuse_address = True


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("build_dir")
    ap.add_argument("--port", type=int, default=8080)
    ap.add_argument("--bind", default="127.0.0.1")
    ap.add_argument("--log", default="")
    args = ap.parse_args(argv)
    root = os.path.abspath(args.build_dir)
    if not os.path.isfile(os.path.join(root, "index.html")):
        print("no index.html in %s" % root, file=sys.stderr)
        return 2
    Handler.root = root
    Handler.log_path = os.path.abspath(args.log) if args.log else None
    httpd = Server((args.bind, args.port), Handler)
    print("serving %s at http://%s:%d/  (log: %s)" % (root, args.bind, args.port, Handler.log_path or "off"), flush=True)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        httpd.server_close()
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
