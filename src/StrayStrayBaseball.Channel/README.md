# ストレイストレイベースボール・チャンネル

Windows通知領域に常駐し、SSBの対応GitHub Releaseを取得して観戦を続ける別アプリ。
実装は同じ所有者のFolderVerse.Channelを参照・移植。SSBの保存形式と製品マーカーに分離した。

## 開始

[チャンネル v0.1.1](https://github.com/muzudho/StrayStrayBaseball/releases/tag/channel-v0.1.1) の配布ZIPを展開しSetup.cmdを実行。ユーザー用フォルダーへ導入し、デスクトップにショートカットを作る。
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

## 失敗した版を再試行

更新が一度失敗すると、その版は自動更新から除外されます。失敗記録があるときは［失敗した版を再試行］ボタンで、最新の対応版に限って１回だけ再試行できます。［更新を確認］だけでは失敗扱いは解除しません。

ダウンロードと検証が成功した版だけ失敗扱いを解除します。通信失敗・検証失敗では記録を残し、再度の起動失敗では従来どおり保存を復旧して旧版へ戻します。古い版の失敗記録は残します。観戦停止・自動更新オフはそのままで、操作中・一時停止中のゲームは安全に更新できるまで待ちます。更新・復旧の処理中は再試行ボタンを無効にします。

この機能はチャンネル本体の更新が必要です。ゲームだけの自動更新では、すでに起動している旧チャンネルにボタンは追加されません。新しいチャンネルをセットアップしてから、通知領域で旧チャンネルだけ終了し、新チャンネルを起動します。ゲームは動いたまま所有プロセスへ再接続します。

配布EXEの `--install-only` は、新しい本体とデスクトップショートカットの配置だけを行い、起動中のチャンネル・ゲームを終了せず、新チャンネルも起動しません。差し替えの準備に使えます。
