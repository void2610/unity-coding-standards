#!/usr/bin/env python3
"""整数倍に拡大したドット絵の画面で、UI が背景のドットの格子からずれた所を出す。

使い方: uv run --with pillow --with numpy python3 grid.py <元の大きさ 例 480x270> <実画面の画像>...
拡大後の 1 ドット (N×N 画素) が 1 色で埋まっていなければ、そこの絵か字が格子からずれている。1 か所でもあれば終了コード 1。
"""
import sys
import numpy as np
from PIL import Image

width, height = map(int, sys.argv[1].split("x"))
total = 0
for path in sys.argv[2:]:
    shot = np.asarray(Image.open(path).convert("RGB")).astype(np.int16)
    zoom = min(shot.shape[1] // width, shot.shape[0] // height)
    if zoom < 2:
        sys.exit(f"{path}: 拡大率が {zoom} 倍で調べられない。2 倍以上に拡大した画面を撮る")
    top, left = (shot.shape[0] - height * zoom) // 2, (shot.shape[1] - width * zoom) // 2
    cells = shot[top:top + height * zoom, left:left + width * zoom].reshape(height, zoom, width, zoom, 3)
    split = (cells.max(axis=(1, 3)) - cells.min(axis=(1, 3))).max(axis=2) > 0
    places, left_over = [], split.copy()
    while left_over.any():
        y, x = np.argwhere(left_over)[0]
        x0, x1, y0, y1 = x, x, y, y
        # 3 ドット以内にある割れを、同じ部品のものとしてまとめる
        while True:
            ys, xs = np.nonzero(left_over[max(0, y0 - 3):y1 + 4, max(0, x0 - 3):x1 + 4])
            ys, xs = ys + max(0, y0 - 3), xs + max(0, x0 - 3)
            grown = (xs.min(), xs.max(), ys.min(), ys.max())
            if grown == (x0, x1, y0, y1):
                break
            x0, x1, y0, y1 = grown
        places.append(f"x {x0}..{x1} y {y0}..{y1}")
        left_over[y0:y1 + 1, x0:x1 + 1] = False
    total += int(split.sum())
    print(f"{path}: {zoom} 倍 ずれた升目 {int(split.sum())}", " / ".join(places[:12]))
sys.exit(1 if total else 0)
