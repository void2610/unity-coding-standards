#!/usr/bin/env bash
set -euo pipefail

# 作業ツリーのないブランチに切り替えても検査が残るよう .git 以下にコピーする。
src="$(cd "$(dirname "$0")/.." && pwd)/hooks/check-video.py"
if git config --get core.hooksPath >/dev/null; then
    echo 'core.hooksPath が設定済みのため共有フックを上書きしません。' >&2
    exit 1
fi
dir="$(git rev-parse --git-path hooks)"
events=(pre-commit prepare-commit-msg pre-merge-commit pre-applypatch pre-push)
marker='# unity-coding-standards video guard'
command -v python3 >/dev/null
mkdir -p "$dir"
for event in "${events[@]}"; do
    file="$dir/$event"
    if [[ -L "$file" ]] || { [[ -e "$file" ]] && ! grep -Fxq "$marker" "$file"; }; then
        echo "既存の hook は上書きできません: $file" >&2
        exit 1
    fi
done
install -m 755 "$src" "$dir/unity-check-video.py"
for event in "${events[@]}"; do
    cat > "$dir/$event" <<'EOF'
#!/bin/sh
# unity-coding-standards video guard
exec python3 "$(dirname "$0")/unity-check-video.py" "$(basename "$0")" "$@"
EOF
    chmod +x "$dir/$event"
done
