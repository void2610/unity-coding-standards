#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 2 || ! "$1" =~ ^[0-9]+$ || ! -f "$2" ]]; then
    echo 'Usage: attach-pr-video.sh <PR番号> <動画ファイル>' >&2
    exit 2
fi
# 他のアップロード先に切り替えない。失敗時の自動再試行は重複添付になるため行わない。
exec gh pr edit "$1" --attach "$2"
