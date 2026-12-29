#!/usr/bin/env bash
set -euo pipefail

# 同じ GitHub リポジトリを指す別 clone や一時リポジトリにも適用する。
if [[ $# != 1 || ! "$1" =~ ^[a-zA-Z0-9_-]+/[a-zA-Z0-9_.-]+$ ]]; then
    echo 'Usage: install-video-hooks-for-github.sh OWNER/REPO' >&2
    exit 2
fi
if ! git hook -h 2>&1 | grep 'hook list' >/dev/null; then
    echo 'git hook list に対応する Git が必要です。' >&2
    exit 1
fi
src="$(cd "$(dirname "$0")/.." && pwd)/hooks/check-video.py"
dir="$HOME/.config/unity-coding-standards"
config="$dir/video-hooks.gitconfig"
mkdir -p "$dir"
install -m 755 "$src" "$dir/check-video.py"
cat > "$config" <<'EOF'
[hook "unity-video-index"]
    event = pre-commit
    event = prepare-commit-msg
    event = pre-merge-commit
    event = pre-applypatch
    command = python3 \"$HOME/.config/unity-coding-standards/check-video.py\" index
[hook "unity-video-push"]
    event = pre-push
    command = python3 \"$HOME/.config/unity-coding-standards/check-video.py\" pre-push
EOF
for prefix in git@github.com: https://github.com/ ssh://git@github.com/; do
    for suffix in '' .git; do
        key="includeIf.hasconfig:remote.*.url:${prefix}$1${suffix}.path"
        if ! git config --file "$HOME/.gitconfig" --get-all "$key" | grep -Fx "$config" >/dev/null; then
            git config --file "$HOME/.gitconfig" --add "$key" "$config"
        fi
    done
done
