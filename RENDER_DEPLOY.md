# Renderテスト公開

このブランチは、検証済みのUnity WebGLビルドをRender Static Siteで配信するためのものです。

## Blueprintから作成

1. `render-test`ブランチをGitHubへpushする。
2. Render Dashboardで **New > Blueprint** を選ぶ。
3. `takuwan149822403/TohoFoo_STG`を接続する。
4. リポジトリ直下の`render.yaml`を使用してサービスを作成する。

Blueprintには以下を設定済みです。

- Branch: `render-test`
- Runtime: Static
- Build Command: `test -f RenderWebGL/index.html`
- Publish Directory: `RenderWebGL`
- Auto Deploy: branchへのcommit時

## WebGLを更新するとき

UnityでiPhoneテスト用WebGLを作成後、公開ディレクトリを更新します。

```bash
rsync -a --delete Builds/WebGL-iPhone-v5/ RenderWebGL/
```

出力フォルダ名を変更した場合は、コマンドのコピー元も合わせて変更してください。
