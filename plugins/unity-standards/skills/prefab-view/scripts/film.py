#!/usr/bin/env python3
"""Play 中の画面を、仮想マウス / 仮想パッドで操作しながら 1 コマずつ撮る。

使い方: film.py <Unity プロジェクト> <出力フォルダ> <操作.cs> [追いかける名前の頭 ...]
先に Play へ入り、撮る画面を出しておく。操作.cs には、次の関数を順に await する文を書く。
  MoveTo(位置, 秒) / Drag(位置, 位置) / Go("Right", 回数) / Press("South") / Wait(秒) / Track("名前", ...) / At("noema の ID") で位置
"""
import json, os, shutil, subprocess, sys, time

repo, out, act, *track = sys.argv[1:]
out = os.path.abspath(out)


def run(code):
    r = subprocess.run(["uloop", "execute-dynamic-code", "--code", code], capture_output=True, text=True, cwd=repo).stdout
    d = json.loads(r[r.find("{"):]) if "{" in r else {}
    if not d.get("Success"):
        sys.exit("動かせなかった: " + str(d.get("ErrorMessage") or d.get("CompilationErrors") or r)[:800])
    return d.get("Result") or ""


shutil.rmtree(out, ignore_errors=True)
template = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "film.cs"), encoding="utf-8").read()
names = ", ".join(json.dumps(t, ensure_ascii=False) for t in track)
print(run(template.replace("__DIR__", out).replace("__TRACK__", names).replace("__ACT__", open(act, encoding="utf-8").read())))
for _ in range(600):
    time.sleep(1)
    if run('return UnityEditor.SessionState.GetString("film", "");') == "済んだ":
        break
error = run('return UnityEditor.SessionState.GetString("filmError", "");')
print(len([f for f in os.listdir(out) if f.endswith(".jpg")]), "コマ", error[:800])
sys.exit(1 if error else 0)
