#!/usr/bin/env python3
"""エディタを開かずに、Unity プロジェクトの C# をコンパイルして確かめる。

Unity が最後のコンパイルで Library/Bee に残した指示 (rsp) から定義と参照を取り、同じコンパイラを直接呼ぶ。
asmdef を足したり参照を変えたりしていても、いまの asmdef に合わせて組み立てる。プロジェクトには何も書き込まない。

使い方 (Unity プロジェクトのルートで):
  compile-without-editor.py             エディタ用
  compile-without-editor.py --player    ビルド用 (そのプロジェクトをビルドしたことがあるとき)
"""
import argparse
import glob
import json
import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path

# asmdef に書かなくても Unity が渡す参照。TestRunner はテストの asmdef にだけ渡る
IMPLICIT_REFERENCES = ["UnityEngine.UI", "UnityEditor.UI"]
TEST_REFERENCES = ["UnityEngine.TestRunner", "UnityEditor.TestRunner"]


def find_editor():
    version = re.search(r"m_EditorVersion: (\S+)", Path("ProjectSettings/ProjectVersion.txt").read_text()).group(1)
    candidates = [f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents", f"{Path.home()}/Unity/Hub/Editor/{version}/Editor/Data",
                  f"C:/Program Files/Unity/Hub/Editor/{version}/Editor/Data"]
    return next((c for c in candidates if os.path.isdir(c)), None) or sys.exit(f"Unity {version} が見つからない")


def find_dag(player):
    dags = sorted(glob.glob(f"Library/Bee/artifacts/*{'P' if player else 'E'}.dag"), key=os.path.getmtime)
    return dags[-1] if dags else sys.exit("Library/Bee に指示が無い。一度エディタで開くか、--player ならビルドしてから使う")


def read_asmdefs():
    """プロジェクトの asmdef を名前で引けるようにする。参照が GUID で書かれていれば名前に直す"""
    found = {}
    for folder, _, files in os.walk("Assets", followlinks=True):
        for file in files:
            if file.endswith(".asmdef"):
                path = os.path.join(folder, file)
                found[path] = json.loads(Path(path).read_text(encoding="utf-8-sig"))
    names = {}
    if any(ref.startswith("GUID:") for asmdef in found.values() for ref in asmdef.get("references", [])):
        for path in [*found, *glob.glob("Library/PackageCache/**/*.asmdef", recursive=True), *glob.glob("Packages/**/*.asmdef", recursive=True)]:
            if not os.path.exists(path + ".meta"):
                continue
            guid = re.search(r"guid: (\w+)", Path(path + ".meta").read_text()).group(1)
            names["GUID:" + guid] = json.loads(Path(path).read_text(encoding="utf-8-sig"))["name"]
    return {a["name"]: {"root": os.path.dirname(path),
                        "references": [names.get(r, r) for r in a.get("references", [])] + IMPLICIT_REFERENCES + TEST_REFERENCES * ("UNITY_INCLUDE_TESTS" in a.get("defineConstraints", [])),
                        "editor": a.get("includePlatforms") == ["Editor"], "constrained": bool(a.get("defineConstraints")), "picks_dlls": a.get("overrideReferences", False)}
            for path, a in found.items()}


def sources_of(root):
    result = []
    for folder, children, files in os.walk(root, followlinks=True):
        # 入れ子の asmdef と、末尾が ~ のフォルダは別扱い
        if folder != root and any(f.endswith((".asmdef", ".asmref")) for f in files):
            children[:] = []
            continue
        children[:] = [c for c in children if not c.endswith("~") and not c.startswith(".")]
        result += [os.path.join(folder, f) for f in files if f.endswith(".cs")]
    return sorted(result)


def in_dependency_order(asmdefs):
    order, visited = [], set()

    def visit(name):
        if name in visited or name not in asmdefs:
            return
        visited.add(name)
        for reference in asmdefs[name]["references"]:
            visit(reference)
        order.append(name)

    for name in sorted(asmdefs):
        visit(name)
    return order


def build_response(name, asmdef, dag, out, compiled):
    own = f"{dag}/{name}.rsp"
    # 足したばかりの asmdef には指示が無いので、別の asmdef のものから定義と共通の参照を借りる
    source = own if os.path.exists(own) else asmdef["lender"]
    kept = []
    for line in Path(source).read_text(encoding="utf-8").splitlines():
        if not line.strip() or line.startswith(('"', "-out:", "-refout:", "/additionalfile")) or line.startswith('-r:"Library/Bee/'):
            continue
        kept.append(line)
    for reference in dict.fromkeys(asmdef["references"]):
        path = f"{out}/{reference}.dll" if reference in compiled else f"{dag}/{reference}.ref.dll"
        # 任意のパッケージへの参照は、入っていなければ Unity も渡さない
        if os.path.exists(path):
            kept.append(f'-r:"{path}"')
    return "\n".join([*kept, f'-out:"{out}/{name}.dll"', *(f'"{s}"' for s in sources_of(asmdef["root"]))])


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--player", action="store_true", help="ビルド用の定義でコンパイルする")
    args = parser.parse_args()
    editor, dag, asmdefs = find_editor(), find_dag(args.player), read_asmdefs()
    compiler = next(iter(glob.glob(f"{editor}/**/csc.dll", recursive=True)))
    runtime = next(iter(glob.glob(f"{editor}/NetCoreRuntime/dotnet*")), "dotnet")
    if hasattr(os, "nice"):
        os.nice(19)  # 裏で確かめるためのものなので、前で動いているゲームやエディタを遅くしない

    failed, compiled = [], set()
    with tempfile.TemporaryDirectory() as out:
        for name in in_dependency_order(asmdefs):
            asmdef = asmdefs[name]
            if not os.path.exists(f"{dag}/{name}.rsp"):
                # 条件の付いた asmdef に指示が無いのは、Unity が条件に合わないとみなしたから
                if asmdef["constrained"] or (args.player and asmdef["editor"]):
                    print("--", name, "(この構成では対象外)")
                    continue
                asmdef["lender"] = next(f"{dag}/{n}.rsp" for n, a in asmdefs.items()
                                        if a["editor"] == asmdef["editor"] and not a["constrained"] and not a["picks_dlls"] and os.path.exists(f"{dag}/{n}.rsp"))
            response = Path(out, name + ".rsp")
            response.write_text(build_response(name, asmdef, dag, out, compiled), encoding="utf-8")
            result = subprocess.run([runtime, compiler, f"@{response}"], capture_output=True, text=True)
            messages = [line for line in (result.stdout + result.stderr).splitlines() if re.search(r"\b(error|warning)\b", line)]
            print("OK" if result.returncode == 0 else "NG", name, *("\n    " + m for m in messages))
            compiled.add(name) if result.returncode == 0 else failed.append(name)
            if failed:
                break
    if failed:
        sys.exit(f"{failed[0]} が通らない (これに依存するものは確かめていない)")


if __name__ == "__main__":
    main()
