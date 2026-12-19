#!/bin/bash
# Load a page in a separate headless Chrome and collect what it prints to the console,
# including the browser's own WebGL validation messages ("WebGL: INVALID_OPERATION: ...").
#
# Usage: web_console.sh <url> <seconds> <logfile> [width] [height]
# Uses a private profile directory, so the user's running Chrome is not touched.
set -u
URL="$1"
SECONDS_TO_RUN="$2"
LOG="$3"
W="${4:-1280}"
H="${5:-720}"
CHROME="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
PROFILE="$(mktemp -d /tmp/rw_headless_chrome.XXXXXX)"

rm -f "$LOG"
"$CHROME" --headless=new --user-data-dir="$PROFILE" --no-first-run --no-default-browser-check \
  --enable-logging=stderr --v=0 --window-size="$W,$H" --hide-scrollbars \
  --autoplay-policy=no-user-gesture-required --mute-audio \
  "$URL" > "$LOG" 2>&1 &
PID=$!
sleep "$SECONDS_TO_RUN"
kill "$PID" 2>/dev/null
sleep 1
kill -9 "$PID" 2>/dev/null
rm -rf "$PROFILE"
echo "console lines: $(grep -c 'CONSOLE' "$LOG")  (log: $LOG)"
