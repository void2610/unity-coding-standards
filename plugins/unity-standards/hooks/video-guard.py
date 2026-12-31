#!/usr/bin/env python3
"""Codex / Claude Code PreToolUse. Never execute the proposed shell command."""
import json
import re
import shlex
import subprocess
import sys
from pathlib import Path

VIDEO = re.compile(r"\.(?:mp4|m4v|mov|qt|avi|webm|mkv|mk3d|wmv|asf|flv|f4v|mpg|mpeg|mpe|m2v|m2ts|mts|ogv|3gp|3g2|vob|divx|rm|rmvb|mxf|y4m|h264|h265|hevc|usm)(?![\w.])", re.I)
REASON = ("動画の Git 登録・代替アップロードは禁止です。PR には gh pr edit <PR番号> "
          "--attach <動画ファイル> で直接添付してください。失敗したら停止してください。")
UNSEEN = ("動画が混ざっていないかを確かめられないため、止めました。"
          "cd と git -C には変数や ~ を使わず、実際のパスを書いてください。")


def deny(reason=REASON):
    print(json.dumps({"hookSpecificOutput": {
        "hookEventName": "PreToolUse", "permissionDecision": "deny",
        "permissionDecisionReason": reason,
    }}, ensure_ascii=False))
    sys.exit(0)


def changed_videos(cwd, *args):
    result = subprocess.run(["git", "--no-optional-locks", "-c", "core.fsmonitor=false",
                             *args, "-z"], cwd=cwd, stdout=subprocess.PIPE,
                            stderr=subprocess.DEVNULL, timeout=4)
    if result.returncode:
        deny(UNSEEN)
    return any(VIDEO.search(p.decode(errors="replace")) and
               (args[0] != "ls-files" or (cwd / p.decode(errors="surrogateescape")).is_file())
               for p in result.stdout.split(b"\0"))


def inspect_git(words, cwd, has_video):
    # git -C dir、git -c key=value にも対応する。入力をシェルで展開しない。
    while words and words[0].startswith("-"):
        opt = words.pop(0)
        if opt == "-C" and words:
            cwd = cwd / words.pop(0)
        elif opt == "-c" and words:
            words.pop(0)
    if not words:
        return
    action, args = words[0], words[1:]
    if action not in {"add", "stage", "commit", "commit-tree", "hash-object", "update-index",
                      "write-tree", "mktree", "fast-import", "mv", "lfs", "push"}:
        return
    if has_video and not (action == "push" and ("--delete" in args or "-d" in args)):
        deny()
    if action in {"commit", "write-tree"} and changed_videos(
            cwd, "diff", "--cached", "--no-renames", "--name-only", "--diff-filter=AMT"):
        deny()
    if action in {"add", "stage"} or (action == "commit" and any(
            a == "--all" or re.fullmatch("-[a-zA-Z]*a[a-zA-Z]*", a) for a in args)):
        paths = [a for a in args if not a.startswith("-")]
        # 一括追加は対象を確認する。削除だけの変更は許可する。
        if not paths or any((cwd / a).is_dir() or re.search(r"[*?$\[]", a) for a in paths):
            if changed_videos(cwd, "ls-files", "--modified", "--others", "--exclude-standard"):
                deny()


def inspect_shell(command, cwd):
    has_video = bool(VIDEO.search(command))
    if has_video and re.search(r"\b(?:scp|rclone|gsutil|aws s3|gh release upload|gh gist create)\b|"
                               r"\b(?:curl|wget)\b.*?(?:--upload-file|--data|-F\b|-T\b|upload|@)", command, re.S):
        deny()
    for part in re.split(r"[;&|\n]+", command):
        try:
            words = shlex.split(part)
        except ValueError:
            words = part.split()
        if not words:
            continue
        if words[0] == "cd" and len(words) == 2:
            cwd = cwd / words[1]
        for i, word in enumerate(words):
            exe = word.rsplit("/", 1)[-1]
            args = words[i + 1:]
            if exe == "git":
                inspect_git(args, cwd, has_video)
            if exe == "gh" and has_video:
                if args[:2] == ["pr", "edit"] and any(a == "--attach" or a.startswith("--attach=") for a in args):
                    continue
                if args[:2] in (["release", "upload"], ["release", "create"], ["pr", "edit"],
                                ["pr", "create"], ["pr", "comment"], ["issue", "edit"],
                                ["issue", "create"], ["issue", "comment"]) or args[:1] in (["api"], ["gist"]):
                    deny()


event = json.load(sys.stdin)
tool = event.get("tool_name", "").lower()
shell = tool in ("bash", "exec_command", "shell", "shell_command")
if not shell and not any(name in tool for name in (
        "create_file", "update_file", "push_files", "create_tree", "update_pull_request",
        "create_pull_request", "upload_file")):
    sys.exit(0)
data = event.get("tool_input") or {}
if not isinstance(data, dict):
    sys.exit(0)
cwd = Path(data.get("workdir") or event.get("cwd") or ".").resolve()
project = Path(event.get("cwd") or ".").resolve()
if "--unity-only" in sys.argv and not any(
        (p / "ProjectSettings/ProjectVersion.txt").exists() or p.name == "unity-coding-standards"
        for p in (cwd, *cwd.parents, project, *project.parents)):
    # 同じ Unity リポジトリを指す空の一時 clone にも適用する。
    cfg = next((p / ".git/config" for p in (cwd, *cwd.parents) if (p / ".git/config").is_file()), None)
    if cfg is None or "unity-coding-standards/video-hooks.gitconfig" not in subprocess.run(
            ["git", "-C", str(cwd), "config", "--show-origin", "--get", "hook.unity-video-index.command"],
            capture_output=True, text=True).stdout:
        sys.exit(0)
if shell:
    command = data.get("command", data.get("cmd", ""))
    try:
        inspect_shell(shlex.join(command) if isinstance(command, list) else command, cwd)
    except (OSError, subprocess.TimeoutExpired):
        deny(UNSEEN)
elif VIDEO.search(json.dumps(data, ensure_ascii=False)):
    deny()
