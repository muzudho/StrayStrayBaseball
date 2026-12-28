# 画像素材の保存とGit LFS

現在NASは未接続のため、制作原画はこのリポジトリーの `output/imagegen` にDドライブ上で仮置きします。NASへ移す作業は未実施です。

- `output/imagegen/characters`：ピッチャーのユニフォーム白地素体と生成プロンプト。
- `output/imagegen/fields`：街角ポスター調のダイヤモンドと生成プロンプト。
- `src/StrayStrayBaseball/Assets/Characters`、`Assets/Fields`：ゲーム用の画像。今回は原画と同じPNGを置いています。描画への組み込みは今後の作業です。

PNG/JPEG/WebP、およびPSD/KRA/Asepriteの制作ファイルは `.gitattributes` でGit LFS管理にします。画像本体はGitHub LFSへ、ポインターはGitのコミットへ保存します。同じ内容の原画とゲーム用PNGは同じLFSオブジェクトを参照します。

```powershell
git lfs install --local
git lfs pull
git lfs ls-files
```

画像を更新したら、通常どおり `git add`、`git commit`、`git push` を使います。LFSのpre-pushフックが画像本体を送信します。GitHub Actionsはcheckoutの `lfs: true` で画像を取得します。

既存のPNGも今回のコミットで再登録します。公開済みの過去の履歴は書き換えないため、古いコミットには通常のGitオブジェクトとして画像が残ります。

Git LFSは無制限の保存領域ではありません。含まれる容量や転送量、超過分の扱いは[GitHubのLFS課金説明](https://docs.github.com/en/billing/concepts/product-billing/git-lfs)を参照してください。この作業ではプランや課金設定を変更しません。

素材は内蔵image_genで作成しています。使用したプロンプトは各画像の隣に保存します。
