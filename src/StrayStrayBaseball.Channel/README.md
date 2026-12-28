# ストレイストレイベースボール・チャンネル

Windows通知領域に常駐し、SSBの対応GitHub Releaseを取得して観戦を続ける別アプリ。
実装は同じ所有者のFolderVerse.Channelを参照・移植。SSBの保存形式と製品マーカーに分離した。

## 開始

配布ZIPを展開しSetup.cmdを実行。ユーザー用フォルダーへ導入し、デスクトップにショートカットを作る。
管理者権限や.NETの別途インストールは不要な自己完結版を配布する。
「観戦を開始」で対応ゲームをダウンロードし、続きから起動する。
ローカルの発行フォルダーは「手元の対応版を登録」で試用できる。

通常ゲームの保存は %LOCALAPPDATA%/StrayStrayBaseball/autosave.json。
チャンネルの保存は %LOCALAPPDATA%/StrayStrayBaseball.Channel/profile/autosave.json。
元の保存を使いたい場合はゲームを閉じて「セーブをコピーして取り込む」。元ファイルは変更しない。

## 観戦と更新

ゲームは台詞と試合を自動で進め、次の３連戦へ進む。Spaceで一時停止、F8で連続観戦を切り替える。
チャンネルは5分ごとに公開リリースを確認。初期値ではPre-releaseを含める。
GitHubが返すサイズとSHA-256を照合し、ZIP内のパス逸脱・リンクを拒否して別版フォルダーへ展開。
通信・検証失敗では起動中のゲームを終了しない。

更新要求は所有ゲームのセッションへ送る。ゲームは自動観戦・停止していないプレー間で保存し、成功時だけ終了コード20で終了。
終了を待ってセーブをバックアップし、新版を起動。復元成功通知と5秒の継続を待って切替確定。
失敗時は失敗したセーブを残して、旧版と更新前のセーブへ一度戻る。
新版の準備完了が3分以上確認できない場合も強制終了せず待機する。

×は通知領域へ隠れる。メニューからチャンネルだけ終了してもゲームは続く。
再起動時にはPID・起動時刻・実行パスを照合して所有ゲームへ再接続する。
Windowsログオン時の自動起動登録や、チャンネル自身の自動更新は行わない。
保存・バックアップ・旧版の自動削除はしない。展開版の整理は実行中・前版・利用者指定の安定版を保護して行う。

## 対応配布物

GitHub Releaseに次を添付する。

- StrayStrayBaseball-vX.Y.Z-win-x64.zip
- StrayStrayBaseball-channel-protocol-v1.json
- StrayStrayBaseball.Channel-vX.Y.Z-win-x64.zip（ランチャー配布用）

ゲームZIP直下にはStrayStrayBaseball.exe、channel-protocol.json、Assetsと依存DLLを置く。
マーカーのproductはStrayStrayBaseball、protocolとsaveSchemaは1。
scripts/publish-release.ps1で新規出力先に生成する。リポジトリのソースZIPをゲーム配布物として起動しない。

元実装：[FolderVerse.Channel](https://github.com/muzudho/FolderVerse/tree/master/FolderVerse.Channel)
API参照：[Releases](https://docs.github.com/en/rest/releases/releases)、[Assets](https://docs.github.com/en/rest/releases/assets)。

mainへのpush後、検査に成功した版をGitHub Actionsが開発版Releaseとして配布する。チャンネルが更新するのはこの配布物で、単なるコミットの途中成果ではない。
