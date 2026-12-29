# Reusable Workflows

void2610 の Unity プロジェクトから `uses:` で呼び出すことを想定した reusable workflow を収録する。呼び出し側は薄いラッパー (`jobs.<name>.uses: void2610/unity-coding-standards/.github/workflows/<file>@main`) を書くだけで済むよう設計している。

| Workflow | 用途 | 実行環境 |
|---|---|---|
| [`testflight.yml`](testflight.yml) | [iOS の署名なし検証・内部テスト配信](#testflight) | macos-26 / self-hosted |
| [`ci.yml`](ci.yml) | このリポジトリ自身の Analyzer ビルド・テスト | GitHub-hosted (`ubuntu-latest`) |
| [`format-check.yml`](format-check.yml) | `dotnet format` の verify 実行 | GitHub-hosted (既定: `ubuntu-latest`)。`runner-labels` で変更可 |
| [`unity-test.yml`](unity-test.yml) / [`unity-test-self-hosted.yml`](unity-test-self-hosted.yml) | Unity Test Runner の実行 | GitHub-hosted / self-hosted |
| [`steam-deploy.yml`](steam-deploy.yml) / [`steam-deploy-self-hosted.yml`](steam-deploy-self-hosted.yml) | Mac/Win ビルド + Steam アップロード。self-hosted は `mac-execute-method` を渡さなければ Windows だけを作って上げる | GitHub-hosted / self-hosted |
| [`webgl-build-self-hosted.yml`](webgl-build-self-hosted.yml) | WebGL ビルド → **Cloudflare Pages** デプロイ | self-hosted |
| [`webgl-build-github-pages-self-hosted.yml`](webgl-build-github-pages-self-hosted.yml) | WebGL ビルド → **GitHub Pages** デプロイ（`deploy-method`: `branch` = gh-pages ブランチ push / `actions` = Pages へ直接デプロイ） | self-hosted |
| [`webgl-build-netlify-self-hosted.yml`](webgl-build-netlify-self-hosted.yml) | WebGL ビルド → **Netlify** デプロイ（単一ファイル25MB制限がないためアセットが重いプロジェクト向け） | self-hosted |

## 共通の呼び出し規約

### 想定する self-hosted ランナーラベル

`runner-labels` を受け取るものは JSON 配列の文字列で渡す。

| 動かすもの | 値 |
|---|---|
| Unity のテスト（macOS と Windows のどちらでも動く） | `'["self-hosted","unity"]'` |
| WebGL ビルドなど、macOS のランナーが要るもの | `'["self-hosted","macos","apple-silicon"]'` |

### 共通 secrets

- `DISCORD_WEBHOOK_URL`（optional）: 指定時は Deploy 完了を通知する。[`../actions/notify-discord`](../actions/notify-discord) 参照
- `SOPS_AGE_KEY`（Cloudflare / Netlify 版で required）: `secrets/ci.yaml` の sops 復号用。Cloudflare Account ID/API Token と Netlify Personal Access Token をここから取り出す。[`../actions/decrypt-secrets`](../actions/decrypt-secrets) 参照
- `NETLIFY_SITE_ID`（Netlify 版のみ required）: リポジトリ固有のため呼び出し側 secret に登録する

### 共通 inputs

| input | 用途 |
|---|---|
| `unity-version` | Unity Editor バージョン（self-hosted ランナー上にインストール済みのものと一致させる）|
| `execute-method` | `-executeMethod` に渡すビルドメソッド（例: `CiBuild.BuildWebGL`）|
| `build-output-path` | ビルド成果物出力先。デフォルト `CIBuilds/WebGL/build` |
| `nuget-restore-method` | NuGetForUnity などで復元が必要なら指定。空文字列で skip |
| `pr-number` / `pr-title` / `pr-url` / `pr-head-sha` | PR 通知用のメタ情報 |

## WebGL 版の使い分け

| 配信先 | 単一ファイル制限 | 月帯域 (無料枠) | 向いているケース |
|---|---|---|---|
| GitHub Pages (`webgl-build-github-pages-self-hosted`, `deploy-method: branch`) | 100 MB (推奨 50 MB) | 100 GB soft | アセットが軽い小規模プロジェクト |
| GitHub Pages (`webgl-build-github-pages-self-hosted`, `deploy-method: actions`) | サイト全体で 1 GB 推奨 | 100 GB soft | `build.data` が 100 MB を超えるプロジェクト。呼び出し側に `pages: write` / `id-token: write` を付け、Pages の公開元を GitHub Actions にする |
| Cloudflare Pages (`webgl-build-self-hosted`) | 25 MiB | 無制限 (Free) | 細かくチャンク化できるサイト |
| Netlify (`webgl-build-netlify-self-hosted`) | 実質なし | 100 GB | WebGLの `build.data` が数十〜数百 MB になる Unity プロジェクト |

WebGL はビルド自体が大きくなりがちなため、迷ったら **Netlify 版** が安全。

## 呼び出しサンプル

### Netlify 版

```yaml
# .github/workflows/build.yml
jobs:
  webgl-build:
    uses: void2610/unity-coding-standards/.github/workflows/webgl-build-netlify-self-hosted.yml@main
    with:
      unity-version: 6000.3.10f1
      execute-method: CiBuild.BuildWebGL
      runner-labels: '["self-hosted","macOS"]'
      deploy-alias: ${{ github.event_name == 'pull_request' && format('pr-{0}', github.event.pull_request.number) || '' }}
      pr-number: ${{ github.event.pull_request.number }}
      pr-title: ${{ github.event.pull_request.title }}
      pr-url: ${{ github.event.pull_request.html_url }}
      pr-head-sha: ${{ github.event.pull_request.head.sha || github.sha }}
    secrets:
      SOPS_AGE_KEY: ${{ secrets.SOPS_AGE_KEY }}
      NETLIFY_SITE_ID: ${{ secrets.NETLIFY_SITE_ID }}
      DISCORD_WEBHOOK_URL: ${{ secrets.DISCORD_WEBHOOK_URL }}
```

呼び出し側リポには `CiBuild.BuildWebGL` のような `-executeMethod` 対象が `Assets/Scripts/Editor/` 以下に必要。

デプロイは GitHub の environment (名前は `deploy-alias`、未指定なら `production`) に記録され、PR ページと Deployments に URL が出る。

### Cloudflare Pages 版

```yaml
jobs:
  webgl-build:
    uses: void2610/unity-coding-standards/.github/workflows/webgl-build-self-hosted.yml@main
    with:
      unity-version: 6000.3.10f1
      execute-method: CiBuild.BuildWebGL
      runner-labels: '["self-hosted","macOS"]'
      cloudflare-project-name: my-project
      deploy-branch: ${{ github.event_name == 'pull_request' && github.head_ref || 'main' }}
    secrets:
      SOPS_AGE_KEY: ${{ secrets.SOPS_AGE_KEY }}
      DISCORD_WEBHOOK_URL: ${{ secrets.DISCORD_WEBHOOK_URL }}
```

## TestFlight

iOS のアーカイブを作り、アプリ本体と任意のウィジェットの ID・ビルド番号を照合する。検証が既定であり、配信用の環境と署名情報にはアクセスしない。アップロードは呼び出し側の main から手動で `upload: true` を選んだ場合に限る。App Store 公開と外部テスト配信は行わない。

```yaml
jobs:
  ios:
    uses: void2610/unity-coding-standards/.github/workflows/testflight.yml@<確認済みのコミットSHA>
    with:
      project: Example.xcodeproj
      scheme: Example
      bundle-id: com.example.app
      signing: manual
      concurrency-group: example-testflight
      build-number: ${{ inputs.build-number }}
      upload: ${{ github.event_name == 'workflow_dispatch' && inputs.upload }}
```

- 呼び出し側の `testflight` 環境で main だけを配信可能にする。共有先に鍵を置かず、`secrets: inherit` も指定しない。配信用ジョブは同一グループ内で同時実行しない。アップロードに成功したら Apple 側での処理とテストグループへの配布を別に確認する。
- `manual` は GitHub ホストの Mac で一時キーチェーンを使う。環境 secrets に `APPLE_TEAM_ID`、`IOS_DISTRIBUTION_P12_BASE64`、`IOS_DISTRIBUTION_P12_PASSWORD`、`IOS_APP_PROFILE_BASE64` と、送信専用の `ASC_KEY_ID`、`ASC_ISSUER_ID`、`ASC_KEY_P8_BASE64` を設定する。スキームと IPA の名前を揃える。ウィジェットがある場合は `IOS_WIDGET_PROFILE_BASE64` を別に用意し、`widget-bundle-id`、`widget-path`、アプリと拡張の UUID を渡す別々の `app-profile-setting`、`widget-profile-setting` を指定する。
- `automatic` は Xcode にサインイン済みの専用 Mac と `team-id` を使用する。ランナーを `runner-labels` で指定し、呼び出し元でも手動実行かつ main に限定する。未信頼の PR を専用 Mac で実行しない。Unity では `unity-version` と任意の `nuget-restore-method` を指定すると既存のセットアップが LFS とサブモジュールを含めて準備する。
- `prepare` と `verify` は呼び出し元にある bash スクリプトの相対パス。`prepare` は `BUILD_NUMBER`、`UPLOAD`、`TESTFLIGHT_TEMP`、Unity の場合は `UNITY_PATH` を受け取る。独自の採番では `$TESTFLIGHT_TEMP/build-number` に番号を書き、追加設定は `$TESTFLIGHT_TEMP/arguments` に 1 行 1 件の `KEY=value` 形式で書く。`verify` は書庫のパスを第 1 引数に受け取る。どちらも失敗時は 0 以外で終了する。
- 共有処理の検証は `python3 -B -m unittest discover -s .github/actions/testflight`。変更時はアクションを先にコミットし、ワークフロー内の 2 箇所の SHA を更新する。続いて呼び出し側でワークフローの SHA を更新し、送信を無効にして検証する。呼び出し元を checkout した後も、共有スクリプトは固定したアクションの `GITHUB_ACTION_PATH` から実行する。
