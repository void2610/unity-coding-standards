#!/usr/bin/env bash
set -euo pipefail
umask 077
fail() { echo "::error::$*" >&2; exit 1; }
scratch="${TESTFLIGHT_TEMP:?}"
[[ "$GITHUB_EVENT_NAME" == workflow_dispatch && "$GITHUB_REF" == refs/heads/main && "$UPLOAD" == true ]] ||
  fail "Only a manual dispatch on main can upload"
[[ "$(cat "$scratch/verified")" == "Verified $BUNDLE_ID ($BUILD_NUMBER)" ]] || fail "Archive not verified"

case "$SIGNING" in
  manual)
    ipa="$scratch/export/$SCHEME.ipa"
    [[ -f "$ipa" && "$ASC_KEY_ID" =~ ^[A-Z0-9]{10}$ &&
       "$ASC_ISSUER_ID" =~ ^[a-fA-F0-9-]{36}$ && -n "$ASC_KEY_P8_BASE64" ]] ||
      fail "Missing IPA or invalid App Store Connect credentials"
    key="$scratch/AuthKey_$ASC_KEY_ID.p8"
    trap 'rm -f "$key"' EXIT
    printf '%s' "$ASC_KEY_P8_BASE64" | /usr/bin/base64 -D > "$key"
    unset ASC_KEY_P8_BASE64
    /usr/bin/openssl pkey -in "$key" -noout >/dev/null
    xcrun altool --upload-app -f "$ipa" --type ios --api-key "$ASC_KEY_ID" \
      --api-issuer "$ASC_ISSUER_ID" --p8-file-path "$key"
    ;;
  automatic)
    # The logged-in self-hosted Mac uses Xcode managed signing and upload.
    python3 - "$scratch/ExportOptions.plist" "$TEAM_ID" <<'PY'
import plistlib
import sys
with open(sys.argv[1], 'wb') as options:
    plistlib.dump(dict(method="app-store-connect", destination="upload", signingStyle="automatic",
                       teamID=sys.argv[2], testFlightInternalTestingOnly=True,
                       manageAppVersionAndBuildNumber=False), options)
PY
    if ! xcodebuild -exportArchive -archivePath "$scratch/App.xcarchive" \
      -exportPath "$scratch/export" -exportOptionsPlist "$scratch/ExportOptions.plist" \
      -allowProvisioningUpdates > "$scratch/upload.log" 2>&1; then
      fail "Xcode upload failed. Check App Store Connect before attempting another upload."
    fi
    grep -Fq 'EXPORT SUCCEEDED' "$scratch/upload.log" ||
      fail "Upload outcome unknown. Check App Store Connect before retrying."
    ;;
  *) fail "Invalid signing mode" ;;
esac
echo "Apple accepted $BUNDLE_ID ($BUILD_NUMBER) for processing. Check TestFlight before retrying." | tee -a "$GITHUB_STEP_SUMMARY"
