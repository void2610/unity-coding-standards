#!/usr/bin/env bash

set -euo pipefail

readonly SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
readonly PROJECT_ROOT="$(pwd)"
readonly FORMAT_PROJECT="FormatCheck.csproj"
# analyzer はスクリプト位置基準で解決する。Unity プロジェクト側の submodule 配置によらず常に同じ場所を指せる。
readonly ANALYZER_PROJECT="${SCRIPT_DIR}/../src/Void2610.Unity.Analyzers/Void2610.Unity.Analyzers.csproj"
readonly ANALYZER_DLL="${SCRIPT_DIR}/../src/Void2610.Unity.Analyzers/bin/Release/netstandard2.0/Void2610.Unity.Analyzers.dll"
readonly ASSET_LINT_PROJECT="${SCRIPT_DIR}/../src/Void2610.Unity.AssetLint/Void2610.Unity.AssetLint.csproj"
readonly ASSET_LINT_DLL="${SCRIPT_DIR}/../src/Void2610.Unity.AssetLint/bin/Release/net8.0/Void2610.Unity.AssetLint.dll"

usage() {
    cat <<'EOF'
Usage:
  scripts/run-format.sh
  scripts/run-format.sh --verify-no-changes

Run this from the Unity project root.

What it does:
  - builds Void2610.Unity.Analyzers in Release so `dotnet format` uses the latest rules
  - runs `dotnet format analyzers FormatCheck.csproj --severity warn --verbosity diagnostic`
  - runs `dotnet format whitespace FormatCheck.csproj --verbosity diagnostic`
  - runs `dotnet format style FormatCheck.csproj --severity warn --verbosity diagnostic`
  - runs `dotnet format analyzers` again, because style fixes can create new analyzer violations
  - runs `dotnet format analyzers --diagnostics VUA5001` on Assets/Tests, if it exists
  - runs Void2610.Unity.AssetLint on the prefabs and scenes under Assets

Options:
  --verify-no-changes
      Runs all three checks in verification mode for CI.

This script exists to prevent partial formatting runs.
EOF
}

ensure_project_root() {
    if [[ ! -f "${PROJECT_ROOT}/${FORMAT_PROJECT}" ]]; then
        echo "error: ${FORMAT_PROJECT} が見つかりません。" >&2
        echo "       Unity プロジェクトルートで実行してください。" >&2
        exit 1
    fi
}

build_if_stale() {
    # DLL のバージョンが古いと CI と検出ルールが食い違うため、必要時に Release ビルドで揃える。
    # 既に DLL が最新ソースより新しい場合はスキップして、毎回の起動コストを抑える。
    local project="$1"
    local dll_path="$2"
    if [[ ! -f "${project}" ]]; then
        echo "error: プロジェクトが見つかりません: ${project}" >&2
        echo "       unity-coding-standards サブモジュールが正しくチェックアウトされているか確認してください。" >&2
        exit 1
    fi

    # DLL が存在し、配下に DLL より新しいソースが 1 件も無ければビルドをスキップする。
    if [[ -f "${dll_path}" ]]; then
        local newer_src
        newer_src="$(find "$(dirname "${project}")" \( -name '*.cs' -o -name '*.csproj' \) -not -path '*/obj/*' -newer "${dll_path}" -print -quit 2>/dev/null || true)"
        if [[ -z "${newer_src}" ]]; then
            echo "skip: 最新ビルド済み (${dll_path})"
            return
        fi
    fi

    echo "run: dotnet build ${project} -c Release"
    dotnet build "${project}" -c Release
}

main() {
    local verify_flag=""

    if (($# > 0)); then
        case "$1" in
            -h|--help)
                usage
                exit 0
                ;;
            --verify-no-changes)
                verify_flag="--verify-no-changes"
                ;;
            *)
                echo "error: 不明なオプションです: $1" >&2
                usage >&2
                exit 1
                ;;
        esac
    fi

    ensure_project_root
    build_if_stale "${ANALYZER_PROJECT}" "${ANALYZER_DLL}"
    build_if_stale "${ASSET_LINT_PROJECT}" "${ASSET_LINT_DLL}"

    echo "run: dotnet format analyzers ${FORMAT_PROJECT} ${verify_flag} --severity warn --verbosity diagnostic"
    dotnet format analyzers "${FORMAT_PROJECT}" ${verify_flag:+"${verify_flag}"} --severity warn --verbosity diagnostic

    echo "run: dotnet format whitespace ${FORMAT_PROJECT} ${verify_flag} --verbosity diagnostic"
    dotnet format whitespace "${FORMAT_PROJECT}" ${verify_flag:+"${verify_flag}"} --verbosity diagnostic

    echo "run: dotnet format style ${FORMAT_PROJECT} ${verify_flag} --severity warn --verbosity diagnostic"
    dotnet format style "${FORMAT_PROJECT}" ${verify_flag:+"${verify_flag}"} --severity warn --verbosity diagnostic

    # style の書き換え (式本体→ブロック等) でメンバーの分類が変わり analyzers の規則 (メンバー順等) に新たに違反し得るため、最後にもう一度通す
    echo "run: dotnet format analyzers ${FORMAT_PROJECT} ${verify_flag} --severity warn --verbosity diagnostic"
    dotnet format analyzers "${FORMAT_PROJECT}" ${verify_flag:+"${verify_flag}"} --severity warn --verbosity diagnostic

    # テストは並び順などの好みを問わず、結果が機械の速さで揺れる秒数待ちだけを見る
    if [[ -d "${PROJECT_ROOT}/Assets/Tests" ]]; then
        echo "run: FORMAT_TARGET=Tests dotnet format analyzers ${FORMAT_PROJECT} ${verify_flag} --severity warn --diagnostics VUA5001 --verbosity diagnostic"
        FORMAT_TARGET=Tests dotnet format analyzers "${FORMAT_PROJECT}" ${verify_flag:+"${verify_flag}"} --severity warn --diagnostics VUA5001 --verbosity diagnostic
    fi

    echo "run: Void2610.Unity.AssetLint ${verify_flag}"
    dotnet "${ASSET_LINT_DLL}" ${verify_flag:+"${verify_flag}"}
}

main "$@"
