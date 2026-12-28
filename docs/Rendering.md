# SSBの描画方針

2026-12-28：利用者がホームランの3D中継試作を確認し、野球の3D化を採用。

## 採用する構成

- C#／MonoGame DesktopGLを継続する。
- 野球の試合世界は3D。グラウンド、ベース、選手、ボール、フェンス、観客席を同じ座標系に置く。
- タイトルと日本語の操作パネルは2Dで重ねる。
- 見た目は写実性より、既存の「未来につながる屋上」の世界観と「街角ポスター」の色・形を軸にする。
- 2Dのピッチャー素体やダイヤモンドの原画は保持し、今後のモデル・テクスチャ・UI・コンセプトの参考にする。3D化を理由に削除しない。

## 現在の実装

`BaseballScene`が通常試合とホームラン中継で球場の描画資源を共有する。通常のEnter開始も3Dで、Cで全景／センターカメラを切り替える。塁上の走者は簡易3Dモデルで表示する。試合のホームラン時は中継へ移り、終了後に通常の観戦へ戻る。Hから中継単体も確認できる。

選手・観客は仮の立体。通常投球は簡単な演出であり、守備・走塁のアニメーションや打球の実物理は未実装。得点・安打・アウトは従来の簡易シミュレーションで決める。ホームラン演出は固定軌道で、実在球場の再現ではない。

## 負荷の方針

内部解像度960×540、30fps設定、マルチサンプリングなし。球場は約2.3万三角形の静的メッシュを使い、通常試合と中継で重複して作らない。重い影・反射・ポストエフェクトを追加する前に、利用者のPCで動作を確認する。最低動作環境や長時間の性能測定は未実施。

## 確認方法

```powershell
dotnet build src/StrayStrayBaseball -c Release
dotnet run --project src/StrayStrayBaseball -c Release --no-build -- --simulate
dotnet run --project src/StrayStrayBaseball -c Release --no-build -- --trajectory-test
dotnet run --project src/StrayStrayBaseball -c Release --no-build -- --smoke-test --capture artifacts/match-3d
dotnet run --project src/StrayStrayBaseball -c Release --no-build -- --home-run-test --capture artifacts/home-run
```

smoke-testはタイトル、3Dの2視点、満塁の走者表示、試合終了時の全回スコア、日本語フォントと会話を描画して終了する。home-run-testは中継の5段階を描画して終了する。確認画像はGit管理外のartifactsに置く。

## ウィンドウと縦1:1レイアウト

FolderVerseのGame1.CanvasBounds（16:9の中央配置）、Game1.WindowMargins（ゲーム外の余白を別描画）、Game1.SpaceBackdrop（世界生成用乱数から独立した背景）を参照した。

SSBはGameLayoutでフルHDと同じ16:9を保持する。ウィンドウは自由にリサイズでき、クライアント領域の変更にバックバッファを追従させる。ゲームを中央に最大配置し、余白をキャッシュした夜空と独立した乱数の星で埋める。内部描画960×540を維持してGPU負荷を抑える。0サイズは描画しない。

960×540のゲーム領域を上960×270／下960×270の等分にし、下を縦1:4に分ける。上960×270（50%）は3D専用ビューポート、次の960×54（10%）はスコアボード、最後の960×216（40%）はストーリー領域とする。導入・通常試合・ホームラン中継で共通の配置を使い、タイトルのみ全域表示する。横長パネル用に全景カメラを寄せる。ストーリー領域は2D背景・透過立ち絵・コードで描く吹き出し・日本語文字を重ね、台詞を画像に焼き込まない。

`--layout-test`で縦横比・中央配置・等分・導入の自動／手動順序を検査する。`--resize-test`は実際のウィンドウを5回リサイズし、タイトル、会話2段階、通常試合、中継を表示する。夜空込みの画面画像はartifacts/window-layoutへ出力できる。

## スコアと会話の分離

MatchがAwayInnings／HomeInningsに各回の得点を保持し、ScoreboardPanelが進行状況に応じて未開始の回を「－」で表示する。合計点と各回の和はScoreboardChecksで128試合を通して照合する。球場・スコア・ストーリーの矩形はGameLayoutを正本とし、50/10/40の面積、連続した境界、全領域の被覆をLayoutChecksで確認する。

StoryPanelは導入のリリーファ／アンパイアの切り替えに加え、通常試合の結果に反応するリリーファを表示する。導入完了後も会話領域を消さない。既存の立ち絵・背景を使い、今回は画像を作り直さない。
