# Composite Actions

reusable workflow の内部で共通化されているビルディングブロック。基本的にこれらを呼び出し側リポから直接使うことは少ないが、独自 workflow を組む場合に利用できる。

| Action | 用途 |
|---|---|
| [`testflight`](testflight/) | [TestFlight 配信](../workflows/README.md#testflight)のプロジェクト準備、署名、書庫の検証と内部配信 |
| [`setup-unity-project`](setup-unity-project/) | self-hosted ランナーでのチェックアウト・Unity インストール検証・NuGet 復元。`unity-path` を output として提供 |
| [`unity-webgl-build`](unity-webgl-build/) | Unity を batchmode で起動して WebGL ビルドを実行（ロックファイル除去、ログ tail、終了コード判定を含む） |
| [`decrypt-secrets`](decrypt-secrets/) | `unity-coding-standards/secrets/ci.yaml` を sops で復号し、Cloudflare の認証情報を output として返す |
| [`notify-discord`](notify-discord/) | デプロイ完了を Discord Webhook に通知する。PR 番号指定時はプレビュー用フォーマットで送信 |

## 代表的な使い方

`setup-unity-project` → `unity-webgl-build` の流れが基本。`setup-unity-project` の output を後続ステップ/action で再利用することで、`UNITY_PATH` の文字列組み立てが 1 箇所に集約される。

```yaml
- name: Setup Unity project
  id: setup
  uses: void2610/unity-coding-standards/.github/actions/setup-unity-project@main
  with:
    unity-version: 6000.3.10f1

- name: Build WebGL
  uses: void2610/unity-coding-standards/.github/actions/unity-webgl-build@main
  with:
    unity-path: ${{ steps.setup.outputs.unity-path }}
    execute-method: CiBuild.BuildWebGL
    build-output-path: CIBuilds/WebGL/build

- name: Notify Discord
  uses: void2610/unity-coding-standards/.github/actions/notify-discord@main
  with:
    discord-webhook-url: ${{ secrets.DISCORD_WEBHOOK_URL }}
    deploy-url: https://example.com/
    commit-sha: ${{ github.sha }}
```

## 入出力

各 action の詳細な inputs/outputs は個別の `action.yml` を参照。`description` フィールドに用途を記載している。

- [`setup-unity-project/action.yml`](setup-unity-project/action.yml)
- [`unity-webgl-build/action.yml`](unity-webgl-build/action.yml)
- [`decrypt-secrets/action.yml`](decrypt-secrets/action.yml)
- [`notify-discord/action.yml`](notify-discord/action.yml)

## Steam の config.vdf (steamcmd-deploy)

steamcmd は保存済みのログイン (config.vdf) で 2FA を避ける。Mac で作った config.vdf は Windows の steamcmd では通らない (`ERROR (License expired)`) ため、`secrets/ci.yaml` に OS ごとに持ち、`steamcmd-deploy` がランナーの OS で選ぶ。Windows で `steam_config_vdf_windows` が空なら Mac 用へは戻さずに失敗する。

| キー | 使うランナー | 作る場所 |
|---|---|---|
| `steam_config_vdf` | macOS (m1 / m5) | Mac の steamcmd (`~/Library/Application Support/Steam/config/config.vdf`) |
| `steam_config_vdf_windows` | Windows (w1) | w1 の steamcmd (`C:\Users\<user>\.steamcmd\config\config.vdf`) |

保存したログインは半年ほどで切れ、`ERROR (License expired)` になる。`steam-deploy-self-hosted.yml` はビルドの前にログインだけを試すので、切れていれば数分で落ちる。

作り直し方 (Windows 用は w1、Mac 用は m1 などの Mac で、どちらもビルド用アカウントで行う):

1. steamcmd を対話で流し、パスワードと Steam Guard のコードを入れる
   - Windows: `C:\Users\<user>\.steamcmd\steamcmd.exe +login <ビルド用アカウント> +quit`
   - Mac: `~/.steamcmd/steamcmd.sh +login <ビルド用アカウント> +quit` (Steam のアプリと同じ `config.vdf` に書くので、アプリを使っている Mac では避ける)
2. できた config.vdf (場所は上の表) を base64 にして、age の秘密鍵を持つ環境で暗号化して入れる (このリポジトリの root で。キーは上の表):
   `sops set secrets/ci.yaml '["<キー>"]' "\"$(base64 < /path/to/config.vdf | tr -d '\n')\""`
3. `sops -d --extract '["<キー>"]' secrets/ci.yaml | base64 -d | cmp - /path/to/config.vdf` で戻せることを確かめてコミットする
4. ゲームは自分のサブモジュールの `secrets/ci.yaml` を読むので、各ゲームのサブモジュールの参照を上げる
