#!/usr/bin/env bash
# Run the Unity Editor headless against the Rescue Works project and keep the log.
#
#   tools/unity_headless.sh <label> [--no-quit] <extra Unity arguments...>
#
# Examples:
#   tools/unity_headless.sh import -executeMethod RescueWorks.Editor.ProjectSetup.Bootstrap
#   tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode \
#       -testResults "$PWD/evidence/tests/editmode.xml"
#
# The log goes to .tools_dl/logs/<label>.log; the script prints the exit code and
# the compile errors / exceptions it finds in it.
set -u
LABEL="${1:-run}"
shift
EDITOR="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity}"
REPO="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$REPO/unity/RescueWorks"
LOG="$REPO/.tools_dl/logs/$LABEL.log"
QUIT=(-quit)
if [ "${1:-}" = "--no-quit" ]; then
  QUIT=()
  shift
fi
mkdir -p "$(dirname "$LOG")"
rm -f "$LOG"
"$EDITOR" -batchmode ${QUIT[@]+"${QUIT[@]}"} -projectPath "$PROJECT" "$@" -logFile "$LOG"
CODE=$?
echo "unity-exit=$CODE" >> "$LOG"
echo "[unity_headless] $LABEL exit=$CODE log=$LOG"
grep -n -E "error CS|Compilation failed|Aborting batchmode|Unhandled exception|Exception:|executeMethod|Test run (started|finished)|result=|Passed|Failed" "$LOG" \
  | grep -v -E "Licensing|Access token" | cut -c1-320 | head -n "${MAX_LINES:-60}"
exit $CODE
