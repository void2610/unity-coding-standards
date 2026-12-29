#!/usr/bin/env bash
set -euo pipefail
umask 077
fail() { echo "::error::$*" >&2; exit 1; }

: "${SIGNING:?}"
scratch="${TESTFLIGHT_TEMP:?}"
archive="$scratch/App.xcarchive"
options="$scratch/ExportOptions.plist"
signing=(CODE_SIGNING_ALLOWED=NO)
[[ "$UPLOAD" == true || "$UPLOAD" == false ]] || fail "Invalid upload flag"
if [[ "$UPLOAD" == true ]]; then
  [[ "$GITHUB_EVENT_NAME" == workflow_dispatch && "$GITHUB_REF" == refs/heads/main ]] ||
    fail "Signing requires a manual dispatch on main"
fi
if [[ "$SIGNING" == manual ]]; then
  # shellcheck source=signing.sh
  source "$GITHUB_ACTION_PATH/signing.sh"
  if [[ "$UPLOAD" == true ]]; then
    trap cleanup_signing EXIT
    setup_signing
  fi
elif [[ "$SIGNING" == automatic && "$UPLOAD" == true ]]; then
  [[ "$TEAM_ID" =~ ^[A-Z0-9]{10}$ ]] || fail "Invalid development team"
  signing=(-allowProvisioningUpdates DEVELOPMENT_TEAM="$TEAM_ID" CODE_SIGN_STYLE=Automatic)
fi

# Keep arguments separate even with spaces in workspace paths. Never evaluate shell text.
extra=()
if [[ -f "$scratch/arguments" ]]; then
  while IFS= read -r setting; do
    [[ "$setting" =~ ^[A-Z][A-Z0-9_]*=.+$ ]] || fail "Invalid Xcode build setting"
    extra+=("$setting")
  done < "$scratch/arguments"
fi
if ! xcodebuild archive -project "$PROJECT" -scheme "$SCHEME" \
  -configuration Release -destination 'generic/platform=iOS' \
  -archivePath "$archive" -derivedDataPath "$scratch/DerivedData" \
  ${extra[@]+"${extra[@]}"} CURRENT_PROJECT_VERSION="$BUILD_NUMBER" "${signing[@]}" \
  > "$scratch/archive.log" 2>&1; then
  grep -E 'error:|ARCHIVE FAILED' "$scratch/archive.log" | tail -12 || true
  fail "Archive failed"
fi
apps=("$archive"/Products/Applications/*.app)
[[ ${#apps[@]} == 1 && -f "${apps[0]}/Info.plist" ]] || fail "Expected exactly one app"
app="${apps[0]}"
[[ "$(plutil -extract CFBundleIdentifier raw "$app/Info.plist")" == "$BUNDLE_ID" ]] || fail "Bundle ID mismatch"
[[ "$(plutil -extract CFBundleVersion raw "$app/Info.plist")" == "$BUILD_NUMBER" ]] || fail "Build number mismatch"
if [[ "$SIGNING" == manual ]]; then verify_signing "$app"; fi
if [[ -n "$VERIFY" ]]; then bash "$VERIFY" "$archive"; fi
if [[ "$UPLOAD" == false ]]; then
  echo "Unsigned archive verified. No upload requested."
  exit 0
fi

if [[ "$SIGNING" == manual ]]; then
  [[ "$(plutil -extract destination raw "$options")" == export &&
     "$(plutil -extract testFlightInternalTestingOnly raw "$options")" == true &&
     "$(plutil -extract manageAppVersionAndBuildNumber raw "$options")" == false ]] || fail "Unsafe export options"
  if ! xcodebuild -exportArchive -archivePath "$archive" -exportPath "$scratch/export" \
    -exportOptionsPlist "$options" > "$scratch/export.log" 2>&1; then
    fail "Internal IPA export failed"
  fi
  [[ -f "$scratch/export/$SCHEME.ipa" ]] || fail "Missing signed IPA"
fi
echo "Verified $BUNDLE_ID ($BUILD_NUMBER)" > "$scratch/verified"
