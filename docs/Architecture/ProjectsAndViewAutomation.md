# プロジェクトの境界とViewの定期改善

- StrayStrayBaseball.Shared: 球団・人物・対戦・保存用の共通データとプレー時間の契約。
- StrayStrayBaseball.Engine: 試合の結果、走者、継投、個人成績と乱数状態。ViewやGameFlowを参照しない。
- StrayStrayBaseball.GameFlow: 日程、季節大会、順位、次戦の先発設定、保存と旧セーブ移行。
- StrayStrayBaseball.View: 3D球場・人物・カメラ、2Dの名簿・順位・台詞、日本語文字描画。
- StrayStrayBaseball.Core: 入力・画面・時計・保存・チャンネルと各層の接続。

既存の StrayStrayBaseball は起動用の薄いホストとして残し、Program.csと配布アセットを持つ。実行ファイル名、チャンネル起動パス、ゲームの保存先を維持する。公開するAPIの名前空間は互換性のため維持する。

依存は Shared ← Engine ← GameFlow ← View ← Core ← 起動ホスト。必要な下位層の直接参照もあるが循環参照はない。Viewは試合を読み取って描画し、通常の描画処理から試合や日程を進めない。描画の検証用に限り、Engineの内部の固定結果ヘルパーへアクセスできる。

## Viewの定期改善

利用者の依頼は30分間隔での映像改善。ローカルPCで動くタスクとして設定する。スケジューラへの登録成功と有効状態を確認してから登録済みと報告する。主な対象はカメラの構図・切替、人物の形状・動き、照明に相当する頂点色、球場周辺、見やすさと軽量化。一度に小さな検証可能な改善を行い、変更前後を画像で確認する。

実行手順と範囲は src/StrayStrayBaseball.View/AGENTS.md に記載。定期タスクでCore・GameFlow・Engine・Sharedの契約やセーブ・大会ルールを独断で変更しない。独立した作業ブランチ／worktreeで実行し、他の作業やオーナーの記録を混ぜず、検証済みの変更だけを通常のGit pushで反映する。既定ブランチへのforce pushは禁止。必要な改善が見つからなければ変更を作らず報告する。
