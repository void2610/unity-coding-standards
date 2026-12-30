#!/usr/bin/env bash
# The caller supplies scratch, options, signing and fail() with set -euo pipefail.
# Use a single profile unless an extension and a separate Xcode setting are specified.
APP_PROFILE_SETTING="${APP_PROFILE_SETTING:-PROVISIONING_PROFILE}"
WIDGET_BUNDLE_ID="${WIDGET_BUNDLE_ID:-}"
WIDGET_PATH="${WIDGET_PATH:-}"
WIDGET_PROFILE_SETTING="${WIDGET_PROFILE_SETTING:-}"
keychain=""
profile_paths=()
original_keychains=()
restore_keychains=false

validate_signing_settings() {
  local identifier='^[A-Za-z_][A-Za-z0-9_]*$'
  [[ "$APP_PROFILE_SETTING" =~ $identifier ]] || fail "Invalid app profile build setting."
  if [[ -n "$WIDGET_BUNDLE_ID" ]]; then
    [[ "$WIDGET_BUNDLE_ID" == "$BUNDLE_ID".* && "$WIDGET_PATH" =~ ^PlugIns/[^/]+\.appex$ ]] ||
      fail "Invalid widget bundle ID or path."
    [[ "$WIDGET_PROFILE_SETTING" =~ $identifier && "$WIDGET_PROFILE_SETTING" != "$APP_PROFILE_SETTING" ]] ||
      fail "App and widget require distinct profile build settings."
  elif [[ -n "$WIDGET_PATH" || -n "$WIDGET_PROFILE_SETTING" ]]; then
    fail "Specifying a widget requires its bundle ID."
  fi
}

cleanup_signing() {
  : "${scratch:?}" "${options:?}"
  local path
  for path in ${profile_paths[@]+"${profile_paths[@]}"}; do rm -f "$path"; done
  if [[ "$restore_keychains" == true ]]; then
    /usr/bin/security list-keychains -d user -s ${original_keychains[@]+"${original_keychains[@]}"} >/dev/null ||
      echo "::warning::Could not restore the original keychain search list." >&2
  fi
  if [[ -n "$keychain" ]]; then /usr/bin/security delete-keychain "$keychain" >/dev/null 2>&1 || true; fi
  rm -f "$scratch"/distribution.p12 "$scratch"/{app,widget}.{mobileprovision,plist} "$options"
}

setup_signing() {
  local name pass entry search_list identities certificate part uuids var profile
  local parts=(app) profiles=()
  validate_signing_settings
  [[ "$UPLOAD" == true ]] || fail "Manual signing requires an upload."
  for name in APPLE_TEAM_ID IOS_DISTRIBUTION_P12_BASE64 IOS_DISTRIBUTION_P12_PASSWORD \
    IOS_APP_PROFILE_BASE64; do
    [[ -n "${!name:-}" ]] || fail "Set $name before requesting a TestFlight upload."
  done
  printf '%s' "$IOS_DISTRIBUTION_P12_BASE64" | /usr/bin/base64 -D > "$scratch/distribution.p12"
  printf '%s' "$IOS_APP_PROFILE_BASE64" | /usr/bin/base64 -D > "$scratch/app.mobileprovision"
  if [[ -n "$WIDGET_BUNDLE_ID" ]]; then
    [[ -n "${IOS_WIDGET_PROFILE_BASE64:-}" ]] || fail "Set IOS_WIDGET_PROFILE_BASE64 for the widget."
    parts+=(widget)
    printf '%s' "$IOS_WIDGET_PROFILE_BASE64" | /usr/bin/base64 -D > "$scratch/widget.mobileprovision"
  fi
  unset IOS_DISTRIBUTION_P12_BASE64 IOS_APP_PROFILE_BASE64 IOS_WIDGET_PROFILE_BASE64
  pass="$(/usr/bin/openssl rand -hex 32)"
  search_list="$(/usr/bin/security list-keychains -d user)"
  while IFS= read -r entry; do
    if [[ "$entry" =~ \"([^\"]+)\" ]]; then original_keychains+=("${BASH_REMATCH[1]}"); fi
  done <<< "$search_list"
  restore_keychains=true
  keychain="$scratch/signing.keychain-db"
  /usr/bin/security create-keychain -p "$pass" "$keychain"
  /usr/bin/security set-keychain-settings -lut 3600 "$keychain"
  /usr/bin/security unlock-keychain -p "$pass" "$keychain"
  /usr/bin/security import "$scratch/distribution.p12" -k "$keychain" -f pkcs12 \
    -P "$IOS_DISTRIBUTION_P12_PASSWORD" -T /usr/bin/codesign -T /usr/bin/security >/dev/null
  unset IOS_DISTRIBUTION_P12_PASSWORD
  rm -f "$scratch/distribution.p12"
  /usr/bin/security set-key-partition-list -S apple-tool:,apple:,codesign: -s -k "$pass" "$keychain" >/dev/null
  unset pass
  /usr/bin/security list-keychains -d user -s "$keychain" ${original_keychains[@]+"${original_keychains[@]}"}
  identities="$(/usr/bin/security find-identity -v -p codesigning "$keychain" |
    awk '/^[[:space:]]*[0-9]+\)/ { if ($3 == "\"Apple" && $4 == "Distribution:") print $2; else print "unexpected"; }')"
  [[ "$identities" =~ ^[0-9A-F]{40}$ ]] || fail "P12 must contain exactly one valid Apple Distribution signing identity."
  certificate="$identities"

  for part in "${parts[@]}"; do
    /usr/bin/security cms -D -i "$scratch/$part.mobileprovision" -o "$scratch/$part.plist"
    profiles+=("$scratch/$part.plist")
  done
  uuids="$(python3 "$GITHUB_ACTION_PATH/signing.py" "$APPLE_TEAM_ID" "$certificate" "$options" \
    "${profiles[@]}")"
  app_uuid="${uuids%%$'\n'*}"
  widget_uuid="${uuids##*$'\n'}"
  profile_dir="$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles"
  mkdir -p "$profile_dir"
  for part in "${parts[@]}"; do
    var="${part}_uuid"
    profile="$profile_dir/${!var}.mobileprovision"
    [[ ! -e "$profile" && ! -L "$profile" ]] || fail "Refusing to overwrite an existing provisioning profile."
    profile_paths+=("$profile")
    cp "$scratch/$part.mobileprovision" "$profile"
  done
  signing=(DEVELOPMENT_TEAM="$APPLE_TEAM_ID" CODE_SIGN_STYLE=Manual CODE_SIGN_IDENTITY="$certificate"
    OTHER_CODE_SIGN_FLAGS="--keychain $keychain" "$APP_PROFILE_SETTING=$app_uuid")
  if [[ -n "$WIDGET_BUNDLE_ID" ]]; then
    signing+=("$WIDGET_PROFILE_SETTING=$widget_uuid")
  fi
}

verify_signed_bundle() {
  local bundle="$1" uuid="$2"
  /usr/bin/codesign --verify --strict "$bundle"
  /usr/bin/cmp -s "$bundle/embedded.mobileprovision" "$profile_dir/$uuid.mobileprovision" ||
    fail "Archive did not embed the expected profile for $bundle."
}

verify_signing() {
  # The workflow has already checked the app's bundle ID and build number.
  local app="$1" widget="$1/$WIDGET_PATH"
  validate_signing_settings
  if [[ -n "$WIDGET_BUNDLE_ID" ]]; then
    [[ -f "$widget/Info.plist" ]] || fail "Missing widget."
    [[ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$widget/Info.plist")" == "$WIDGET_BUNDLE_ID" ]] ||
      fail "Unexpected widget bundle identifier."
    [[ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$widget/Info.plist")" == "$BUILD_NUMBER" ]] ||
      fail "Widget build number mismatch."
  fi
  if [[ "$UPLOAD" == true ]]; then
    verify_signed_bundle "$app" "$app_uuid"
    if [[ -n "$WIDGET_BUNDLE_ID" ]]; then verify_signed_bundle "$widget" "$widget_uuid"; fi
  fi
}
