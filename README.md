# unity-coding-standards

Unity プロジェクト向けの共有コーディング規約リポジトリです。
カスタム Roslyn アナライザー、Prefab とシーンの検査、`.editorconfig`、`Directory.Build.props`、`Directory.Build.targets`、`FormatCheck.csproj` をまとめて配布します。

## PR の動画

動画は作業ツリーの外に保存し、PR には必ず `gh pr edit <PR番号> --attach <動画ファイル>` で直接添付する。動画は一時リポジトリ、別ブランチ、Git LFS を含めて絶対に Git にコミットしない。添付に失敗した場合は認証と `gh pr edit --help` を確認し、解決できなければ停止して報告する。代替リンクの掲載や外部へのアップロードは禁止。

### AI の操作前の検査

`unity-standards` プラグインの `hooks/hooks.json` に Codex / Claude Code の `PreToolUse` を登録している。動画を指定した `git add`、ステージ済み動画のコミット、動画の別経路でのアップロードなどを実行前に拒否する。Codex では `/hooks` で新しいフックを確認して信頼する。シェル変数や別スクリプト内の操作を完全には判定できないため、Git 側でも検査する。

### Git 側の検査

新規プロジェクトでは `init-unity-project.sh` がフックを導入する。既存の clone はプロジェクトのルートで次を実行する。フックを更新するときも同じコマンドを使う。

```bash
./unity-coding-standards/scripts/install-video-hooks.sh
```

Git と Python 3 が必要。既存の独自フックがある場合は上書きせず停止する。コミット時はステージ済みの内容を、push 時は途中で削除されたファイルも含めて送信するコミットを検査する。動画の拡張子と代表的な動画形式のヘッダーを使う。変更していない既存動画と削除は対象外。Git フックは GitHub 上での添付方法やフック未導入の環境を制御できない。

同じ GitHub リポジトリの別 clone や一時リポジトリにも適用するには、`git hook list` が使える環境で次を実行する。`~/.gitconfig` に指定したリモート URL 用の `includeIf` を追加する。SSH と HTTPS に対応し、リモートを登録する前は適用されない。

```bash
./unity-coding-standards/scripts/install-video-hooks-for-github.sh OWNER/REPO
```

`scripts/attach-pr-video.sh 123 /tmp/demo.mp4` は `gh pr edit 123 --attach /tmp/demo.mp4` だけを実行し、添付失敗時はエラーを返す。

## ルール一覧

| ID | カテゴリ | 重大度 | 説明 |
|---|---|---|---|
| VUA1001 | Design | Warning | `[SerializeField]` フィールドに対する防御的 null チェックを禁止 |
| VUA1002 | Design | Warning | C# 標準の `event` と、`Action`・`Func`・`UnityAction` などのデリゲートを持つことを禁止（報告のみ・自動修正なし＝呼び出し側を含む手動置換が必要） |
| VUA1003 | Design | Warning | `if(IsActive()) Cancel()` ではなく `TryCancel()` を使用 |
| VUA1004 | Design | Warning | `StartCoroutine` の使用を禁止（UniTask などの代替を使用） |
| VUA1005 | Design | Warning | タプルの要素は 3 つまで（多ければ record などの名前の付いた型にする） |
| VUA1006 | Design | Warning | 2 つの型が互いをフィールドで持ち合わない（片方は通知だけする） |
| VUA1007 | Design | Warning | `EventSystem.SetSelectedGameObject` を直接呼ばない |
| VUA1008 | Design | Warning | UI の部品を実行時に `AddComponent` で組み立てない（Prefab に置く） |
| VUA1009 | Design | Warning | `Debug.Log` を使わずロガーで出力する |
| VUA1010 | Design | Warning | `CanvasGroup` の 3 つの値をまとめて代入せず `Show()` / `Hide()` を使う（自動修正あり） |
| VUA1011 | Design | Warning | 同じ型の public を引数もそのままで呼ぶだけの public を作らない |
| VUA1012 | Design | Warning | ループで補間を手書きせず LitMotion を使う |
| VUA1013 | Design | Warning | `[FormerlySerializedAs]` を使わない（アセット側のキーを直す） |
| VUA1014 | Design | Warning | `*Presenter`・`*Model` は `MonoBehaviour` を継承しない |
| VUA1015 | Design | Warning | 自分の bool フィールドを `WaitUntil` で見張らない |
| VUA1016 | Design | Warning | ScriptableObject に、自分と同じ型の設定を持たせない |
| VUA1017 | Design | Warning | 生成時に `FindFirstObjectByType` で探した結果と `readonly` で `new` したフィールドに null チェックを書かない（`?.` は一部自動修正） |
| VUA1018 | Design | Warning | View の `Show` / `Hide` で `SetActive` を使わず `CanvasGroup` で切り替える |
| VUA1019 | Design | Warning | 描く順を `SetSiblingIndex` などで変えない（Prefab に置いた順番で決める） |
| VUA1020 | Design | Warning | 使っていない `[SerializeField]` を残さない |
| VUA1021 | Design | Warning | View に `*Presenter`・`*Service` を持たせず、`[Inject]` もしない |
| VUA1022 | Design | Warning | `transform.Find`・`GameObject.Find`・`FindObjectsByType` などで名前から探さない（`[SerializeField]` で参照する） |
| VUA1023 | Design | Warning | View は `Button`・`Image` などの部品や、中の `GameObject` を公開しない |
| VUA1024 | Design | Warning | 部品の `[SerializeField]` に実行時の値を書かない |
| VUA1025 | Design | Warning | `UniTask.Delay` などの待ちと `ToUniTask` に `CancellationToken` を渡す |
| VUA2001 | Naming | Warning | `[SerializeField]` フィールドに `_` プレフィックスを付けない |
| VUA2002 | Naming | Warning | private フィールドに `_` プレフィックス必須 |
| VUA2003 | Naming | Warning | `[SerializeField]` フィールドは先頭小文字のキャメルケース |
| VUA2004 | Naming | Warning | protected フィールドは先頭大文字のパスカルケース |
| VUA3001 | Style | Warning | 単一文の public メソッドには式本体 (`=>`) を使用。呼び出しごとに改行したメソッドチェーンは複数行のまま許可 |
| VUA3002 | Style | Warning | クラスメンバーの宣言順序を強制 |
| VUA3003 | Style | Warning | メンバー間の空行の入れ方をそろえる |
| VUA3004 | Style | Warning | `return` などのガード節は 1 行で書く |
| VUA3005 | Style | Warning | 1 行に複数のメンバー宣言を置かない (自動修正で次の行へ移す) |
| VUA3006 | Style | Warning | 同じ値を enum と比べる `if` が 3 つ以上続いたら `switch` にする |
| VUA3007 | Style | Warning | `else` の無い 1 文だけの `if` は 1 行で書く（120 桁に収まるもの、自動修正あり） |
| VUA3008 | Style | Warning | Unity のオブジェクトの有無は `== null` でなく `if (x)` / `if (!x)` で見る（自動修正あり） |
| VUA3009 | Style | Warning | ソースに生の制御文字を書かない |
| VUA4001 | Documentation | Warning | トップレベル enum メンバーに `/// <summary>` コメント必須 |
| VUA5001 | Testing | Warning | テストとシナリオで秒数を待たない（状態が変わるのを待つ） |
| VUA6000 | Prefab | Warning | 当たるものの無くなった例外を `Assets/.editorconfig` に残さない |
| VUA6001 | Prefab | Warning | RectTransform のアンカーは中央に置く（伸ばさない・端に寄せない） |
| VUA6002 | Prefab | Warning | RectTransform のピボットは中央に置く |
| VUA6003 | Prefab | Warning | UI の Prefab の根は等倍で保存する |
| VUA6004 | Prefab | Warning | Prefab に `Canvas` を持たせない |
| VUA6005 | Prefab | Warning | 文字に自動サイズ（TextMesh Pro の Auto Size・uGUI の Best Fit）を使わない |
| VUA6006 | Prefab | Warning | `Image` の枠を、画像の縦横比に合わせる（5% 以上違えば警告） |
| VUA6007 | Prefab | Warning | 素の `Button`（継承した部品も）を置かず、共通ボタンの Prefab を置く |
| VUA6008 | Prefab | Warning | ボタンに `SelectableSe` と `SelectableTween` を付け、`ButtonSe` は使わない |
| VUA6009 | Prefab | Warning | `[SerializeField]` の参照を空のまま残さない（空でよければ C# に `[CanBeNull]` を付ける） |
| VUA6010 | Prefab | Warning | 複製する見本を、使う側の Prefab に同居させない |
| VUA6011 | Prefab | Warning | 同じ形の兄弟は、1 つの Prefab にまとめる |
| VUA6012 | Prefab | Warning | `Show` / `Hide` を持つ View の Prefab は、根に `CanvasGroup` を付ける |
| VUA6013 | Prefab | Warning | 透明で保存する `CanvasGroup` は、入力も切っておく |
| VUA6014 | Prefab | Warning | シーンの UI は Prefab にして置く |
| VUA6015 | Prefab | Warning | シーンの `Canvas` は 1 つ |
| VUA6016 | Prefab | Warning | `CanvasScaler` は 1920×1080 に合わせる |
| VUA6017 | Prefab | Warning | フォントは決めたものだけを使う |
| VUA6018 | Prefab | Warning | Navigation に Explicit を使わない |
| VUA6019 | Prefab | Warning | Unity が付けた名前（`Image`・`Text (TMP)`・`〜 (1)` など）のままにしない |
| VUA6020 | Prefab | Warning | Prefab は種類ごとのフォルダに入れる |
| VUA6021 | Prefab | Warning | 文字だけが違うボタンの Prefab を作らない |
| VUA6022 | Prefab | Warning | UI の奥行き（z）は 0 にする |
| VUA6023 | Prefab | Warning | ボタンのクリックなどのイベントを、インスペクタで配線しない |
| VUA6024 | Prefab | Warning | 見せるだけの画像と文字は Raycast Target を切る |
| VUA6025 | Prefab | Warning | 納品された画像に色を重ねない |
| VUA6026 | Prefab | Warning | 同時に出る文字どうしを重ねない（間に濃い画像が挟まるものは対象外） |
| VUA6027 | Prefab | Warning | 文字の枠を、下の画像からはみ出させない |
| VUA6028 | Prefab | Warning | 選んでも見た目が変わらない部品を置かない |
| VUA6029 | Prefab | Warning | View と Prefab の名前をそろえる |
| VUA6030 | Prefab | Warning | 1 つの Prefab に View は 1 つ |
| VUA6031 | Prefab | Warning | 数の決まった並びに `LayoutGroup` を使わない |
| VUA6032 | Prefab | Warning | オブジェクトを無効にしたまま保存しない |
| VUA6033 | Prefab | Warning | 画面に出る日本語に訳を付ける（訳の表を持つゲームだけ） |
| VUA6034 | Prefab | Warning | 無くなった画像を指したままにしない |
| VUA6035 | Prefab | Warning | どこからも使われていない Prefab と View を残さない |
| VUA6036 | Prefab | Warning | 置いた所すべてで空の `[CanBeNull]` のフィールドを残さない |
| VUA6037 | Prefab | Warning | 押せる部品に、Raycast Target の有効な絵を付ける |
| VUA6038 | Prefab | Warning | 兄弟に同じ名前を付けない |
| VUA6039 | Prefab | Warning | 画面を開いたときに選ぶ部品の Navigation を None にしない |
| VUA6040 | Prefab | Warning | 元の Prefab に無いものを指す上書きを残さない |
| VUA6041 | Prefab | Warning | シーンに置いた Prefab の、中の値を上書きしない |
| VUA6042 | Prefab | Warning | 別々の Prefab に、同じ形を手で作らない |
| VUA6043 | Prefab | Warning | 画像を元の大きさより引き伸ばさない（1.1 倍を超えれば警告） |
| VUA6044 | Prefab | Warning | UI の大きさを倍率で決めない |
| VUA6045 | Prefab | Warning | 同じ絵を 2 つの画像ファイルで持たない |
| VUA6046 | Prefab | Warning | 画面の形が変わっても、部品を重ねない・枠から出さない・潰さない（確かめる大きさを決めたプロジェクトだけ） |

## Prefab とシーンのルール (VUA6xxx)

`src/Void2610.Unity.AssetLint` が `.prefab` と `.unity` を直接読んで調べます。使われていない Prefab や重複した画像のように、プロジェクト全体を見渡すルールもあります。Unity は起動しないので、`run-format.sh` からも CI からも、C# のルールと一緒に走ります。
自動修正はありません。

入れ子の Prefab で値を上書きしていれば、元の値に重ねてから判定し、上書きした側のファイルで報告します。置いた Prefab の根に Unity が書き写す、元と同じ値は数えません。`LayoutGroup` の子やスクロールの中身のように、ほかの部品が位置や大きさを決めているものは対象外です。

### 例外

Prefab に書いたコメントは Unity が保存時に消すので、例外はプロジェクトの `Assets/.editorconfig` に理由と一緒に書きます。書き方と優先順位は C# のルールと同じです。

```ini
# 借りた素材は直さない
[Plugins/**]
dotnet_diagnostic.VUA6001.severity = none

# 置く側でボタンの幅が変わるので、文字を追従させる
[Prefabs/Button/TextButton.prefab]
dotnet_code_quality.VUA6001.excluded_objects = Label, Icon
```

当たるものが無くなった例外は、その行で知らせます（VUA6000）。

### 画面の形が変わるゲーム

アンカーを中央だけにする `VUA6001` は、画面が 16:9 に決まっているゲームの決まりです。窓の形を自由に変えられるゲームでは、画面の端や親に合わせるアンカーが要るので、`VUA6001` を切り、代わりに確かめる Canvas の大きさを並べます。基準の 1920×1080 では離れている部品が、その大きさで重なる・親からはみ出す・潰れるときに知らせます（VUA6046）。

```ini
# 窓の形を自由に変えられるので、アンカーは端や親に合わせて使う
[*.{prefab,unity}]
dotnet_diagnostic.VUA6001.severity = none
dotnet_code_quality.VUA6046.canvas_sizes = 1920x1200, 2700x1080, 1920x1920
```

大きさは窓の画素数ではなく、`CanvasScaler` を通したあとの Canvas の大きさで書きます。Expand なら、1280×800 の窓は 1920x1200 になります。

### ボタンの音と演出を、自分の部品で付けるゲーム

`VUA6008` は、my-unity-utils の `SelectableSe` と `SelectableTween` がボタンに付いているかを確かめます。ゲームが自分の部品で音と演出を付けるなら、その名前を並べます。並べた部品が全部付いていないボタンを知らせます。

```ini
[*.prefab]
dotnet_code_quality.VUA6008.feedback_components = ButtonFeel
```

### ルールの足し方

1. `src/Void2610.Unity.AssetLint/Rules/` に、`AssetRule` を継承したクラスを 1 つ置きます。登録は要りません。

    ```csharp
    public sealed class PrefabCanvasRule : AssetRule
    {
        public override string Id => "VUA6004";

        public override IEnumerable<AssetDiagnostic> Check(UnityAsset asset, RuleOptions options)
        {
            if (!asset.IsPrefab) yield break;

            foreach (var canvas in asset.FindComponents("Canvas").Where(canvas => !canvas.IsNested))
                yield return AssetDiagnostic.At(canvas, "...");
        }
    }
    ```

    使われているかどうかのように、ファイル 1 つでは決められないルールは `ProjectRule` を継承し、プロジェクト全体を受け取って調べます。違反は `.prefab` のほか、`.cs` や画像のファイルにも出せます。

2. `UnityAsset` の階層は、入れ子の Prefab を展開した、Unity で開いたときと同じ形です。値は `SerializedProperty` と同じ名前で読みます (`component.Get("m_RaycastTarget")`)。自作の部品はスクリプトのファイル名で探せます。選べる部品・ボタン・View などの見分け方は、`Model/` の `Selectables`・`PointerInput`・`ViewNames` にまとめてあります。
3. 直す相手が元の Prefab なら報告しないようにします。値の違反は `component.Declares("m_Pivot")` で絞り、報告にも同じ値の名前を渡して、決めている行を指します。部品が付いていること自体の違反は `component.IsNested` で絞ります。
4. `config/.editorconfig`・この一覧・`unity-coding-standards` スキルの 3 か所に ID を書きます。一覧とスキルの表は同じ文にします。忘れたり、文がずれたりするとテストが落ちます。

## 使用方法

### ビルド

```bash
dotnet build -c Release
```

ビルド成果物は `src/Void2610.Unity.Analyzers/bin/Release/netstandard2.0/Void2610.Unity.Analyzers.dll` に出力されます。

### Unity プロジェクトへの導入

1. このリポジトリを Git サブモジュールとして追加します:

```bash
git submodule add <repository-url> unity-coding-standards
```

2. プロジェクトルートで初期化スクリプトを実行します:

```bash
./unity-coding-standards/scripts/init-unity-project.sh
```

既存ファイルがあるプロジェクトの移行はこのスクリプトの対象外です。新規セットアップ専用です。
このスクリプトは `.editorconfig`、`Directory.Build.props`、`Directory.Build.targets`、`FormatCheck.csproj` の symlink に加えて、共有 reusable workflow を呼ぶ `.github/workflows/format-check.yml` も作成します。

3. 必要なら個別にアナライザー DLL をビルドします:

```bash
dotnet build -c Release
```

4. 共有規約を適用した状態で `dotnet format` を実行します:

```bash
./unity-coding-standards/scripts/run-format.sh
```

個別コマンドの実行漏れを防ぐため、LLM や自動化からは `run-format.sh` の利用を推奨します。
CI では次のように検証モードで実行できます。

```bash
./unity-coding-standards/scripts/run-format.sh --verify-no-changes
```

## 共有ファイル

- `config/.editorconfig`: 命名規則、C# style、フォーマット設定
- `config/Directory.Build.props`: Analyzer DLL の参照設定
- `config/Directory.Build.targets`: Rider / MSBuild 向けの C# 言語バージョン最終上書き
- `config/FormatCheck.csproj`: `dotnet format` 用の共有プロジェクト
- `.github/workflows/`: Unity プロジェクトから呼ばれる reusable workflow 群（フォーマット検証 / Unity テスト / WebGL ビルド & デプロイ / Steam デプロイ）。一覧と使い方は [`.github/workflows/README.md`](.github/workflows/README.md) を参照
- `.github/actions/`: 上記 workflow 内で使う composite action 群（Unity セットアップ / WebGL ビルド / Discord 通知 / sops 復号）。詳細は [`.github/actions/README.md`](.github/actions/README.md)
- `scripts/init-unity-project.sh`: 新規 Unity プロジェクト向け初期化スクリプト
- `scripts/compile-without-editor.py`: エディタを開かずに、プロジェクトの全アセンブリをコンパイルして確かめるスクリプト（最後にエディタで開いたときの設定を使う。書き込みはしない）
- `scripts/notarize-mac-app.sh`: Unity が書き出した Mac 版に署名し、Apple の公証を通すスクリプト（Xcode に登録したアカウントを使う。`--rehearse` を付けると、手元の開発用の署名で同じ手順を通し、Apple へは送らない）
- `scripts/run-format.sh`: analyzers / whitespace / style と、Prefab とシーンの検査をまとめて実行するスクリプト（CI 用の `--verify-no-changes` 対応）
- [Claude Code のカタログ](.claude-plugin/marketplace.json) と [Codex のカタログ](.agents/plugins/marketplace.json) は同じプラグインを配布します。
- [プラグイン本体](plugins/unity-standards/) に共通の Skills と Hooks を置きます。
- `docs/` は各ガイドへのリンク集です。

## Claude Code と Codex の共通プラグイン

両方の CLI で `unity-standards@void2610-unity` を使います。Unity プロジェクトへの submodule 導入と、AI プラグインのインストールは別の手順です。プラグインには 7 個の Skills と 1 個の `PreToolUse` フックが含まれます。フックには Python 3 が必要です。

### Claude Code

```bash
claude plugin marketplace add void2610/unity-coding-standards
claude plugin install unity-standards@void2610-unity
claude plugin details unity-standards
```

既存のマーケットプレイスを更新する場合は `claude plugin marketplace update void2610-unity` に続けて `claude plugin update unity-standards@void2610-unity` を実行します。プロジェクト単位で導入した場合は `--scope project` を指定します。更新後に Claude Code を再起動してください。

### Codex CLI

```bash
codex plugin marketplace add void2610/unity-coding-standards
codex plugin add unity-standards@void2610-unity
codex plugin list --marketplace void2610-unity
```

新しいセッションで `/hooks` を開き、`unity-standards@void2610-unity` の `PreToolUse` を確認して信頼します。未承認のフックは実行されません。更新時は `codex plugin marketplace upgrade void2610-unity` の後に `codex plugin add unity-standards@void2610-unity` を再実行し、バージョンと信頼状態を確認してください。

### 共通ファイルの編集

| 変更内容 | 編集先 |
|---|---|
| スキルの手順と補助スクリプト | [skills/](plugins/unity-standards/skills/) の各ディレクトリ |
| イベントと実行コマンド | [hooks/hooks.json](plugins/unity-standards/hooks/hooks.json) |
| 動画の Git 登録を拒否する処理 | [hooks/video-guard.py](plugins/unity-standards/hooks/video-guard.py) |
| 配布名とバージョン | [Claude Code 用 manifest](plugins/unity-standards/.claude-plugin/plugin.json) と [Codex 用 manifest](plugins/unity-standards/plugin.json) |

両製品とも同じ `skills/` と `hooks/hooks.json` を読みます。スキルやフックを変更したら両 manifest のバージョンを揃えて上げます。フックのコマンドに使う `${CLAUDE_PLUGIN_ROOT}` は Codex でもプラグインのルートに展開されます。Claude Code は標準のフックファイルを自動検出するので、manifest に同じフックを重ねて登録しないでください。

既存の `.agents/skills` は共通ディレクトリへの相対リンクです。リンク単独ではフックは読み込まれません。以前にユーザー設定から `video-guard.py` を直接登録した場合は、プラグイン側の有効化を確認してから旧設定の該当エントリだけを外すと二重実行を防げます。Git フックは別途維持します。

### Skills 一覧

| skill | 内容 |
|---|---|
| `unity-coding-standards` | VUA ルール（アナライザー）に沿った Unity C# コーディング規約 |
| `liminal-palette-guide` | LiminalPalette（`liminal-*`）の運用方針。ランタイム検証をシナリオ資産化する運用ルール |
| `uloop-guide` | Unity Editor 操作（`uloop-*`）の運用方針 |
| `prefab-view` | Unity の UI View を Prefab + SerializeField で構築する標準手順 |
| `unity-automation-unblock` | uloop 自動操作中の Unity ダイアログ・モーダル・中断をコードで解消して自律進行する方法 |
| `submodule-workflow` | 自作ライブラリ (submodule 型 / UPM git パッケージ型) を修正するときの Git 運用方針 |
| `unity-worktree-guide` | [uaw で並行 Unity 開発](plugins/unity-standards/skills/unity-worktree-guide/SKILL.md)。CoW キャッシュ、セッション分離、安全な worktree 回収 |

`liminal-execute` などの `liminal-*` と `uloop-*` の操作スキルは各パッケージで配布されます。このプラグインはそれらの運用ガイドを提供します。

## ルールの抑制

特定の箇所でルールを無効化したい場合は `#pragma warning disable` を使用します:

```csharp
#pragma warning disable VUA1001
// ここでは警告が出ない
#pragma warning restore VUA1001
```

## テスト

```bash
dotnet test -c Release
```

Unity ルートのシンボリックリンクと、並行する 2 つの MSBuild の出力分離は、.NET 8 SDK と Python 3 のある環境で `python3 tests/test_format_worktrees.py` を実行して検証する。
