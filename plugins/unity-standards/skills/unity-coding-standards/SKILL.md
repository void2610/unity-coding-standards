---
name: unity-coding-standards
description: void2610 の Unity プロジェクト共通コーディング規約。Unity の C# コード（MonoBehaviour / ScriptableObject / ゲームロジック）を新規作成・編集・レビューするときに参照する。SerializeField の扱い、命名規則（private フィールドの `_` プレフィックス）、R3 の Subject<T> によるイベント、UniTask、式本体メソッド、メンバー宣言順序、enum の summary コメントなど、カスタム Roslyn アナライザー（VUA1001〜VUA5001）と、Prefab・シーンの検査（VUA6000〜VUA6046）で強制しているルールを説明する。UI の Prefab やシーンを作る・直すときも参照する。
---

# Unity 共通コーディング規約（void2610）

動画は作業ツリーの外に保存し、PR には必ず `gh pr edit <PR番号> --attach <動画ファイル>` で直接添付する。動画は一時リポジトリ、別ブランチ、Git LFS を含めて絶対に Git にコミットしない。添付に失敗した場合は認証と `gh pr edit --help` を確認し、解決できなければ停止して報告する。代替リンクの掲載や外部へのアップロードは禁止。

[`unity-coding-standards`](https://github.com/void2610/unity-coding-standards) リポジトリで配布しているカスタム Roslyn アナライザー（`Void2610.Unity.Analyzers`）と、Prefab・シーンの検査（`Void2610.Unity.AssetLint`）が強制する規約。Unity プロジェクトの C# と Prefab・シーンを書く／直す／レビューするときは、以下に沿うこと。CI では `run-format.sh --verify-no-changes` でこれらが検証される。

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

## 各ルールの意図と書き方

### Design

- **VUA1001 — SerializeField に防御的 null チェックを書かない**: `[SerializeField]` は Inspector で必ずワイヤリングされる前提。`if (_target == null) return;` のような防御コードは、本来 Inspector 設定漏れとして気づくべきバグを握り潰す。null なら早期に例外で気づかせる。空でよいフィールドには `[CanBeNull]` を付ける。付けたフィールドだけは有無を見てよい。
- **VUA1002 — `event` とデリゲートを持たない**: 通知は R3 の `Subject<T>` を持ち、外へは `Observable<T>` で公開する。通知でない `Func` などのフィールド・プロパティも持たず、値そのものか、インターフェースや小さな型で渡す。LINQ などの引数に渡すラムダは対象外。変え方そのものを渡す側が決め、1 回の計算の間だけ預かる処理は、値に置き換えると表せる範囲が狭まるので、`#pragma` で理由と一緒に抑制して関数のまま持つ。※自動修正されないため、購読側（`+=` / `-=`）も含めて手動で置き換える。
- **VUA1003 — `if (IsActive()) Cancel()` ではなく `TryCancel()`**: 「状態を確認してから操作」の 2 段構えは競合しやすい。`TryXxx()` として 1 メソッドに畳み、内部で状態確認と操作を完結させる。
- **VUA1004 — `StartCoroutine` 禁止**: コルーチンではなく UniTask（`async UniTask` / `CancellationToken`）で非同期を書く。キャンセル・例外・戻り値の扱いが素直になる。
- **VUA1005 — タプルの要素は 3 つまで**: フィールド・引数・戻り値・型引数・`var x = (a, b, c, d)` のどこでも、要素が 4 つ以上のタプルを使わない。`record` や `readonly struct` などの名前の付いた型にする。値を覚えて比べるためだけの束なら、そもそも要るのかを先に疑う（変化の通知を購読すれば要らないことが多い）。
- **VUA1006 — 型どうしで互いを持ち合わない**: 持たれる側は `Observable` で通知するだけにし、持つ側が判断する。入れ子の型と外側の型の組は対象外。
- **VUA1007 — `SetSelectedGameObject` を直接呼ばない**: フォーカスを管理する arinn と選択を取り合う。既定の要素やフォーカスの指定など、arinn の仕組みで選ぶ。
- **VUA1008 — UI の部品を実行時に組み立てない**: `Image`・`Canvas`・`CanvasGroup` などを `AddComponent` せず、Prefab に置いて `[SerializeField]` で参照する。エディタ拡張・デバッグ機能・テストは対象外。
- **VUA1009 — `Debug.Log` を使わない**: プロジェクトのロガーで出す。エディタ拡張とテストは対象外。
- **VUA1010 — `CanvasGroup` の状態は拡張メソッドで切り替える**: `alpha`・`interactable`・`blocksRaycasts` を並べて全部出す・全部隠す形は、my-unity-utils の `Show()` / `Hide()` にする。
- **VUA1011 — 別名なだけの public を作らない**: `OpenMenu() => Open()` のような入口は消し、呼び出し側が元のメンバーを使う。インターフェースの実装と override は対象外。
- **VUA1012 — トゥイーンを手で書かない**: ループの中で `deltaTime` を足しながら `Lerp` する形は LitMotion にする。動く目標を追う `SmoothDamp` は対象外。
- **VUA1013 — `[FormerlySerializedAs]` を使わない**: 改名したら Prefab やアセットのキーを書き換える。製品版を出した後は、プロジェクトごとに見直す。
- **VUA1014 — Presenter と Model はピュア C#**: `MonoBehaviour` を継承するのは View だけにする。
- **VUA1015 — 自分のフラグを毎フレーム見張らない**: `WaitUntil(() => !_isWaiting)` ではなく、`UniTaskCompletionSource` か `Observable` で完了そのものを待つ。
- **VUA1016 — 設定データを自分と同じ型で入れ子にしない**: 場面ごとに変える設定は、別の型 (継承した設定など) に持たせる。
- **VUA1017 — 必ずある参照に null チェックを書かない**: 無ければその場で例外にして、原因を隠さない。シーンによって無い View は `#pragma` で理由と一緒に抑制する。`Destroy` の直前や、待ちが取り消された後の `finally` で破棄済みかを見る形と、生成した後で探す形（戦闘の開始時など）は対象外。
- **VUA1018 — View の出し消しに `SetActive` を使わない**: `*View` の `Show` / `Hide` で View 全体を出し消しするときは `CanvasGroup` を使う。条件で変わる部品ごとの出し分けは対象外。
- **VUA1019 — 描く順をコードで変えない**: `SetSiblingIndex`・`SetAsFirstSibling`・`SetAsLastSibling` を使わず、Prefab に置いた順番で決める。掴んだものや選んだカードを手前に出すときだけ、`#pragma` と理由を書いて使う。
- **VUA1020 — 使わない欄を残さない**: コードに出てこない `[SerializeField]` は、値を入れても何も変わらない。欄ごと消し、Prefab に残った値も消す。
- **VUA1021 — View はロジックを持たない**: View には見せる値だけをメソッドで渡し、操作は `Observable` で知らせる。`Presenter`・`Service` のフィールドと、`[Inject]` での受け取りを警告する。
- **VUA1022 — 名前で探さない**: Prefab の中のものは `[SerializeField]` で指す。シーンにあるものは、そのための部品を置いて `FindFirstObjectByType` で探すか、LifetimeScope で渡す。名前で探すと、名前を直しただけで実行時に壊れる。
- **VUA1023 — View は部品を外へ出さない**: 押されたことは `Observable<Unit> OnStartClicked` のように知らせ、見た目を変えるときは View のメソッドにする。`Button` を `GameObject` や `Transform` に替えても、受け取った側は中の部品に届くので同じこと。フォーカスの行き先は `IFocusSource.DefaultFocusElement` で答え、中に物を置く場所は LifetimeScope から渡す。
- **VUA1024 — インスペクターの欄に書かない**: 実行時に変わる値は、別の private フィールドに持つ。`MonoBehaviour` のフィールドだけが対象で、`Reset` と `OnValidate` の中と、`Text` の `m_Text` のように参照先の DLL で宣言された欄は対象外。
- **VUA1025 — 待ちを止められるようにする**: `UniTask.Delay`・`WaitUntil` などと、動きの終わりを待つ `ToUniTask` に `CancellationToken` を渡す。View なら `destroyCancellationToken`、画面や戦闘ごとの処理なら、その画面が閉じるときに取り消すトークンを使う。

### Naming

- **VUA2001 — SerializeField に `_` を付けない**: `[SerializeField] private int health;`（`_health` にしない）。Inspector に表示される名前を素直に保つ。
- **VUA2002 — private フィールドは `_` 必須**: SerializeField でない純粋な private フィールドは `_camelCase`（例: `private int _counter;`）。VUA2001 と対になり、「`_` の有無」で SerializeField かどうかが一目で分かる。

### Style

- **VUA3001 — 単一文の public メソッドは式本体**: 本体が 1 文だけの public メソッドは `public int Double(int x) => x * 2;` の式本体形式にする。
- **VUA3002 — メンバー宣言順序**: クラス内のメンバーは規定の順序（アクセシビリティ・種別ごと）で並べる。順序は `.editorconfig` / アナライザーの定義に従う。
- **VUA3005 — 1 行に 1 メンバー**: 直前のメンバーと同じ行でメンバー宣言を始めない。行単位の置換や削除で改行ごと消えた連結 (`private int _a; private int _b;`) を拾う。`dotnet format whitespace` は宣言を行に分けないため、このルールで検出して自動修正する。
- **VUA3006 — 同じ enum を比べる `if` は `switch` にする**: `else if` の連なりと、並んだ `if` のどちらも対象。2 つまでは `if` でよい。
- **VUA3007 — 1 文だけの `if` は 1 行**: 1 行にして 120 桁を超えるものと、途中にコメントがあるものは対象外。
- **VUA3008 — Unity のオブジェクトは null と比べない**: 条件として使う比較だけが対象。`bool` の値が要る代入や戻り値では `!= null` のままでよい。
- **VUA3009 — 生の制御文字を書かない**: NUL などが混ざると Git がバイナリとみなす。`"\0"` のようにエスケープで書く。

### Documentation

- **VUA4001 — トップレベル enum メンバーに summary**: トップレベル（ネストしていない）enum の各メンバーに `/// <summary>` を付ける。

### Testing

- **VUA5001 — テストで秒数を待たない**: `WaitSeconds`・`WaitForSeconds`・`UniTask.Delay` を使わず、状態を条件に待つ。`Tests` フォルダと `*Scenarios.cs`・`*Test.cs` が対象。`run-format.sh` は `Assets/Tests` をこのルールだけで見る。

### Prefab

`.prefab` と `.unity` を直接読んで調べる。`Text` や `Image` を継承した自作の部品も、継承元と同じ部品として調べる。UI の組み方の全体は `prefab-view` スキルを見る。

#### 配置

- **VUA6001 — アンカーは中央**: アンカーを伸ばしたり端に寄せたりせず、大きさは `sizeDelta`、位置は `anchoredPosition` で決める。`LayoutGroup` の子やスクロールの中身など、ほかの部品が動かすものは対象外。画面が 16:9 に決まっているゲームの決まりなので、窓の形を自由に変えられるゲームでは切り、`VUA6046` で確かめる。
- **VUA6046 — 画面の形が変わっても崩れない**: 確かめる Canvas の大きさを、プロジェクトの `Assets/.editorconfig` に `dotnet_code_quality.VUA6046.canvas_sizes = 1920x1200, 2700x1080` の形で並べる。基準の 1920×1080 では離れている兄弟が重なる、親からはみ出す、潰れて消えるときに警告する。端に置くものは近い方の端に、親と一緒に広がるものは親に合わせて伸ばすアンカーにする。大きさを並べていないプロジェクトでは見ない。
- **VUA6002 — ピボットは中央**: 要素ごとに基準点を変えない。
- **VUA6003 — Prefab の根は等倍**: 0 のまま保存すると置いても見えない。大きさは `sizeDelta` で決める。
- **VUA6044 — 大きさを倍率で決めない**: Prefab の根より中でも `localScale` は 1 にし、`sizeDelta`・`fontSize` で大きさを決める。共通部品を置くときも、倍率ではなく大きさを変える。左右や上下の反転と、`Canvas` は対象外。カードのように、中身ごと同じ割合で大きさを変える部品だけ、理由を書いて例外にする。
- **VUA6022 — UI の奥行きは 0**: カメラで描く Canvas では、描く範囲から外れて消える原因になる。
- **VUA6026 — 同時に出る文字を重ねない**: Prefab の中で、有効な文字の枠が 1 割以上重なれば警告する。間に濃い画像が挟まるものと、入力欄の文字と案内の組は対象外。
- **VUA6027 — 文字の枠をはみ出させない**: Prefab の中で、下に敷いた画像から 8 px を超えて出れば警告する。
- **VUA6031 — 数の決まった並びに LayoutGroup を使わない**: 位置を数値で置く。実行時に増える並び、C# が子を `SetActive` で出し入れして詰め直す並び、文字の長さで大きさが変わる並びには使ってよい。

#### 文字と画像

- **VUA6005 — 文字の自動サイズを使わない**: 文の長さや言語で大きさが変わり、同じ役割の文字どうしがそろわない。いちばん長い文が収まる大きさを `fontSize` に決める。収まらなければ、文字を縮めずに枠か文を直す。字間 (`characterSpacing`) は詰めない。選択肢・設定の項目のように、長さがあまり変わらない文字のための決まり。カードの名前と効果・イベントの文章のように長さが大きく変わる文字は、固定にすると短い文まで小さくなるので、`Assets/.editorconfig` の `excluded_objects` で外して可変にしてよい。
- **VUA6017 — フォントは決めたものだけ**: 使ってよいフォントを、プロジェクトの `Assets/.editorconfig` に `dotnet_code_quality.VUA6017.allowed_fonts = 名前, 名前` で並べる。空のフォントはいつも警告する。
- **VUA6006 — 画像の縦横比を変えない**: 枠と画像の比が 5% 以上違えば警告する。枠を画像の比に合わせるか、Preserve Aspect を使う。枠線を決めてある Sliced と、Tiled は対象外。
- **VUA6025 — 納品された画像に色を重ねない**: 取り込んだ画像の Color を白にする。透明度だけなら変えてよい。Unity に付属の画像と、絵の無い板は対象外。
- **VUA6043 — 画像を引き伸ばさない**: 元の 1.1 倍を超えて大きくするとぼやける。枠を小さくするか、大きい絵を頼む。枠線を決めてある Sliced と、Tiled は対象外。単色の塗りは例外にしてよい。
- **VUA6034 — 無くなった画像を指さない**: 画像を入れ直して参照が切れると、画面に白い四角が出る。実行時に絵を差す枠は、空にしておく。
- **VUA6045 — 同じ絵を 2 つ持たない**: 中身がまったく同じ画像ファイルを警告する。1 つにまとめて参照をそろえる。NuGet のパッケージのアイコンは対象外。
- **VUA6033 — 見える日本語に訳を付ける**: 日本語を Prefab に書いた文字には `LocalizeStringEvent` を付けて、表のキーを選ぶ。訳を引く部品を自分で作っているゲームでは、表のキーを名前で持つ部品が同じオブジェクトに付いていればよい。C# が使っているフィールドから指している文字は、C# の側で訳を引くので対象外。表に無いキーも警告する。訳の表を持たないゲームでは見ない。

#### ボタンと選択

- **VUA6007 — 素の Button を置かない**: 共通ボタンの Prefab を入れ子にし、文字や大きさだけを変える。`Button` を継承した部品も同じ。共通ボタンを置くフォルダでは、プロジェクトの `Assets/.editorconfig` で切っておく。画面いっぱいで受ける「押すと進む」のような受け皿と、カードや山札のように View そのものが押せる部品は対象外。
- **VUA6008 — ボタンの音と演出**: my-unity-utils の `SelectableSe` と `SelectableTween` を付ける。パッドで選ばせない（Navigation が None の）ボタンでも、マウスで指したときに同じ音が鳴って同じ動きをする。選択の動きを Animator で付けていれば `SelectableTween` は要らない。`ButtonSe` は併せて付けると二重に鳴るので使わない。画面いっぱいの受け皿は対象外。ゲームが自分の部品で音と演出を付けるなら、プロジェクトの `Assets/.editorconfig` に `dotnet_code_quality.VUA6008.feedback_components = ButtonFeel` の形で名前を並べると、その部品が付いているかを確かめる。
- **VUA6021 — 文字だけが違うボタンの Prefab を作らない**: 置いた側で文字を変えれば済む。大きさ・画像・部品のどれかが違えば分けてよい。
- **VUA6018 — Navigation に Explicit を使わない**: 移動先は arinn が位置と C# の宣言から決めるので、手の配線は使われずに残る。
- **VUA6023 — イベントをインスペクタで配線しない**: ボタンのクリックは C# で `OnClickAsObservable` を購読する。スライダーなど、ほかの部品のイベントも同じ。インスペクタの配線は、検索しても見つからない。訳を文字へ入れる `LocalizeStringEvent` の配線は対象外。
- **VUA6028 — 選んだことが見て分かる**: Transition が無いか選択色が通常色と同じで、`ISelectHandler` を実装した部品も付いていなければ警告する。別のカーソルが重なって示す画面は、理由を書いて例外にする。選ばせない部品は Navigation を None にする。
- **VUA6037 — 押す範囲に当たり判定を付ける**: `VUA6024` の逆側。Raycast Target を切りすぎると、マウスで押せなくなる。
- **VUA6039 — 最初に選ぶ部品は選べる設定にする**: `defaultFocusElement` に入れる部品の Navigation を None にしない。None のボタンは共通の音と拡大がマウス専用の動きになり、選ばれているのに見た目が元へ戻る。

#### 入力と出し入れ

- **VUA6012 — 出し入れする View の根に CanvasGroup**: C# に公開の `Hide`・値を渡さない `Show`・`Show(bool)` のどれかがある View だけが対象。中身を渡すだけの `Show(値)` は、出ている部品の中身を差し替えるものなので数えない。`VUA1018` の Prefab 側。
- **VUA6013 — 透明なら入力も切る**: Alpha が 0 なのに Interactable か Blocks Raycasts が有効だと、見えないものが押せて、後ろの部品が反応しなくなる。
- **VUA6024 — 見せるだけのものは Raycast Target を切る**: 自分も祖先も操作を受けなければ警告する。`IPointerClickHandler` などを実装した自作の部品も、受けるものとして数える。窓の背景や暗幕のように後ろへクリックを通さない覆いには、my-unity-utils の `RaycastBlocker` を付けて示す。
- **VUA6032 — 無効にしたまま保存しない**: 有効にして保存し、隠すのは実行時に C# で行う。Prefab の根も同じ。シーンの根に置いた開発用の物は対象外。

#### Canvas とシーン

- **VUA6004 — Prefab に Canvas を持たせない**: シーンの Canvas の下に置き、前後は並び順で決める。
- **VUA6014 — シーンの UI は Prefab**: 画像・文字・ボタンをシーンに直接組まない。
- **VUA6015 — シーンの Canvas は 1 つ**: 前後は Canvas を分けずに、並び順で決める。世界に置く Canvas と、Canvas の中の Canvas は数えない。
- **VUA6016 — CanvasScaler の基準**: Scale With Screen Size、1920×1080 にそろえる。

#### 分け方と名前

- **VUA6010 — 複製する見本を同居させない**: `Instantiate` に渡すフィールドが同じ Prefab の中を指していたら警告する。見本を別の Prefab に分ける。
- **VUA6011 — 同じ形の兄弟をまとめる**: 部品と子の構成が同じ兄弟が 2 つ以上あれば警告する。子を持たない単純なものは数えない。
- **VUA6042 — 同じ形を Prefab ごとに作らない**: 部品・子の構成・絵がすべて同じ組が、別々の Prefab にあれば警告する。1 つの Prefab に分けて入れ子にする。絵も自作の部品も無い箱に文字を載せただけの組は数えない。
- **VUA6035 — 使わないものを残さない**: どのアセットからも指されず、コードの文字列にも名前が出ない Prefab と、どこにも付いていない View を警告する。Addressables のグループに入れたものは、使っているとみなす。
- **VUA6019 — Unity が付けた名前を残さない**: E2E は UI を名前の道筋で指すので、役割の分かる名前にする。
- **VUA6038 — 兄弟に同じ名前を付けない**: 同じ名前が並ぶと、名前の道筋で指したときに片方にしか届かない。
- **VUA6020 — Prefab はフォルダに分ける**: `Assets/Prefabs` の直下に置かない。`Effect` と `Effects` のような、単数形と複数形だけが違うフォルダも作らない。
- **VUA6029 — View と Prefab の名前をそろえる**: 根に付けた `〜View` と、Prefab のファイル名を同じにする。同じ View の Prefab を 2 つ目に作るときは、違いだけを Prefab Variant に持たせる。Variant の名前は決めない。
- **VUA6030 — 1 つの Prefab に View は 1 つ**: 中の View は別の Prefab に分けて入れ子にする。

#### 参照と例外

- **VUA6009 — 参照を空のまま残さない**: `VUA1001` は配線されている前提で null チェックを禁じている。その前提を Prefab の側で確かめる。空なら、まずそのフィールドが要るのかを見る。どこでも使わないなら外し、使う所と使わない所が混ざるなら部品を分ける。空であることに意味があるときだけ、C# に `[CanBeNull]` を付けて示し、有無を見てよい。
- **VUA6036 — どこでも空の欄を残さない**: `[CanBeNull]` を付けても、置いた所すべてで空なら使っていない。フィールドごと外す。
- **VUA6040 — 宙に浮いた上書きを残さない**: 元の Prefab を作り直すと、置いた側で決めた大きさや色が、知らせも無く効かなくなる。要る値は付け直し、要らなければ消す。
- **VUA6041 — シーンで中身を変えない**: シーンに置いた Prefab は、根の位置と大きさだけを変える。中の値は Prefab の側で決める。シーンの物を指す配線は対象外。
- **VUA6000 — 要らなくなった例外は消す**: 例外に書いたオブジェクトやファイルに、もう違反が無ければ `Assets/.editorconfig` の行で知らせる。残すと、次に同じ名前で入った違反まで見逃す。

## ルールの抑制

局所的に無効化したいときだけ `#pragma warning disable` を使う（濫用しない）:

```csharp
#pragma warning disable VUA1001
// ここでは警告が出ない
#pragma warning restore VUA1001
```

Prefab とシーンの例外は、プロジェクトの `Assets/.editorconfig` に理由と一緒に書く（Prefab の中のコメントは Unity が消すため）:

```ini
# 置く側でボタンの幅が変わるので、文字を追従させる
[Prefabs/Button/TextButton.prefab]
dotnet_code_quality.VUA6001.excluded_objects = Label
```

## 導入・フォーマット

リポジトリを submodule として追加し、`scripts/init-unity-project.sh` で `.editorconfig` / `Directory.Build.props` / `Directory.Build.targets` / `FormatCheck.csproj` を symlink する。整形は個別コマンドではなく `scripts/run-format.sh`（analyzers / whitespace / style をまとめて実行）を使う。CI では `run-format.sh --verify-no-changes`。詳細は [リポジトリの README](https://github.com/void2610/unity-coding-standards) を参照。
