#!/usr/bin/env python3
"""変更の前後を film.py で撮った連番を、左右に並べた動画にする (ポインタと押したボタンも描く)。ffmpeg と Pillow を使う。

使い方: movie.py <出力.mp4> <前のフォルダ>:<後のフォルダ>:<見出し> [...続きの場面]
"""
import os, shutil, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont

W, H, BAR = 960, 540, 46
FONT = "/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc"
small, large = ImageFont.truetype(FONT, 24), ImageFont.truetype(FONT, 30)
out, *scenes = sys.argv[1:]
temp, count = tempfile.mkdtemp(), 0


def frame(folder, rows, i):
    i = min(i, len(rows) - 1)
    image = Image.open(f"{folder}/{i:04d}.jpg").convert("RGB")
    scale = W / image.width
    image = image.resize((W, H), Image.LANCZOS)
    draw, (x, y, pressed, caption) = ImageDraw.Draw(image), rows[i][:4]
    x, y = float(x) * scale, H - float(y) * scale
    if x > 0:
        draw.ellipse((x - 10, y - 10, x + 10, y + 10), fill=(255, 70, 70) if pressed == "1" else (255, 255, 255), outline=(30, 30, 40), width=3)
    if caption:
        draw.rounded_rectangle((W / 2 - 34, H - 64, W / 2 + 34, H - 16), 12, fill=(30, 30, 40))
        draw.text((W / 2, H - 40), caption, font=large, fill=(255, 255, 255), anchor="mm")
    return image


for scene in scenes:
    before, after, title = scene.split(":")
    a, b = [[line.rstrip("\n").split("\t") for line in open(f + "/log.tsv", encoding="utf-8")] for f in (before, after)]
    for i in range(max(len(a), len(b))):
        canvas = Image.new("RGB", (W * 2 + 8, H + BAR), (28, 28, 30))
        draw = ImageDraw.Draw(canvas)
        for x, text in ((16, "変更前"), (W + 24, "変更後")):
            draw.text((x, BAR / 2), text, font=small, fill=(235, 235, 235), anchor="lm")
        draw.text((W * 2 - 8, BAR / 2), title, font=small, fill=(170, 190, 255), anchor="rm")
        canvas.paste(frame(before, a, i), (0, BAR))
        canvas.paste(frame(after, b, i), (W + 8, BAR))
        canvas.save(f"{temp}/{count:05d}.jpg", quality=93)
        count += 1
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", "60", "-i", temp + "/%05d.jpg", "-c:v", "libx264", "-crf", "23", "-preset", "slow", "-pix_fmt", "yuv420p", "-movflags", "+faststart", out], check=True)
shutil.rmtree(temp)
print(out, count, "コマ", os.path.getsize(out) // 1024, "KB")
