---
name: prefab-view
description: '**Unity の UI View (MonoBehaviour) を実装・新規作成・修正するときは必ずこのスキルを呼ぶこと。** 画面・パネル・ダイアログ・オーバーレイ・リスト等、Image / TMP / Button / CanvasGroup を含む UI を伴う View を作るあらゆる場面で発動する。Prefab + SerializeField で構築する手順を定める。'
---

# prefab-view

動画は作業ツリーの外に保存し、PR には必ず `gh pr edit <PR番号> --attach <動画ファイル>` で直接添付する。動画は一時リポジトリ、別ブランチ、Git LFS を含めて絶対に Git にコミットしない。添付に失敗した場合は認証と `gh pr edit --help` を確認し、解決できなければ停止して報告する。代替リンクの掲載や外部へのアップロードは禁止。

Unity の UI View を **最初から Prefab + SerializeField** で作るための標準手順。UI 階層をコードで組む (`new GameObject` / `AddComponent` で Image / TMP / Button / CanvasGroup 等を生成する) ことは禁止 (CLAUDE.md「UI構築原則」)。**新しい View を実装するとき、コードで UI を組み始める前にこの手順に沿う。**

## 大原則

- **View 実装 = Prefab を組む作業 + そこへ振る舞いを与える薄い MonoBehaviour**。UI の見た目・階層は Prefab に、View スクリプトは `[SerializeField]` 参照と表示ロジックだけを持つ。
- View だけが MonoBehaviour。Presenter / Model はピュア C# (DI設計原則)。
- **View クラスと Prefab ファイルは 1:1 で対応させる** (例: `ChoiceView.cs` ↔ `ChoiceView.prefab`)。1 つの Prefab に複数の View コンポーネントを同居させない。同居している既存 Prefab を触るときは、担当する View を独立 Prefab へ切り出してから作業する (下「既存 View の Prefab 化 (是正)」)。
- **画面比率が 16:9 に固定のゲームでは、UI の RectTransform はアンカー・ピボットとも中央 (0.5, 0.5) 以外を使わない**。画面の形が変わるゲームのアンカーは、下「画面の形が変わるゲームのアンカー」に従う。ストレッチアンカー (min≠max) や四隅・辺寄せアンカーは禁止。サイズは `sizeDelta`、位置は `anchoredPosition` で明示する (基準は CanvasScaler の ReferenceResolution)。全画面要素も anchor 中央 + sizeDelta=ReferenceResolution で表現する。
- コードで手続き的に UI GameObject を新規生成しない。Prefab に置いた既存オブジェクトを操作 (色・文字の差し替え / CanvasGroup の表示切替 / LitMotion で animate) するのは可。
- **`Assets/Scripts/Utils/Core/Extensions/LitMotionExtensions.cs` に既存のアニメーション拡張メソッド群がある。View のアニメーション・表示演出はこのファイルを起点に考える** (フェード・スライド等、`CanvasGroup` / `Image` / `TextMeshProUGUI` / `SpriteRenderer` / `RectTransform` 等の拡張が揃っている)。新しい演出が要る場面では **まずこのファイルを grep してから** `LMotion.Create(...)` を書き始める (詳細は下「鉄則: 表示/非表示は CanvasGroup、アニメーションは LitMotion + Utils 拡張メソッド」)。

ファイルから判定できる決まりは `run-format.sh` が検査する (`VUA6000`〜`VUA6046`、一覧は `unity-coding-standards` スキル)。組み終えたら必ず走らせる。外す必要があるものは、`Assets/.editorconfig` に理由と一緒に例外を書く。

## 中核の設計判断: 固定要素 と 反復要素 を分ける

作る UI を 2 種類に仕分けてから Prefab を設計する。

| 種別 | 例 | 置き場所 | View からの参照 |
| --- | --- | --- | --- |
| **固定要素** (1 個で、表示/非表示を切り替えるだけ) | ルート / コンテナ / タブバー / 全画面プレビュー / 閉じるボタン / ラベル | View の Prefab **内**に配置 | `[SerializeField]` で直接参照 |
| **反復要素** (データ数だけ動的に増減する) | タブ / グリッドのセル / リスト行 / トースト | **独立した Prefab ファイル**に切り出す | `[SerializeField] GameObject xxxPrefab` を保持し `Instantiate` |

**反復要素を独立 Prefab に切り出す理由**: View 本体の Prefab に「非活性テンプレート」を同居させる方式より、Prefab ファイルが分かれる方が **git の差分がファイル単位で追え、編集の衝突も減る**。テンプレートを View 内にコピーとして持たない。

`Instantiate(xxxPrefab, parent)` は正当な生成 (Prefab 参照からの複製)。禁止されるのは `new GameObject` / `AddComponent` での階層組み立て。

## 鉄則: プリミティブ UI は既存 Prefab を必ず探して再利用する

ボタン・テキスト・トグル・スライダー等の **UI プリミティブは自前で組まない**。プロジェクトには基底 Prefab が **必ず存在する** ので、まず探して再利用する。
同じ見た目・挙動 (SE / ホバー演出 / フォント配線) が全 View で揃い、二重メンテを避けられる。
基底が見つからない場合、ユーザーに新規作成の可否を確認する。

- **着手前に必ず** `ls Assets/Prefabs/UI/Buttons/` と `Assets/Prefabs/UI/<機能>/` を確認する。ボタンなら `TextButton` / `IconButton` / `ChoiceButton` 等、設定 UI なら `Settings_*` が既にある。
- 同種の要素が 2 つ以上 (例: OK / キャンセルの 2 ボタン) あれば、それらは **同一プリミティブの複数インスタンス**。手製で 2 回組まず、基底 Prefab をネスト配置 (固定数なら View Prefab 内にネスト prefab インスタンス、可変数なら `Instantiate`) して、ラベル文字やクリックだけを差し込む。
- 基底 Prefab をネストすれば、フォントも SE もホバー演出もその Prefab 側の設定を継承する (View 側でフォント配線しない)。
- 基底が見つからない・機能不足なら、まず基底 Prefab 側を拡張できないか検討する (手製の一点物を増やさない)。

`new GameObject(...) + AddComponent<Button>()` や TMP を手で組み立てるのは、この探索をサボった兆候。まず既存 Prefab を探す。

## 鉄則: 表示/非表示は CanvasGroup、アニメーションは LitMotionExtensions.cs を起点にする

- アニメーションは **LitMotion (`LMotion`) を使う**。`Coroutine` + 手書き lerp や `Update` でのフレーム毎手動補間は書かない。
- **`LMotion.Create(...)` を直接組み立てる前に、必ず `Assets/Scripts/Utils/Core/Extensions/LitMotionExtensions.cs` を grep して既存の拡張メソッドを探す** (車輪の再発明禁止 → [[check-utils-before-implementing]])。フェード: `CanvasGroup.FadeIn(duration)` / `FadeOut(duration)` / `FadeTo(duration, alpha)`、`Image.FadeIn` / `FadeOut`、`TextMeshProUGUI.FadeIn` / `FadeOut` など。完了時に `interactable` / `blocksRaycasts` を追従させる後処理も内包済みなので、手動で `LMotion.Create(...).BindToAlpha(...)` を書く前に必ず確認する。
    - 該当する拡張が無い場合のみ `LMotion.Create(...)` を直接組み立てる。その際も、他 View で同じ動きが今後も要りそうなら `LitMotionExtensions.cs` に拡張メソッドとして足すことを検討する (一点物として View 内に埋め込まない)。
- View やその子要素の表示/非表示は **`GameObject.SetActive` ではなく `CanvasGroup` を積極的に使う** (`alpha` / `interactable` / `blocksRaycasts`)。フェード演出が後から必要になっても構造を変えずに済み、`SetActive(false)` で失われる「非表示中もコルーチン/Tween/RectTransform 計算を継続させたい」ケースにも対応できる。
    - 即時切り替えでよい箇所は `Void2610.UnityTemplate.CanvasGroupExtensions` の `Show()` / `Hide()` を使う (`alpha`/`interactable`/`blocksRaycasts` を一括設定、手で3行書かない)。
    - フェードが要る箇所は上記 `LitMotionExtensions.cs` の `CanvasGroup.FadeIn()` / `FadeOut()` を使う。
    - `SetActive` を使ってよいのは、非表示中に一切の処理 (Tween 状態・RectTransform 計算・子オブジェクトの Update) を継続させる必要がない、純粋な ON/OFF のみ (例: ページめくりで前面画像を丸ごと隠す等)。表示状態の一部としてフェード演出が絡む対象は CanvasGroup にする。
    - 見える要素 (文字・絵) を出し消しする瞬間に、周りで別の演出 (画面のフェード・ページ送り・字幕のフェード) が動いているなら、その演出と同時・同じ尺で `FadeIn` / `FadeOut` する。隣の部品が `SetActive` で切り替えていても、それが透明なボタンや入力の受け皿なら前例にしない (例: 紙芝居の「クリックで進む」を、隣の送りボタンに倣ってページのにじみ送りの最中に `SetActive(false)` で一瞬で消し、差し戻された)。

## 鉄則: Canvas を新規に作らない

**シーンの Canvas は原則 1 つ**。View / オーバーレイ / ダイアログの Prefab に `Canvas` (+ `CanvasScaler` / `GraphicRaycaster`) を持たせない。UI ルートは素の `RectTransform` (全画面でも anchor 中央 + sizeDelta=ReferenceResolution。上「大原則」のアンカー規則) にし、**シーンの既存 Canvas 配下に配置する** (`InstantiatePrefab(prefab, canvas.transform)`)。既存 View も Canvas を持たず単一 Canvas 配下にぶら下がる形にする。

- 前面に出したいだけなら Canvas を足さず、同一 Canvas 内で **Prefab やシーンの並びの末尾に置く**。描画順は階層順で決まる。コードから `SetAsLastSibling` などで並べ替えない (`VUA1019`)。
- 別 Canvas / `overrideSorting` / 専用 sortingOrder が本当に要る特殊用途 (別カメラ描画・ワールド空間 UI 等) は、**着手前にユーザーへ明示許可を求める**。勝手に増やさない。
- `RectTransform` の `m_LocalScale` は、Prefab のルートも中の要素も `{1,1,1}` にする (0 のまま保存すると実行時に UI 全体が消える)。大きさは `sizeDelta` と `fontSize` で決め、共通部品を置くときも倍率ではなく大きさを変える。画像は元の大きさより引き伸ばさない。

## 鉄則: アンカーは center/middle を既定にする

UI 要素の `RectTransform` は **center/middle プリセット (anchorMin = anchorMax = pivot = (0.5, 0.5)) + 明示的な `sizeDelta`** で配置するのを既定とする。カスタムの分数アンカーやストレッチ (anchorMin ≠ anchorMax) を独自判断で使わない。

- サイズはデザイナが Inspector の数値で直接調整できる形 (px 指定) が最優先。分数アンカーは親サイズ依存で意図が読めず、調整もできない。
- ストレッチが本当に必要なのは「親に常に追従する全画面オーバーレイ / コンテナ」だけ。それも既存 View の慣例に合わせ、迷ったら center/middle + 実寸で置く。
- 実寸が分からないときは、シーンの実インスタンスで `rect` を測ってから値を写す (ストレッチ連鎖の Prefab 単体では寸法が解決できない)。

## 鉄則: UI 要素を決め打ちでインスタンス化しない (描画順は Hierarchy 順で決まる)

Canvas 配下の描画順は **sibling (Hierarchy 内の並び順) で決まる**。`LifetimeScope.Configure` 等のコードから `Object.Instantiate(prefab, parent)` を呼んで複数 View を実行時生成すると、その瞬間の呼び出し順がそのまま sibling 順 = 描画順になる。呼び出し順を後から並べ替えたり登録を1つ追加しただけで描画の前後関係が変わり、後から気づきにくい表示崩れを生む。

**第一候補は「実行時 Instantiate をやめて Prefab を Scene に事前配置する」こと** (`transform.SetSiblingIndex(...)` 等でコードから帳尻合わせするのは、事前配置で足りるはずの問題をコードで解決しようとしている code smell)。

- 描画順が意味を持つ複数の View / Part は、Prefab インスタンスとして **Scene の Hierarchy に編集時から並べておく** (`PrefabUtility.InstantiatePrefab` で配置し、Prefab リンクを保ったまま並び順を Hierarchy 上で確定させる)。
- `LifetimeScope` 側は `Object.Instantiate(...)` ではなく、他の共有 View (`BackgroundView` / `AudioChannelView` / `CenterImageView` 等) と同じ **`Object.FindFirstObjectByType<T>(FindObjectsInactive.Include)` で解決する**のが本プロジェクトの規約。Instantiate 由来の複数 View は例外ではなく、この規約に合わせる。
- 借用中の他 View の `transform.parent` を配置先に使い回すのも避ける (借用元を削除・移動すると巻き添えで壊れる上、並び順の意図も見えなくなる)。専用の空 `RectTransform` コンテナ (例: `PuzzlePartRoot`) を Hierarchy 上に用意し、その配下に意図した順で並べる。

## 鉄則: 画面比率は 16:9 固定。アンカー/プリセットは変えず、相対座標とサイズで制御する

**画面比率は 16:9 に完全固定**で、解像度が変わるレスポンシブ対応は行わないのを既定とする (窓の形を自由に変えられるゲームは、次の「画面の形が変わるゲームのアンカー」)。この前提があるため、要素の配置調整は **アンカー (`m_AnchorMin`/`m_AnchorMax`) やプリセットを変更するのではなく、`m_AnchoredPosition` (相対座標) と `m_SizeDelta` (サイズ) の数値だけで行う**。

- 既存要素の位置・サイズを調整するときは、**アンカー・ピボットのプリセットには触れず**、同じアンカーのまま `anchoredPosition` / `sizeDelta` を変更する。アンカーを変えると「基準点が変わる」ため既存の座標計算・スクリプト側のレイアウト前提 (中央寄せ計算等) が壊れやすく、原則として変更しない。
- 新規要素は **アンカー・ピボットとも中央固定 `0.5,0.5`** で作る (上「大原則」)。既存要素がストレッチ等で組まれていても手本にせず、触る機会に中央固定へ是正する。アンカー方式が混在すると、後から座標を追う人間にとって計算が複雑になる (「このオブジェクトはどの基準点から何px か」を要素ごとに調べ直す必要が生じる)。
- アンカーのプリセット変更が本当に必要な特殊ケース (例: 動的にアスペクトへ追従させたい要素を新規に作る等) は、**着手前にユーザーへ明示確認する**。勝手に変更しない。

## 画面の形が変わるゲームのアンカー

窓の形を自由に変えられるゲームと、縦横比の違う端末で遊ぶゲームでは、アンカーを使い分ける。どちらのゲームかは、`Assets/.editorconfig` が `VUA6001` を切って `VUA6046` の `canvas_sizes` を並べているかで分かる。

- 画面の隅や辺に置くもの (ボタン・知らせ・道具の列) は、**いちばん近い端** に付ける。中央に付けたまま大きくずらすと、縦長や横長の画面で浮いて、伸ばした隣の部品と重なる
- 親と一緒に広がるもの (一覧・背景・暗幕) は、親に合わせて伸ばし、余白を `offsetMin` / `offsetMax` で決める
- 画面の真ん中に出す窓は、中央に付けて実寸で置く
- 同じ列に並ぶものは、同じ端に付ける。1 つだけ付け先が違うと、そこだけ列から外れる
- `VUA6046` は、並べた大きさで部品が重なる・はみ出す・潰れるときに知らせる。C# が実行時に位置を決めるものは分からないので、実際の画面を同じ大きさで撮って見る

## 手順 (新規 View 実装)

### 1. 設計する

- この View が表示する UI を洗い出し、**固定要素 / 反復要素**に仕分ける (上表)。
- **UI プリミティブ (ボタン・テキスト等) は先に既存 Prefab を探す** (`ls Assets/Prefabs/UI/Buttons/` 等)。見つけた基底 Prefab を再利用する前提で設計する (上「鉄則」)。
- 反復要素ごとに独立 Prefab を 1 つ作ると決める (例: リスト → `XxxRow.prefab`、グリッド → `XxxCell.prefab`)。
- レイアウト制御を決める。反復要素を並べる親に GridLayoutGroup / VerticalLayoutGroup 等を置き、セル側でサイズを持たせない設計にする。
- 配置は既存要素のアンカー方式に合わせ、`anchoredPosition`/`sizeDelta` の相対値で決める (上「鉄則: 画面比率は 16:9 固定」)。

### 2. View スクリプトを書く

- 固定要素は `[SerializeField]` フィールド、反復要素は `[SerializeField] GameObject xxxPrefab`。
- 表示/非表示の切り替えが要る固定要素は `[SerializeField] CanvasGroup` で持つ (`GameObject` で持って `SetActive` するのではなく)。表示演出は `CanvasGroupExtensions.Show()/Hide()` かフェードが要れば `LitMotionExtensions` の `FadeIn()/FadeOut()` を使う (上「鉄則: 表示/非表示は CanvasGroup」)。
- 反復生成は `Instantiate(xxxPrefab, parent)` → 中の Image/TMP/Button を `GetComponent` / `GetComponentInChildren` で取り出して値を差し込む。独立 Prefab はアクティブなルートで保存するので複製後の `SetActive(true)` は不要。
- **`[SerializeField]` に手動 null チェックを書かない** (アナライザ `VUA1001`。設定ミスは即クラッシュさせる方針)。`FindFirstObjectByType` で得た View も同様。
- **フォントをコードで配線しない** (`FindFirstObjectByType<TMP_Text>().font` や `xxx.font = template.font` は書かない)。フォントは Prefab の TMP にエディタ設定する。
- Presenter からは `FindFirstObjectByType<XxxView>()` で取得する (Presenter コンストラクタ、DI設計原則)。
- コメントは非自明な WHY のみ 1 行 (CLAUDE.md Comments)。

### 3. Prefab を uloop の dynamic code で構築する

UI 階層の組み立ては `uloop execute-dynamic-code` (Editor操作skill) でまとめて行う。
**uloop は MCP ではなく CLI ツールである。`uloop-*` skill から利用すること (→ `uloop-guide` skill)。**

- View 本体 Prefab: ルート (RectTransform) + 固定要素を組み、View コンポーネントを付ける。
- 反復要素 Prefab: 中身を組んで `SaveAsPrefabAsset(go, "Assets/Prefabs/UI/**/XxxCell.prefab")` で独立ファイル化。**アクティブなルート** (`SetActive(true)`) で保存する。
- **SerializeField の配線**: `new SerializedObject(view)` → `FindProperty("フィールド名").objectReferenceValue = 参照` → `ApplyModifiedPropertiesWithoutUndo()`。反復要素 Prefab は `AssetDatabase.LoadAssetAtPath<GameObject>(path)` で読んで配線。
- `PrefabUtility.LoadPrefabContents` / `SaveAsPrefabAsset` / `UnloadPrefabContents` で開閉。
- dynamic code 内で `Object` は曖昧参照になるため `UnityEngine.Object.DestroyImmediate` と明示する。
- **落とし穴**: `FindProperty` はコンパイル済みアセンブリのフィールドを引く。C# のフィールドを追加・改名したら **先に `uloop-compile` してから**配線 dynamic code を流す (未コンパイルだと `FindProperty` が null → NRE)。
- 表示演出が要る固定要素は `CanvasGroup` コンポーネントを付けて配線する (Image 単体に頼らない)。アニメーションの実装自体はスクリプト側で `LitMotionExtensions.cs` の既存拡張を使う (上「鉄則」)。

### 4. 検証

1. `uloop-compile` (ForceRecompile) → `uloop-get-logs` (Error) で 0 件。
2. `uloop clear-console` して再コンパイルし、構築途中の一過性エラー (`SerializedObjectNotCreatableException` 等) が残っていないか確認。
3. `./unity-coding-standards/scripts/run-format.sh` を実行し警告全文を確認 (`warning|error|IDE[0-9]|VUA[0-9]|Unable to fix`)。
4. ロジックは PlayMode の `[LiminalScenario]` で検証する (無ければ書き足す。検証はシナリオ化して回帰コーパスを育てる → `liminal-palette-guide` skill)。`uloop-run-tests --test-mode PlayMode`。
5. 見た目は Play モードで目視。反復要素の実データが無いと確認できない場合は `uloop-execute-dynamic-code` で View の MonoBehaviour を直接見つけ、ダミーデータで `Show(...)` 等を駆動して目視できる状態を作る。Presenter はピュア C# なので `FindFirstObjectByType` では拾えない (View を直接叩く)。
6. 出し入れのある要素は、シナリオで状態 (出ている / 消えた) が通っても完了にしない。出し入れの瞬間を実行中の画面で連続して撮り、周りの演出と揃っているかを動きで確かめる。出し方・消し方 (即時か、どの演出と同時か、尺) も見た目の値なので、候補を動きで示して選んでもらう。
7. ボタンを自動で押す検証では、押せるようになるまで待ってから押す。出し入れの間は入力を切ってあるので、画面が出た直後に押すと空振りし、次の手順で失敗する。「出ている」ではなく「選べて、`IsInteractable()` が真」を待つ条件にする。
8. 閉じている画面も、Prefab では見える状態で保存する。透明・入力なしの上書きはシーンに置いた側だけに持たせる。透明なまま保存すると、Prefab を開いた人が何も見えず、手で直せない。

### 5. 動きを 1 コマずつ確かめる

動きを作る・直すときは、変更の前後を同じ操作で撮り、数値と動画の両方で見る。Play へ入り、撮る画面を出してから実行する (uloop・noema・UniTask のあるプロジェクト向け。動画の書き出しは ffmpeg と Pillow を使う)。

```bash
D=<このスキルのフォルダ>/scripts
$D/film.py <プロジェクト> <前のフォルダ> act.cs eye_ Arrow       # 操作しながら 1/60 秒刻みで撮る。末尾は、追いかける絵や文字の名前の頭
$D/steps.py <前のフォルダ>                                       # 1 コマで大きく変わった所 (位置・大きさ・濃さ)
video="$(mktemp -d)/out.mp4"
$D/movie.py "$video" <前のフォルダ>:<後のフォルダ>:マウス [...]    # 左右に並べた動画
gh pr edit <PR番号> --attach "$video"
```

`act.cs` には、仮想マウスと仮想パッドの操作を順に書く。

```csharp
await Drag(At("SortingPuzzleView/chips[3]"), At("SortingPuzzleView/bins[1]"));
await Go("Left"); await Press(); await Wait(0.5f);
```

- **合格の条件**: 掴む・置く・戻る・選び直すのどれでも、位置が 1 コマで跳ばず (目安は 100px。画面の端から戻るような長い動きを除く)、大きさと濃さが 1 コマで変わらない。止め絵を並べても、重なりの前後が途中で入れ替わって見えない
- 着地や収まりの終わりに、弾み (バウンド) や祝う跳ねを足さない。弾みが多いと安っぽく見える。止める所でそのまま止め、手応えは音を着地の瞬間に合わせて出す
- 演出の途中で操作を割り込ませる (落ちている途中で掴む、持ったままウィンドウを開く・画面を離れる、続けて素早く操作する)。置き去りの部品と例外が無いことまで見る
- 動く絵を LayoutGroup の子にすると、並べ直しのたびに位置を取り合う。並べる置き場所と、動く絵 (その子) に分ける

### 6. ドット絵の UI を格子に乗せる

低い解像度で描いて整数倍に拡大するゲームでは、UI も背景と同じ格子に乗せる。半ドットずれると線の太さが揃わないが、実寸の画面を眺めても気付けない。必ず測る。

```bash
uv run --with pillow --with numpy python3 <このスキルのフォルダ>/scripts/grid.py 480x270 <実画面の画像>...
```

- **合格の条件**: すべての画面でずれた升目が 0。看板・計器・一覧のほか、出し入れの途中、部屋や項目の名前が最も長い画面、窓の幅が奇数の画面も撮る
- 大きさは整数にする。基準点が真ん中の部品は、幅や高さが奇数のとき位置に 0.5 を足す
- 中央揃えの TMP は字が半ドットずれる。`OnPreRenderText` で 1 字ずつ頂点を格子へ寄せる。寄せる基準は枠の真ん中ではなく左下 (`rect.min`)。枠の幅が奇数だと、真ん中が格子から外れている
- `RectMask2D` は縁の 2 画素を半透明にする。画面の外を隠すだけなら、黒い板を最前面に置く
- ドット絵のフォントは、字を描いた大きさ (12px など) だけで使う。字形はフォントの全文字を Static のアセットへ焼いておく。Dynamic のままだと、Play で使った字が書き込まれて差分が出る

## 既存 View の Prefab 化 (是正)

既にコード生成で組まれた View を直す場合も設計判断は同じ。追加で:

- 既存 Prefab の階層を `grep -nE "m_Name:" <prefab>` で掴み、動的生成メソッド (`Build...` / `Create...` / `Ensure...`) を洗い出す。
- View 内に一旦テンプレートを組んで独立 Prefab へ切り出す場合は、`SaveAsPrefabAsset(child.gameObject, newPath)` の後に `DestroyImmediate` で View 内から除去してから配線する。
- 既存コードにランタイム生成が残っていても手本にしない。触る箇所を Prefab 化していく。

### 倍率で作られた View を実寸に直す

`m_LocalScale` を 1 に戻すときは、中の長さをすべて同じ倍率で掛け直す。枠と位置だけを直すと、動いている間や実行時に作る子だけがずれる。

- Prefab: `sizeDelta`・`anchoredPosition`・`fontSize` (可変なら最小と最大も)・文字の余白・9 スライスの `pixelsPerUnitMultiplier` (逆数)・影の距離・Layout の間隔と余白
- 動き: `.anim` だけでなく、`.controller` の中に埋め込まれたクリップの `m_AnchoredPosition` と `m_SizeDelta` (接線も)
- 実行時に作る子の Prefab (一覧の行・選択肢・目盛り)。親の倍率が掛かっていた分を大きさへ移す
- コードの定数と、シーンやインスペクターにある長さの欄 (視差で動く距離、ずらす距離)
- 1 つの Prefab を画面ごとに違う大きさで見せるもの (カードなど) は、中身を上書きで持たず倍率のまま残し、検査の例外に理由を書く

**合格の条件**: すべての Prefab とシーンを前後で描いて画素で比べる。動くものはクリップを 1 コマずつ進め、部品の枠の差を 0.1px 以内にする。実際の画面でも、選んだ状態・押した状態まで撮り比べる (止め絵が同じでも、ボタンの状態ごとのクリップや視差はずれていることがある)。

## 注意

- フォント SDF アセット (`*SDF.asset`) がエディタ由来で差分に出ることがある。作業と無関係なら `git checkout` で破棄しコミットに含めない (不整合な multi-atlas SDF は TMP のクラッシュ源になり得るノイズ)。
