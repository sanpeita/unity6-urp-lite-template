# Unity 6.3 / URP Lite Template

Unity **6000.3.29f1（Unity 6.3）** の URP プロジェクトを、教材・小規模プロトタイプ向けに軽量化した土台です。
「まず動く」「ビルドが速い」「余計なポストエフェクトで重くならない」を優先しています。

## 動作確認（実測）

| 項目 | 値 |
|---|---|
| Unity | 6000.3.29f1 |
| URP | 17.3.0 |
| Input System | 1.20.1（**Both**：旧 Input Manager も併用可） |
| Color Space | Linear |
| 既定パイプライン | URP（`Assets/Settings/PC_RPAsset.asset`） |
| シーン | `Assets/Scenes/SampleScene.unity` |
| Windows ビルド | 成功（プレイヤー約98MB） |

## 何を軽くしているか

### PC（`PC_RPAsset`）

| 設定 | 値 | 理由 |
|---|---|---|
| HDR | OFF | バッファ帯域とメモリ削減 |
| MSAA | 2x | 4x から落とす（0=Disabled にしない） |
| Depth / Opaque Texture | OFF | SSAO・屈折を使わない前提 |
| 追加ライトの影 | OFF | コスト削減が最も大きい |
| 影距離 / カスケード | 40 / 2 | 既定の 50 / 4 から削減 |
| ソフトシャドウ | OFF | PCF をやめる |
| Dynamic Batching | ON | 小物が多い教材シーンで効く |
| Renderer Features | なし | SSAO を外済み |

### Mobile（`Mobile_RPAsset`）

HDR OFF / MSAA 2x / RenderScale 0.8 / 影距離 30 / カスケード 1 / 追加ライト影 OFF。
**追加ライトは PerVertex（有効）**。`Disabled` にするとポイントライトやスポットライトが一切描画されないため、意図的に有効のままにしています。

### Quality 段

- `Mobile`（インデックス 0）… Android / iOS など
- `PC`（インデックス 1）… **Standalone の既定**

### ポストプロセス

`DefaultVolumeProfile` / `SampleSceneProfile` ともに **Tonemapping のみ有効**。
Bloom・Vignette・MotionBlur・FilmGrain・LensFlare は `active: 0` でオフにしてあります（必要になったら Volume で ON）。

## 使い方

1. このリポジトリを clone するか、GitHub の「Use this template」で複製
2. Unity Hub から **6000.3.29f1** で開く（初回インポートで `Library/` を生成、数分かかります）
3. `Assets/Scenes/SampleScene.unity` を開いて再生

```bash
git clone git@github.com:sanpeita/unity6-urp-lite-template.git my-project
```

> `Library/` `Temp/` は `.gitignore` 済みです。コミットしないでください（実測 1.8GB になります）。

### ZIPダウンロードでも同じように使えます（実測）

GitHub の「Code → Download ZIP」で落として展開するだけでも動きます。
実測: 展開したフォルダをそのまま Unity で開き、Validator **22項目 ALL PASS**、Windows ビルドも成功。

- `.gitignore` / `.gitattributes` / `.editorconfig` は ZIP にも含まれます
- 展開後のフォルダ名は `unity6-urp-lite-template-main`。Unity Hub ではこのフォルダを指定
- ZIP には `.git` が入らないので、履歴管理するなら展開後に `git init` してから使う
- ブラウザ経由だと Windows が Mark-of-the-Web を付けます。本リポジトリは DLL やネイティブプラグインを含まないため通常は影響しませんが、警告が出たらファイルのプロパティから「ブロックの解除」を

## 自己検証

テンプレートの設定が壊れていないかは、同梱の Validator で機械的に確認できます。

```bat
"C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" ^
  -batchmode -nographics -quit ^
  -projectPath "C:\path\to\unity6-urp-lite-template" ^
  -executeMethod Sanpeita.Tools.TemplateValidator.RunBatch ^
  -logFile "C:\path\to\validate.log"
```

ログに `[TemplateValidator] PASS ...` が並び、最後が `RESULT ALL PASS` なら OK。失敗時は終了コード 1。
チェック項目は 入力 Both / Linear / 既定URP / PCの軽量値 / Mobileの追加ライト / RendererFeature 0 / Quality段 / Bloomオフ / .cs の BOM / アセットパスの非ASCII 0 です。

## 元に戻す（重くてもいいとき）

`PC_RPAsset` で以下を戻すと、ほぼ素の URP に近づきます。

- HDR ON、ソフトシャドウ ON、追加ライトの影 ON、Depth/Opaque Texture ON
- MSAA 4x、影距離 50〜80、カスケード 4
- SSAO が必要なら `PC_Renderer` に Renderer Feature を追加

## 文字コード規約

- `Assets/` 配下のファイル名は **ASCII のみ**（macOS の NFD 正規化による差分事故を避ける）
- `.cs` は **UTF-8 BOM 付き**、改行は LF（`.editorconfig` / `.gitattributes` で強制）
- Unity の YAML は `.gitattributes` の `unityyamlmerge` で解決

## ライセンス

MIT（`LICENSE`）。Unity 本体および各パッケージは Unity のライセンスに従います。
