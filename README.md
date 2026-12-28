# Stray! Stray! Baseball (SSB)

突然集まった八百屋、未来人、配膳ロボットたちが野球する、観戦と口出しのファンタジーパワードスーツ野球ゲーム。読み方は「ストレイ ストレイ ベースボール」。

C# / .NET 10 / MonoGame DesktopGL。野球の試合は3Dで描画し、タイトルと日本語UIは2Dで重ねます。現在の日本語描画実装はWindows向けです。

## 実行

```powershell
dotnet run --project src/StrayStrayBaseball
```

- Enter: 観戦開始／台詞や結果表示を早送り
- F8: 連続観戦のオン／オフ
- H: 3Dホームラン中継デモ（タイトル・試合画面から）
- A: 走者・打球処理を追うプレーカメラ
- D: ホーム／ビジターのダグアウトを順に見る
- C: 投球用センターカメラへ切り替え
- U: 選手と小型パワード装備を近くで見る
- V: 球場・車庫・バス停・テント・町を見回す
- Space: 一時停止
- Tabを押している間: 4倍速
- R: 若手起用の要望を切り替え
- Esc: タイトルに戻る／タイトルで終了

ムーンストレイズを主役に、3球団と3試合ずつ対戦します。シリーズごとにホーム／アウェーを交代し、開催球場と両球団のユニフォームを変更します。
画面には球団ロゴ・正式名称・開催地・3連戦の進行を表示します。[球団と日程の説明](docs/ClubsAndSeries.md)。

混成の3D選手はユニフォームの下にバランスドスーツを着込み、小型パワードアイテムも装着します。メーカーが大会規格対応品を開発する構想ですが、装備性能と規格判定は未実装です。
試合は簡易的な安打・アウトの抽選で9回まで自動進行します。通常試合もホームラン中継も開催地主の3D球場を使います。
安打後の走塁、盗塁成功／失敗、ゴロ・フライ・三振、捕球・送球、ベンチ出入りを簡易モデルと手続き型アニメーションで再生します。
四球、走者の細かな判断、併殺、タッチアップ、サヨナラ、延長、選手獲得、昇降格とハンデ計算は未実装です。
Rは試作の確率設定を変更します。実際の選手交代は今後実装します。

## ビルドとロジックの確認

```powershell
dotnet build src/StrayStrayBaseball -c Release
dotnet run --project src/StrayStrayBaseball -- --simulate
```

## 描画方針

- フルHD（1920×1080）と同じ16:9をゲーム領域にする。内部描画960×540、初期ウィンドウ1280×720。自由にリサイズでき、ゲーム画面は中央に収め、余白は夜空で埋める。
- 30fps、垂直同期、マルチサンプリングなし。低負荷を目標にしますが最低動作環境は未測定。
- 球場・ベース・選手・ボール・観客席は3D。透視投影と深度バッファで奥行きを表現します。
- 通常試合は球場全景とセンターカメラ、ホームランは打撃・追尾・着弾の中継カメラを使います。
- 基本美術は「未来につながる屋上」、UIの方向性は「街角ポスター」。
- 生成イメージボードは `output/imagegen`。タイトルの文字入り画像は仮素材です。
- 名前とロゴは仮決定。商標の使用可否は確定していません。

画像は内蔵画像生成ツールで制作したコンセプトです。実在人物・球団などをモデルにしない方針です。
ライセンスは未設定です。公開リポジトリーであること自体は、素材やコードの自由利用の許諾を意味しません。

## 日本語フォント

日本語のUI文言は `src/StrayStrayBaseball/Assets/ui.ja.json` にまとめます。新しい固定文言もこのファイルへ追加してください。得点・表裏・アウト・試合結果・操作説明を日本語で表示します。

WindowsのMeiryo（メイリオ）を使い、必要な文字列を実行時に透明画像へ変換して描きます。同じ文字列とサイズは最大128件のキャッシュを再利用します。選手名など、UIカタログに事前登録していない日本語も同じ描画経路を使えます。任意の言語・絵文字すべての表示を保証するものではありません。フォントファイルは同梱していません。

通常のビルド前に `CheckJapaneseFont` を実行します。動的描画と共有するラスタライザーをコンパイルし、固定UI文言の文字収録、PNG生成と可視ピクセルを検査します。メイリオがない、文字が不足する、描画画像を生成できない場合は `SSBFONT001` でビルドを止めます。GPU表示は別の起動試験で確認します。

メイリオがないWindowsでは「日本語補助フォント」を追加してください。[Microsoftの言語・フォント機能の説明](https://learn.microsoft.com/ja-jp/windows-hardware/manufacture/desktop/features-on-demand-language-fod)

```powershell
# 動的日本語名の描画と不足文字検出の検査
dotnet run --project tools/FontCheck -c Release -- --self-test

# 実際の日本語画面・GPU描画・キャッシュを確認して終了
# 画面画像はGit管理外のartifacts/screenshotsへ保存
dotnet run --project src/StrayStrayBaseball -c Release -- --smoke-test --capture artifacts/screenshots
```

## 3Dホームラン中継の試作

タイトル画面でHを押すと、投球・打撃から打球の追尾、右中間の観客席に落ちるところまで約11秒の中継を観られます。試合中のホームランでも同じ映像へ切り替わり、終了後に試合へ戻ります。中継中はSpaceで一時停止、Enterで最初から再生、Escで元の画面へ戻ります。

MonoGameのBasicEffectと静的な頂点バッファで球場・ベース・フェンス・観客席を3D描画します。人物は仮の立体、球場と周辺は球団により異なる静的メッシュ（各9万三角形未満）、空は約0.4万三角形、内部解像度と30fps設定は従来どおりです。実機の最低動作環境や長時間の性能は未測定です。

これは見え方を確認するための台本付きデモです。打球は毎回同じ軌道・同じ座席へ飛び、画面上で見失いにくいよう球を大きめにしています。物理シミュレーションや実在球場の再現ではありません。通常試合も3D観戦です。

```powershell
# 軌道・カメラ画角・フェンス越え・座席への着弾を検証
dotnet run --project src/StrayStrayBaseball -c Release -- --trajectory-test

# 3D描画の5段階を確認し、画像をGit管理外へ保存
dotnet run --project src/StrayStrayBaseball -c Release -- --home-run-test --capture artifacts/home-run
```

3D採用の方針と素材の扱いは[描画方針](docs/Rendering.md)を参照してください。

## 試合前のストーリー画面

ゲーム画面は上下1:1。上半分50%に3D球場を置き、下半分をさらに縦1:4に分けます。全体の10%にスコアボード、残り40%に屋上の背景・立ち絵・台詞の吹き出しを表示します。導入・通常試合・ホームラン中継で同じ構成を使います。

1. A案のリリーファが「みなさん、がんばってくださーい！」（4.5秒）。
2. アンパイアが「プレイボール！」（2.5秒）。
3. 3段レイアウトを保ったまま通常の3D試合を開始。スコアボードとリリーファの会話領域は残ります。

自動進行のほか、Enterまたはゲーム領域内のクリックで次へ進めます。夜空の余白はクリック対象外です。Escでタイトルへ戻れます。導入中は試合のイニング・アウト・得点を進めません。途中の試合をタイトルから再開するときは導入を繰り返しません。

```powershell
dotnet run --project src/StrayStrayBaseball -c Release -- --layout-test
dotnet run --project src/StrayStrayBaseball -c Release -- --intro-test --capture artifacts/opening
dotnet run --project src/StrayStrayBaseball -c Release -- --resize-test --capture artifacts/window-layout
```

立ち絵と会話背景は `Assets/Story`、制作原画と生成プロンプトは `output/imagegen/story/opening`。PNGはGit LFS管理です。

## スコアボードと試合中の会話

スコアボードには1～9回の得点・合計・表裏・アウト数・直前の結果を表示します。まだ攻撃していない回は「－」、進行中と終了済みの回は得点を表示します。各回の得点は試合の実データを使用します。

リリーファはヒット・二塁打・ホームラン・アウト・一時停止・試合終了に合わせて反応します。ホームラン中継も上半分で流し、スコアと会話領域を残します。スコアボードの整合性は次のコマンドで確認できます。

```powershell
dotnet run --project src/StrayStrayBaseball -c Release -- --scoreboard-test
```

## 夕暮れの会場

丘の町のはずれにある旧配送ヤードを、林・バス停・ガレージ・配送ロボ・マジシャンのテント・屋上テラス・未来都市へつながる球場として描きます。会話背景に合わせた紫色の夕空、橙の窓明かり、ミント色の未来の灯りを使います。Vキーで5方向を見回せます。

会場の考え方、配置、現在の仮モデルの範囲は[レベルデザイン](docs/LevelDesign.md)を参照してください。

## ダグアウトと選手の動き

一・三塁側に、実際に地面を切り抜いたダグアウトを追加。ベンチは地表より低く、選手は階段を通って出入りします。
投球、スイング、走塁、盗塁、打球追走、捕球と送球、3アウト後の攻守交代、試合後の帰還を再生します。
Aで走者／守備を追うカメラ、Dで両側のベンチ、Uで打席付近を見られます。
通常の一時停止とTab早送りは選手の動きにも適用。プレー結果の得点表示は主な動作が終わるまで保留します。

[動きの仕様と検証](docs/PlayerMotion.md)

    dotnet run --project src/StrayStrayBaseball -c Release -- --motion-test
    dotnet run --project src/StrayStrayBaseball -c Release -- --motion-tour-test --capture artifacts/motion
    dotnet run --project src/StrayStrayBaseball -c Release -- --dugout-test

## ずっと観戦する・続きから再開する

タイトル、台詞、試合、結果表示から次の試合へ自動で進みます。タイマーバーで今の段階の進み具合を表示します。
自動保存から試合とアニメーションの続きへ復帰します。[保存とチャンネル](docs/SaveAndChannel.md)を参照してください。

チャンネルは[配布ページ](https://github.com/muzudho/StrayStrayBaseball/releases)のStrayStrayBaseball.Channel ZIPを展開し、Setup.cmdから導入できます。公開済みの検査済みゲームを取得し、保存後に更新・再開します。
