#!/usr/bin/env python3
"""film.py の記録から、1 コマで大きく変わった所を出す。使い方: steps.py <出力フォルダ> [位置のしきい値 px]"""
import sys

rows = [line.rstrip("\n").split("\t") for line in open(sys.argv[1] + "/log.tsv", encoding="utf-8")]
limit = float(sys.argv[2]) if len(sys.argv) > 2 else 90
for index in range(max(map(len, rows)) - 4):
    states = [tuple(map(float, r[4 + index].split(","))) if len(r) > 4 + index and r[4 + index] != "-" else None for r in rows]
    moved, jumps = [], []
    for frame, (a, b) in enumerate(zip(states, states[1:]), 1):
        if not a or not b:
            continue
        distance = ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5
        if distance > 0.3:
            if moved and moved[-1][1] >= frame - 2:
                moved[-1] = [moved[-1][0], frame, max(moved[-1][2], distance)]
            else:
                moved.append([frame, frame, distance])
        jumps += [f"{frame}:{distance:.0f}px"] * (distance > limit) + [f"{frame}:大きさ{abs(a[2] - b[2]):.2f}"] * (abs(a[2] - b[2]) > 0.05) + [f"{frame}:濃さ{abs(a[3] - b[3]):.2f}"] * (abs(a[3] - b[3]) > 0.25)
    print(f"{index} 番 動いた区間", " ".join(f"{s}-{e}(最大{d:.0f}px)" for s, e, d in moved) or "無し", "| 大きな変化", " ".join(jumps) or "無し")
