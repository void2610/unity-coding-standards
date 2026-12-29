---
name: unity-worktree-guide
description: Unity を Codex・Claude Code などで並行作業するときの Git worktree と Library の運用方針。unity-worktree-cow（uwt）でスナップショットを作る、既存 worktree に Library を入れる、複数 Editor を分離して検証する場合に参照する。
---

# Unity の並行作業で worktree を使う

複数の作業で Unity Editor を開くときは、タスクごとにブランチと worktree を分ける。対応環境では Unity の `unity-worktree-cow`（`uwt`）を使い、インポート済みの `Library/` を作業コピーごとに独立させたまま、未変更のディスクブロックだけを共有する。**`Library/` をシンボリックリンクやハードリンクで共有しない**。Unity のデータベースや生成物を別の Editor が書き換えるため。

## 導入できる環境

- 元のチェックアウト、複製元（golden）、作業コピーを同じ CoW 対応ボリュームに置く。macOS は APFS、Windows は Windows 11 24H2 以降の ReFS Dev Drive（重複除去オフ・Git Bash）、Linux は btrfs / reflink 有効の XFS / ZFS 2.2 以降。
- 最初に `uwt doctor` を実行する。NTFS・ext4 や別ボリュームなどで失敗したら、手動のリンクやキャッシュの丸ごとコピーで代用しない。通常の Git worktree を独立した `Library/` で使う。
- Unity の実験的なツールで、公式サポート対象ではない。最初は1つの作業コピーで試し、初回起動ログと `uwt measure` で効果を確かめてから増やす。C# の再コンパイルや一部のキャッシュ再生成は残る。

## 対象プロジェクトに追加する

このプラグインは運用ガイドだけを配布する。実行スクリプトは [Unity の公式リポジトリ](https://github.com/Unity-Technologies/unity-worktree-cow/tree/v0.3.6/skills/unity-worktree-cow) の検証対象バージョンから、フォルダごと**対象の Unity プロジェクトの Git リポジトリ**に配置してコミットする。Codex は `.agents/skills/`、Claude Code は `.claude/skills/`。両方を使う場合はどちらか一方に本体を置き、他方の `SKILL.md` から参照して二重管理を避ける。以下では本体を `.agents/skills/` に置く。

Git ルートで初回のみ実行する。既存の導入は上書きしない。

```bash
src="$(mktemp -d)"
dest=".agents/skills/unity-worktree-cow"
test ! -e "$dest" &&
  git clone --depth 1 --branch v0.3.6 https://github.com/Unity-Technologies/unity-worktree-cow.git "$src/upstream" &&
  mkdir -p "$(dirname "$dest")" &&
  cp -R "$src/upstream/skills/unity-worktree-cow" "$dest" &&
  cp "$src/upstream/LICENSE.md" "$dest/LICENSE.md"
```

導入したフォルダを対象ブランチにコミットしてから worktree を作る。

## 複製元を作り、検証する

1. 作業ブランチに近いクリーンなチェックアウトを選ぶ。利用する Unity バージョン・ビルドターゲットで一度インポートし、ユーザーの未保存作業がない状態で Editor が閉じていることを確認する。開いている Editor は勝手に終了しない。
2. 対象プロジェクトから `doctor` → `seed` → `new` の順で実行する。複製元がまだない場合の例（Unity プロジェクトが Git ルートにあるとき）。作成済みなら `seed` は省く。Unity プロジェクトがサブディレクトリにある場合も、`uwt` は配置したスクリプトの絶対パスを使い、対象プロジェクト内から実行する。

   ```bash
   uwt="$PWD/.agents/skills/unity-worktree-cow/scripts/unity-worktree-cow.sh"
   bash "$uwt" doctor &&
     bash "$uwt" seed &&
     bash "$uwt" new feature/example --base HEAD --verify --json
   ```

   submodule が必要なプロジェクトでは `new` に `--init-submodules` を付ける。追跡外ファイルは新規 worktree に残らない。必要なローカルファイルだけを、秘密情報を含めず、対象ブランチのルートにコミットした `.uwt-keep` で明示する。
3. Codex などがすでに作った worktree に `Library/` を入れるだけなら、同じボリュームの複製元を使い、Editor を開く前に `bash "$uwt" hydrate /path/to/worktree/UnityProject --json` を実行する。既存の `Library/` は既定で保持される。Claude Code の作成フックは必要なプロジェクトだけ [Unity の手順](https://github.com/Unity-Technologies/unity-worktree-cow/blob/v0.3.6/skills/unity-worktree-cow/HOOKS.md)を確認して導入する。
4. `new --json` の `value.project` を Editor の `-projectPath` に、worktree 固有のログを `-logFile` に指定する。uloop や LiminalPalette でも別の Editor に接続していないか、対象のプロジェクトパスを確認してから操作する。初回起動をずらしてコンパイルの集中を避け、既存の検証手順でビルド・テストを行う。
5. Unity バージョンや主なビルドターゲットが変わったら、対応するクリーンなチェックアウトで再インポートし、Editor を閉じて `seed --force`。作業コピーを片付けるときは未コミット差分・未退避コミットを確認し、Editor を閉じた後に `bash "$uwt" remove /path/to/worktree` を使う。強制削除やブランチ削除は既定にしない。

参照: [Unity の公開案内](https://discussions.unity.com/t/announcing-unity-worktree-cow-parallel-ai-agents-on-one-unity-project-without-the-disk-cost/1742245/1) · [unity-worktree-cow](https://github.com/Unity-Technologies/unity-worktree-cow)
