# 追加３球団のロゴ

既存の４球団の画像・切り出し範囲は維持し、仮の文字バッジだった３球団に透過PNGを追加しました。街角ポスター調の太い線と暖かいアイボリーの縁で統一しています。

- 砂時計高原時計職人ギアリワインダーズ: 歯車、時計、巻き戻し矢印、砂時計。GEAR REWINDERS。
- 翡翠水路潜水技師バルブスイマーズ: 潜水ヘルメット、バルブ、野球ボール、水の波。VALVE SWIMMERS。
- 雲梯台地気象観測員カイトライザーズ: 凧、風、野球ボール、観測所。KITE RISERS。

実行用画像は src/StrayStrayBaseball/Assets/Teams/clock-logo-v001.png、canal-logo-v001.png、kite-logo-v001.png。生成原本のコピーと全プロンプトは output/imagegen/teams/new-club-crests/ に保存しました。crest-v001-prompts.json に組み込み image_gen の使用とスタイル参照を記録しています。各画像は1254×1254で、透明な角を検証済み。PNGを加工せずコピーし、生成時のアルファを維持しています。元の生成ファイルも削除していません。

画像はGit LFSで追跡し、スコアボード・名簿・順位表の既存の共通ロゴ描画へ接続しています。
