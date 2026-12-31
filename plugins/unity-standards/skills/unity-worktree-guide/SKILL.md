---
name: unity-worktree-guide
description: Unity プロジェクトで Codex・Claude Code などを並行稼働させるときの Git worktree と Library の運用。unity-agent-worktree (uaw) による CoW キャッシュ、作業セッションの分離、終了済み worktree の回収時に参照する。
---

# Unity の並行作業で worktree を使う

並行作業では自作の [unity-agent-worktree (uaw)](https://github.com/void2610/unity-agent-worktree) を優先する。Rust 製の単独 CLI で、Git worktree の作成・独立した Library の CoW 複製・セッションの管理・解放済みの worktree の回収を行う。Unity 公式の Bash スクリプトは不要。

ユーザーから現在の checkout / main での作業を指定された場合は、別 worktree を勝手に作らない。既存の Codex などの worktree で作業している場合も二重に作らない。uaw v0.1.0 には既存 worktree を登録・hydrate する機能がない。

## 導入と対応環境

Rust 1.89+、Git 2.40+ が必要。共通プラグインは手順を提供し、uaw 本体は各マシンに一度インストールする。既存バイナリはインストール元のリビジョンまで確認する。同じ v0.1.0 でも、下記は main に反映済みの PR #1〜#4 の修正版。起動時の `PWD` と Git 作業先の分離、隠れた入力・作業履歴・異常終了時の残留を検査する。

```sh
cargo install --locked --git https://github.com/void2610/unity-agent-worktree --rev d57ad5c3e92520c0eb6c4abcc87badab5a84f171
cargo install --list
uaw --version
```

- macOS: APFS でネイティブ clonefile によるキャッシュ複製。
- Windows: ReFS でブロック複製。NTFS では `--cold` を使う。W1 のネイティブ NTFS 回帰と Codex CLI の起動・回収を確認済み。ReFS の実機での複製性能・挙動は未検証。
- Linux: `--cold` のみ。warm キャッシュには非対応。
- Unity プロジェクトが Git リポジトリのルートにあり、元と作業コピー・スナップショットが同一ボリュームにあること。CoW に失敗したときは異常を確認し、必要なら明示的に cold checkout を選ぶ。普通の全コピーや Library の symlink / hardlink 共有で代用しない。

## 1. キャッシュを準備する

メイン worktree で対象プラットフォームへのインポートを済ませる。ユーザーの未保存作業を保護し、Editor が閉じ、変更がないことを確認する。開いている Editor を勝手に終了しない。

```sh
uaw seed --target mac
```

`--target` は実際にインポートしたターゲットに対応する任意のラベル。Windows なら例として `windows`、iOS なら `ios` を使い、acquire でも同じ値を渡す。ターゲットは CLI が自動で切り替えるわけではない。Unity バージョン・ターゲット・Packages の依存関係が変わったら再インポートして seed し直す。Bee / BurstCache / ScriptAssemblies や Editor ロックは複製されないため、再コンパイルは残る。

## 2. 専用の worktree とエージェントセッションを始める

メイン worktree の Git ルートで一意のタスク名を指定する。初回は `--no-gc` で回収を無効にして検証する。

```sh
uaw acquire enemy-ai --base HEAD --target mac --no-gc
uaw run enemy-ai -- codex
# Claude Code の場合は代わりに:
# uaw run enemy-ai -- claude
```

- acquire の標準出力は worktree の絶対パス。ブランチ名は `uaw/enemy-ai`。次回以降は `--no-gc` を省略すれば安全条件付きの自動回収が走る。
- Git submodule が必要なら acquire に `--init-submodules` を追加する。キャッシュの準備ができない場合は `uaw acquire enemy-ai --cold` として明示的に通常 checkout を使う。
- CLI の run は前景で実行している間だけセッションロックを保持する。Desktop など GUI から起動する場合は、acquire で得たディレクトリを開く。手動で起動した Editor・子プロセス・GUI セッションが処理中なら release しない。
- 元のプロジェクトや他セッションの Editor を操作しない。各 worktree に固有の `-projectPath` と `-logFile` を指定し、uloop / LiminalPalette の接続先も確認する。初回起動ログ、コンパイル、必要な実機テストで再利用の効果と分離を確認する。エージェントが独自に作った worktree を無断で削除しない。

`FormatCheck.csproj` を使う場合は、MSBuild の出力も分離する。次の結果が取得した worktree 内の `Temp/obj/FormatCheck/` と `Temp/bin/FormatCheck/` を指すことを確認する。古い共通設定では `../Temp/` が他の作業先と重なる。

```sh
uaw run enemy-ai -- dotnet msbuild FormatCheck.csproj -nologo -getProperty:BaseIntermediateOutputPath,BaseOutputPath
```

## 3. 作業を終えて回収する

成果を退避・コミットし、対象 Editor と子プロセス・セッションがすべて終了したことを確認する。メイン worktree から:

```sh
uaw list
uaw release enemy-ai
uaw gc
```

`gc` はプレビューのみ。通常は次の acquire が既定の 30 分の猶予を過ぎた候補を自動回収する。確認して今すぐ回収を行う場合は `uaw gc --apply`。猶予を勝手に短縮しない。

uaw が自動回収するのは、自身で作った、明示的に release 済みの、Git・Unity・リースの安全条件をすべて満たす作業コピーだけ。変更された HEAD（push 済みのコミットも含む）、別ブランチ、未コミット変更、追跡外・非生成ファイル、HEAD reflog の固有履歴・worktree 専用 ref、隠れた Git メタデータは保持される。取得時に私有 Git メタデータの指紋を記録した新規 --init-submodules 作業先は、再帰的に取得時と完全一致する場合のみ自動回収できる。旧版・手動初期化・変更済みサブモジュールは保持する。uaw 内部の厳密な検査を通った場合に限り単一の --force を使うが、手動での強制削除は禁止。自動回収が取り除くのは worktree のみでブランチは残る。保持対象は成果の退避と状態を人が確認してから個別に整理する。強制削除・ブランチ削除・既存の他ツールの worktree の回収を行わない。

自動 release は行わない。エージェントが終了しても Editor 等が存続しうるため、単なるセッション終了やアイドル時間だけで回収可能と判断しない。フックで統合する場合もこの条件を守る。共通プラグイン自身は uaw のインストールや作成・回収フックの登録を実行しない。

詳細と最新の制約: [uaw README](https://github.com/void2610/unity-agent-worktree/blob/d57ad5c3e92520c0eb6c4abcc87badab5a84f171/README.md)。
