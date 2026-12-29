#!/usr/bin/env bash
set -euo pipefail
umask 077

case "$SIGNING" in
  manual|automatic) ;;
  *) echo "::error::Unknown signing mode"; exit 1 ;;
esac
case "$UPLOAD" in
  true)
    [[ "$GITHUB_EVENT_NAME" == workflow_dispatch && "$GITHUB_REF" == refs/heads/main ]] || exit 1
    ;;
  false)
    python3 "$GITHUB_ACTION_PATH/test_signing.py"
    export BUILD_NUMBER="${BUILD_NUMBER:-$GITHUB_RUN_NUMBER.$GITHUB_RUN_ATTEMPT}"
    ;;
  *) exit 1 ;;
esac
if [[ -n "$PREPARE" ]]; then
  bash "$PREPARE"
fi
if [[ -f "$TESTFLIGHT_TEMP/build-number" ]]; then
  BUILD_NUMBER="$(cat "$TESTFLIGHT_TEMP/build-number")"
fi
if ! [[ "$BUILD_NUMBER" =~ ^[1-9][0-9]*(\.[1-9][0-9]*)?$ ]]; then
  echo "::error::Missing or invalid build number"
  exit 1
fi
echo "BUILD_NUMBER=$BUILD_NUMBER" >> "$GITHUB_ENV"
echo "Building $BUNDLE_ID ($BUILD_NUMBER)"
