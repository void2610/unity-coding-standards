#!/bin/bash
# Unity (Mono) が書き出した Mac 版に署名し、Apple の公証を通す。通ると、渡した .app が公証済みの物に置き換わる
#
# 使い方: notarize-mac-app.sh <.app のパス> <チームの番号> [--rehearse]
#   --rehearse  手元の開発用の署名で同じ手順を通す。Apple へは何も送らない
#
# Xcode に登録したアカウントを使う。Developer ID の証明書が無ければ、Xcode が 1 つ作る (取り消しは Apple への申請が要る)
set -euo pipefail

app="${1:?.app のパスを渡してください}"
team="${2:?チームの番号を渡してください}"
method=developer-id
destination=upload
if [ "${3:-}" = "--rehearse" ]; then
  method=debugging
  destination=export
fi

name="$(basename "$app")"
work="$(mktemp -d)"
trap 'find "$work" -delete' EXIT
archive="$work/app.xcarchive"
target="$archive/Products/Applications/$name"
mkdir -p "$(dirname "$target")"
ditto "$app" "$target"
# 配信の台本は *.pdb を上げない。入れたまま署名すると、届いた先では中身が欠けて署名が壊れる
find "$target" -name '*.pdb' -delete

info() { /usr/libexec/PlistBuddy -c "Print :$1" "$target/Contents/Info.plist"; }

# 権限は、使う所のある物だけにする
#   disable-library-validation       Steam が、自分の重ね表示の部品を読み込ませる
#   allow-dyld-environment-variables 同上。環境変数で読み込ませる
#   allow-jit                        Mono が、動かしながら機械語を作る
cat > "$work/app.entitlements" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>com.apple.security.cs.disable-library-validation</key><true/>
  <key>com.apple.security.cs.allow-dyld-environment-variables</key><true/>
  <key>com.apple.security.cs.allow-jit</key><true/>
</dict>
</plist>
PLIST

# Xcode は、元の署名に付いた権限と「強化されたランタイム」の印を引き継いで署名し直すので、先に仮の署名で付けておく
# 外側の署名は中の署名を控えるため、中の部品から付ける。codesign の --deep は、部品にまで app の権限を付ける
while IFS= read -r -d '' file; do
  [ "$file" = "$target/Contents/MacOS/$(info CFBundleExecutable)" ] && continue
  if file -b "$file" | grep -q 'Mach-O'; then codesign --force --options runtime --sign - "$file"; fi
done < <(find "$target/Contents" -type f -print0)
codesign --force --options runtime --entitlements "$work/app.entitlements" --sign - "$target"

cat > "$archive/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>ApplicationProperties</key>
  <dict>
    <key>ApplicationPath</key><string>Applications/$name</string>
    <key>CFBundleIdentifier</key><string>$(info CFBundleIdentifier)</string>
    <key>CFBundleShortVersionString</key><string>$(info CFBundleShortVersionString)</string>
    <key>CFBundleVersion</key><string>$(info CFBundleVersion)</string>
    <key>SigningIdentity</key><string>-</string>
    <key>Team</key><string>$team</string>
  </dict>
  <key>ArchiveVersion</key><integer>2</integer>
  <key>CreationDate</key><date>$(date -u +%Y-%m-%dT%H:%M:%SZ)</date>
  <key>Name</key><string>${name%.app}</string>
  <key>SchemeName</key><string>${name%.app}</string>
</dict>
</plist>
PLIST

cat > "$work/options.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>method</key><string>$method</string>
  <key>destination</key><string>$destination</string>
  <key>signingStyle</key><string>automatic</string>
  <key>teamID</key><string>$team</string>
</dict>
</plist>
PLIST

export_archive=(xcodebuild -exportArchive -archivePath "$archive" -exportPath "$work/out" -exportOptionsPlist "$work/options.plist")
if [ "$method" = debugging ]; then
  "${export_archive[@]}" </dev/null
else
  "${export_archive[@]}" -allowProvisioningUpdates </dev/null
  # 公証はふつう数分で終わる。終わるまでは、取り出しが失敗する
  for _ in $(seq 60); do
    if xcodebuild -exportNotarizedApp -archivePath "$archive" -exportPath "$work/out" </dev/null; then break; fi
    sleep 30
  done
  xcrun stapler validate "$work/out/$name"
  spctl --assess --type execute --verbose=2 "$work/out/$name"
fi
codesign --verify --deep --strict "$work/out/$name"

find "$app" -delete
ditto "$work/out/$name" "$app"
echo "$method の署名を付けました: $app"
