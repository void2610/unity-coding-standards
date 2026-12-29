#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
export GIT_CONFIG_NOSYSTEM=1 GIT_CONFIG_GLOBAL=/dev/null HOME="$tmp"
git init -q --bare "$tmp/remote"
git init -q "$tmp/work"
cd "$tmp/work"
git config user.name test
git config user.email test@example.invalid
git remote add origin "$tmp/remote"

reject() {
    if "$@" >"$tmp/log" 2>&1 || ! grep -q 'gh pr edit .* --attach' "$tmp/log"; then
        cat "$tmp/log" >&2
        echo "expected rejection: $*" >&2
        exit 1
    fi
}

# 動画の実データは使わない。フック導入前からあるファイルを空のテキストで再現する。
touch existing.mp4
git add existing.mp4
git commit -qm baseline
git push -q origin HEAD:main
"$root/scripts/install-video-hooks.sh"
"$root/scripts/install-video-hooks.sh"
touch '普通のファイル.txt'
git add .
git commit -qm normal
git push -q origin HEAD:main
git rm -q existing.mp4
git commit -qm delete
bad=$'title\n demo.Mp4'
touch "$bad"
git add .
reject git commit -qm video
reject git commit --no-verify -qm video
git rm -qf "$bad"
printf '\000\000\000\030ftypisom' > hidden.bin
git add hidden.bin
echo plain > hidden.bin
reject git commit -qm staged
git add hidden.bin
git commit -qm normal
git push -q origin HEAD:main

# commit-tree で作ったテキストだけの履歴も push 前に検査する。
touch fake.webm
git add fake.webm
bad_commit="$(git commit-tree "$(git write-tree)" -p HEAD -m fake)"
clean_tip="$(git commit-tree "HEAD^{tree}" -p "$bad_commit" -m removed)"
reject git push origin "$clean_tip:refs/heads/new"
reject git push origin "$clean_tip:refs/heads/main"
git rm -qf fake.webm
git push -q origin HEAD:refs/heads/clean
git push -q origin :refs/heads/clean

# gh の失敗をそのまま返し、代替アップロードや二重添付をしない。
cat > "$tmp/gh" <<'EOF'
#!/bin/sh
printf '%s\n' "$@" >> "$HOME/args"
exit 17
EOF
chmod +x "$tmp/gh"
touch "$tmp/demo clip.mp4"
status=0
PATH="$tmp:$PATH" "$root/scripts/attach-pr-video.sh" 12 "$tmp/demo clip.mp4" || status=$?
test "$status" = 17
printf '%s\n' pr edit 12 --attach "$tmp/demo clip.mp4" | cmp - "$tmp/args"
echo 'video hooks OK'

if git hook -h 2>&1 | grep 'hook list' >/dev/null; then
    unset GIT_CONFIG_GLOBAL
    "$root/scripts/install-video-hooks-for-github.sh" demo/repo
    git init -q "$tmp/another"
    cd "$tmp/another"
    git config user.name test
    git config user.email test@example.invalid
    git remote add origin git@github.com:demo/repo.git
    touch fake.mov
    git add .
    reject git commit -qm initial
    git remote set-url origin https://github.com/demo/repo
    reject git commit --no-verify -qm initial
    git hook list pre-push | grep -Fx unity-video-push
    git remote set-url origin https://github.com/demo/other
    ! git hook list pre-commit 2>&1 | grep unity-video-index || exit 1
    echo 'scoped video hooks OK'
fi
