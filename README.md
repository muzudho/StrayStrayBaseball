# Stray Stray Baseball (SSB)

突然集まった八百屋、未来人、配膳ロボットたちが野球する、観戦と口出しの趣味ゲーム。

C# / .NET 10 / MonoGame DesktopGL。2Dスプライトで奥行きを表現します。現在の日本語描画実装はWindows向けです。

## 実行

```powershell
dotnet run --project src/StrayStrayBaseball
```

- Enter: 試合観戦へ／試合終了後は新しい試合
- Space: 一時停止
- Tabを押している間: 4倍速
- R: 若手起用の要望を切り替え
- Esc: タイトルに戻る／タイトルで終了

初期試作では図形の選手と簡易的な安打・アウトの抽選で9回まで自動進行します。
四球、盗塁、走者の細かな判断、サヨナラ、延長、選手獲得、リーグとハンデは未実装です。
Rは試作の確率設定を変更します。実際の選手交代は今後実装します。

## ビルドとロジックの確認

```powershell
dotnet build src/StrayStrayBaseball -c Release
dotnet run --project src/StrayStrayBaseball -- --simulate
```

## 描画方針

- 960×540の内部解像度、初期ウィンドウ1280×720、縦横比を保って拡大。
- 30fps、垂直同期、マルチサンプリングなし。低負荷を目標にしますが最低動作環境は未測定。
- 地面の座標を斜めに投影し、足元のY座標順にスプライトを描きます。
- ボールの地面位置と高さを分離し、影で高さを見せます。
- 基本美術は「未来につながる屋上」、UIの方向性は「街角ポスター」。
- 生成イメージボードは `output/imagegen`。タイトルの文字入り画像は仮素材です。
- 名前とロゴは仮決定。商標の使用可否は確定していません。

画像は内蔵画像生成ツールで制作したコンセプトです。実在人物・球団などをモデルにしない方針です。
ライセンスは未設定です。公開リポジトリーであること自体は、素材やコードの自由利用の許諾を意味しません。

## 日本語フォント

日本語のUI文言は `src/StrayStrayBaseball/Assets/ui.ja.json` にまとめます。新しい固定文言もこのファイルへ追加してください。得点・表裏・アウト・試合結果・操作説明を日本語で表示します。

WindowsのMeiryo（メイリオ）を使い、必要な文字列を実行時に透明画像へ変換して描きます。同じ文字列とサイズは最大128件のキャッシュを再利用します。選手名など、UIカタログに事前登録していない日本語も同じ描画経路を使えます。任意の言語・絵文字すべての表示を保証するものではありません。フォントファイルは同梱していません。

通常のビルド前に `CheckJapaneseFont` を実行します。動的描画と共有するラスタライザーをコンパイルし、固定文言16件の文字収録、PNG生成と可視ピクセルを検査します。メイリオがない、文字が不足する、描画画像を生成できない場合は `SSBFONT001` でビルドを止めます。GPU表示は別の起動試験で確認します。

メイリオがないWindowsでは「日本語補助フォント」を追加してください。[Microsoftの言語・フォント機能の説明](https://learn.microsoft.com/ja-jp/windows-hardware/manufacture/desktop/features-on-demand-language-fod)

```powershell
# 動的日本語名の描画と不足文字検出の検査
dotnet run --project tools/FontCheck -c Release -- --self-test

# 実際の日本語画面・GPU描画・キャッシュを確認して終了
# 画面画像はGit管理外のartifacts/screenshotsへ保存
dotnet run --project src/StrayStrayBaseball -c Release -- --smoke-test --capture artifacts/screenshots
```
