# Contributing to fusion_pad_win

コントリビューションありがとうございます。`fusion_pad_win`はAutodesk Fusion専用の小さなWindowsユーティリティとして、入力遅延の少なさ、安全なボタン解放、Fusion以外へ影響しないことを最優先にしています。

## Issueを作成する前に

- 同じ内容のIssueがないか確認してください。
- バグの場合はWindows／Fusionのバージョン、PC機種、タッチパッド、再現手順を記載してください。
- ログを添付する場合は、共有前にユーザー名やローカルパスなどを確認してください。
- 脆弱性は公開Issueではなく[SECURITY.md](SECURITY.md)の手順で報告してください。

## 開発環境

- Windows 10 version 1809以降、またはWindows 11
- Visual Studio 2022のWindowsアプリケーション開発ワークロード
- .NET 10 SDK
- Inno Setup 6または7（インストーラーを変更する場合）

```powershell
dotnet restore fusion_pad_win.sln
dotnet build fusion_pad_win.sln -c Debug -p:Platform=x64
```

## Pull Request

1. 変更の目的を1つに絞ったブランチを作成してください。
2. 既存のRaw Input／HID解析、contact tracking、message loopは、必要性が明確でない限り大きく変更しないでください。
3. 入力コールバック内にI/O、待機、プロセス検索、不要なallocationを追加しないでください。
4. MMB DOWNを追加・変更する場合、すべての終了経路でMMB UPが保証されることを確認してください。
5. Fusion以外で入力生成やネイティブ入力の遮断が起きないことを確認してください。
6. 動作変更にはREADMEまたはCHANGELOGの更新を含めてください。
7. 自分が作成した、または提出する権利を持つコード・文章・画像だけを含めてください。

Pull Requestの説明には、変更理由、確認方法、残っている制約を記載してください。UI変更には可能であればスクリーンショットを添付してください。

## 手動確認チェックリスト

- 3Dビュー上でパン、Shiftによるオービット切替、ピンチズームが動作する
- プロジェクトブラウザとデータパネルで通常の縦スクロールが動作する
- 高速スワイプ後の縦／横慣性が3Dビュー操作へ混入しない
- Fusionがフォーカスを失った瞬間にMMBが解放される
- Chrome、ExplorerなどFusion以外で通常のタッチパッドと物理マウスが動作する
- 通知領域アイコン、設定画面、自動起動が動作する

## バージョンとリリース（maintainer）

```powershell
.\scripts\set-version.ps1 0.1.27
.\scripts\check-version.ps1
.\scripts\build-installer.ps1
```

変更を`main`へ取り込んだ後、同じバージョンのタグをpushします。

```powershell
git tag v0.1.27
git push origin v0.1.27
```

Releaseワークフローが次を生成します。

- バージョン付きインストーラー
- 最新版への固定リンク用インストーラー`fusion_pad_win-Setup-x64.exe`
- `SHA256SUMS.txt`

## ライセンス

Pull Requestを提出することで、コントリビューターは次を確認するものとします。

- 変更を自分で作成したか、その変更を提出するために必要な権利と許可を持っている
- 変更を本リポジトリの[MIT License](LICENSE)の下で提供できる
- 他者のコード、文章、画像、アイコン、フォント、生成物を含める場合、その出典とライセンスを明示している
- 秘密情報、個人情報、契約上公開できない情報を含めていない

第三者コードや依存パッケージを追加・更新する場合は、互換性だけでなく、正確な出典、バージョン、著作権表示、ライセンス本文、必要なNOTICEを確認してください。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)と配布物の`LICENSES`収集処理も同時に更新します。出典や権利関係を確認できない内容は取り込みません。

参加者には[CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)も適用されます。
