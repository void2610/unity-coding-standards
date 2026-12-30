#!/usr/bin/env python3
"""Reject videos from the index and from every commit about to be pushed."""
import os
import subprocess
import sys

SUFFIXES = tuple(b"." + ext for ext in
                 b"mp4 m4v mov qt avi webm mkv mk3d wmv asf flv f4v mpg mpeg mpe m2v m2ts mts ogv 3gp 3g2 vob divx rm rmvb mxf y4m h264 h265 hevc usm".split())
NON_VIDEO_BRANDS = b"avif avis heic heix hevc hevx mif1 msf1 M4A M4B".split()


def video_header(data):
    if data[4:8] == b"ftyp":
        return data[8:12].strip() not in NON_VIDEO_BRANDS
    return (data.startswith((b"\x1aE\xdf\xa3", b"FLV\x01", b"YUV4MPEG2", b"\x00\x00\x01\xba"))
            or data[4:8] in (b"moov", b"mdat")
            or (data.startswith(b"RIFF") and data[8:12] == b"AVI ")
            or (data.startswith(b"OggS") and b"theora" in data)
            or (len(data) > 379 and data[0:377:188] == b"GGG"
                and all(data[i] & 0x30 for i in (3, 191, 379))))


def changes(command):
    # --no-renames で移動先も追加扱い。改行を含むパスと gitlink に対応する。
    raw = subprocess.check_output(["git", "--no-replace-objects", *command, "--raw", "-z", "--no-abbrev",
                                   "--no-renames", "--diff-filter=AMT", "--no-ext-diff", "--"])
    fields = iter(raw.rstrip(b"\0").split(b"\0")) if raw else iter(())
    for header in fields:
        path = next(fields)
        _, mode, _, oid, _ = header.split()
        if mode.startswith(b"100"):
            yield path, oid


def outgoing(remote):
    for line in sys.stdin:
        _, tip, _, old = line.split()
        if not tip.strip("0"):  # ref の削除
            continue
        # ブランチ以外の ref で blob や tree を直接送る操作も拒否する。
        subprocess.check_call(["git", "rev-parse", "--verify", "--quiet", tip + "^{commit}"],
                              stdout=subprocess.DEVNULL)
        args = ["log", "--format=", "--root", "--diff-merges=first-parent", tip]
        if old.strip("0"):
            args.append("^" + old)
        if remote in subprocess.check_output(["git", "remote"], text=True).splitlines():
            args.extend(["--not", "--remotes=" + remote])
        yield from changes(args)


def check(entries):
    seen = set()
    # 作業ツリーを見ず、ステージ済みの blob を読む。大きいファイルも一括展開しない。
    with subprocess.Popen(["git", "--no-replace-objects", "cat-file", "--batch"], stdin=subprocess.PIPE,
                          stdout=subprocess.PIPE) as cat:
        try:
            for path, oid in entries:
                if path.lower().rstrip(b" .").endswith(SUFFIXES):
                    return path
                if oid in seen:
                    continue
                seen.add(oid)
                cat.stdin.write(oid + b"\n")
                cat.stdin.flush()
                _, kind, size = cat.stdout.readline().split()
                if kind != b"blob":
                    raise ValueError("expected a blob")
                size = int(size)
                prefix = cat.stdout.read(min(512, size))
                if video_header(prefix):
                    return path
                remaining = size - len(prefix) + 1
                while remaining:
                    chunk = cat.stdout.read(min(remaining, 65536))
                    if not chunk:
                        raise EOFError("git cat-file")
                    remaining -= len(chunk)
        finally:
            cat.stdin.close()


if __name__ == "__main__":
    entries = outgoing(sys.argv[2]) if sys.argv[1] == "pre-push" else changes(["diff", "--cached"])
    video = check(entries)
    if video is not None:
        sys.exit(f"動画を Git にコミット・push できません: {os.fsdecode(video)!r}\n"
                 "PR には gh pr edit <PR番号> --attach <動画ファイル> で直接添付してください。"
                 "添付できない場合は停止し、別ブランチへの保存や外部共有はしないでください。")
