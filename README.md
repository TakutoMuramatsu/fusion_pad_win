<p align="center">
  <img src="src/fusion_pad_win/Assets/fusion-pad-icon.svg" width="112" alt="fusion_pad_win icon">
</p>

<h1 align="center">fusion_pad_win</h1>

<p align="center">
  <strong>Mac-like trackpad gestures for Autodesk Fusion on Windows.</strong><br>
  Windows版Autodesk Fusionを、Precision Touchpadで自然に操作するための軽量ユーティリティです。
</p>

<p align="center">
  <a href="https://github.com/TakutoMuramatsu/fusion_pad_win/actions/workflows/build.yml"><img alt="Build" src="https://github.com/TakutoMuramatsu/fusion_pad_win/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://github.com/TakutoMuramatsu/fusion_pad_win/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/TakutoMuramatsu/fusion_pad_win?display_name=tag&sort=semver"></a>
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/github/license/TakutoMuramatsu/fusion_pad_win"></a>
  <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-5688B5">
</p>

<p align="center">
  <a href="https://takutomuramatsu.github.io/fusion_pad_win/"><strong>ダウンロードページ</strong></a>
  ·
  <a href="https://github.com/TakutoMuramatsu/fusion_pad_win/releases/latest/download/fusion_pad_win-Setup-x64.exe">最新インストーラーを直接ダウンロード</a>
</p>

## fusion_pad_winとは

`fusion_pad_win`は、Windows Precision TouchpadのRaw Inputを読み取り、Autodesk Fusionの3Dビュー上で行った2本指ジェスチャーをFusion標準のマウスナビゲーションへ変換するWindows常駐アプリです。

Fusionが前面にない場合や、ポインターがプロジェクトブラウザ／データパネルなどのUI上にある場合は変換しません。Chrome、Explorer、Visual Studioなど、Fusion以外のアプリの操作にも影響しません。

| タッチパッド操作 | Fusionでの操作 | 生成する入力 |
|---|---|---|
| 2本指で移動 | パン | 中ボタンドラッグ |
| Shift＋2本指で移動 | オービット | 物理Shift＋中ボタンドラッグ |
| 2本指でピンチ | ズーム | マウスホイール |
| Fusion内のブラウザ／データパネル上で2本指操作 | 通常のスクロール | なし |
| 1本指、またはFusion以外での操作 | Windows標準動作 | なし |

## 動作要件

- Windows 10 version 1809以降、またはWindows 11
- x64環境
- Windows Precision Touchpad対応端末
- Autodesk Fusion

インストーラーには必要な.NETランタイムを同梱しています。通常のインストールと実行に管理者権限は不要です。管理者権限で起動したFusionを操作する場合のみ、設定から`管理者として実行`を有効にできます。

## インストール

1. [ダウンロードページ](https://takutomuramatsu.github.io/fusion_pad_win/)から最新インストーラーを取得します。
2. `fusion_pad_win-Setup-x64.exe`を実行します。
3. インストール完了後、通知領域のアイコンから設定を開きます。

Windowsへのサインイン時に自動起動する設定は既定で有効です。インストール時、または`アプリ → Windows 起動時に自動起動`から変更できます。アンインストールはWindowsの`設定 → アプリ → インストールされているアプリ`から行えます。

> [!IMPORTANT]
> 現在の配布物はコード署名されていません。そのため、Windows SmartScreenが確認を表示する場合があります。インストーラーは必ずこのリポジトリのGitHub Releasesから取得してください。各Releaseには`SHA256SUMS.txt`を添付します。

PowerShellでハッシュを確認する例:

```powershell
Get-FileHash .\fusion_pad_win-Setup-x64.exe -Algorithm SHA256
```

## Fusionの初期設定

Fusionで次の設定を行ってください。

1. `基本設定 → 一般 → パン、ズーム、オービットのショートカット`を`Fusion`に設定
2. `Windowsタッチパッドをジェスチャーに使用`をオフ

このプリセットでは、中ボタンドラッグがパン、Shift＋中ボタンドラッグがオービット、マウスホイールがズームとして動作します。

## アプリの設定

通知領域の`fusion_pad_win`アイコンをクリックすると設定を開けます。アイコンが見つからない場合は、Windowsの`隠れているインジケーターを表示する（^）`を確認してください。

- **Fusionの設定** — Fusion側で必要な初期設定
- **タッチパッド** — パン／オービット／ズームの感度と方向反転
- **アプリ** — Windows自動起動と管理者権限
- **ログ** — 診断ログの有効化とエクスポート
- **About／ライセンス** — バージョン、プロジェクト情報、ライセンス

設定は`%LOCALAPPDATA%\fusion_pad_win\preferences.json`へ保存されます。

## 入力の安全性

- 2本指ジェスチャー開始時に、ポインター下がFusionの3Dビューかを一度だけ判定します。
- パン／オービット／ズームの分類は、指を離すかタイムアウトするまで安定して維持します。
- パン／オービット中でも、物理Shiftの押下状態に応じて即座に操作を切り替えます。
- 中ボタンの押下状態を明示的に管理し、指の解放、フォーカス喪失、終了、例外、タイムアウト時に必ず解放します。
- アプリ自身が生成した入力を識別し、物理マウスの入力を可能な限り維持します。
- 高速スワイプ後の縦／横方向の慣性ホイールは、3Dビュー操作中に限って短時間抑制します。

## プライバシー

テレメトリー、広告、アカウント、クラウド通信、自動更新機能はありません。タッチ座標と生成入力はPC内だけで処理されます。詳しくは[PRIVACY.md](PRIVACY.md)を参照してください。

## トラブルシューティング

### Fusionで反応しない

- Fusionが前面にあることを確認してください。
- ポインターを3Dビュー上に置いて操作してください。
- Fusionのショートカットプリセットが`Fusion`であることを確認してください。
- `Windowsタッチパッドをジェスチャーに使用`をオフにしてください。
- 通知領域に`fusion_pad_win`があることを確認してください。

### 管理者として起動したFusionで反応しない

`fusion_pad_win`の`アプリ → 管理者として実行`を有効にしてください。Windowsタスクスケジューラへ専用タスクを登録するため、変更時にUACが表示される場合があります。

### 診断情報を確認したい

軽量な状態ログは`%LOCALAPPDATA%\fusion_pad_win\fusion_pad_win-status.log`、重大なエラーは同じ場所の`fusion_pad_win-error.log`へ保存されます。詳細ログは設定画面から明示的に有効化できます。

## 開発

### 必要な環境

- Visual Studio 2022（Windowsアプリケーション開発ワークロード）
- .NET 10 SDK
- Windows App SDK
- Inno Setup 6または7（インストーラー生成時のみ）

### ビルド

```powershell
git clone https://github.com/TakutoMuramatsu/fusion_pad_win.git
cd fusion_pad_win
dotnet restore fusion_pad_win.sln
dotnet build fusion_pad_win.sln -c Debug -p:Platform=x64
```

### インストーラー生成

```powershell
.\scripts\build-installer.ps1
```

次の成果物が生成されます。

- `dist/win-x64-self-contained/fusion_pad_win.exe`
- `dist/installer/fusion_pad_win-Setup-<version>-x64.exe`
- `dist/installer/fusion_pad_win-Setup-x64.exe`
- `dist/installer/SHA256SUMS.txt`

## アーキテクチャ

```text
Precision Touchpad
  → Windows Raw Input
  → 既存HID/contact parser
  → Fusion foreground / 3D viewport判定
  → 2-contact gesture state machine
      ├─ Translation → MMB drag → Pan
      ├─ Shift + Translation → Shift + MMB drag → Orbit
      └─ Pinch → Mouse wheel → Zoom
```

入力コールバック上ではブロッキング処理を避け、Fusionプロセス情報はキャッシュし、表示領域の判定はジェスチャー開始時にだけ行います。

## リポジトリ構成

```text
fusion_pad_win/
├─ src/
│  ├─ fusion_pad_win/          # 常駐アプリ、ジェスチャー処理、設定UI
│  └─ fusion_pad_win.Elevator/ # 管理者権限起動用の小さなヘルパー
├─ installer/                  # Inno Setup定義
├─ scripts/                    # ビルド、バージョン、ライセンス収集
├─ docs/                       # 公開ダウンロードページ
├─ .github/                    # CI、Release、Pages、Issueテンプレート
├─ ATTRIBUTION.md              # 継承元と新規実装の来歴
├─ LICENSE
└─ THIRD_PARTY_NOTICES.md
```

## リリース

`v<major>.<minor>.<patch>`形式のタグをpushすると、GitHub Actionsがx64自己完結型ビルドとインストーラーを生成し、GitHub Releaseへバージョン付き／固定名の両方を添付します。バージョン更新には次を使用します。

```powershell
.\scripts\set-version.ps1 0.1.27
```

詳細は[CONTRIBUTING.md](CONTRIBUTING.md)を参照してください。

## コントリビューションとセキュリティ

IssueやPull Requestを歓迎します。バグ報告にはWindows／Fusionのバージョン、端末機種、タッチパッド情報、再現手順を含めてください。

- [コントリビューションガイド](CONTRIBUTING.md)
- [コミュニティ行動規範](CODE_OF_CONDUCT.md)
- [セキュリティポリシー](SECURITY.md)
- [変更履歴](CHANGELOG.md)

## ライセンスとクレジット

`fusion_pad_win`として新たに作成された部分は[MIT License](LICENSE)で公開しています。

Raw Input/HID解析、contact tracking、WinUIライフサイクル、`SendInput`処理の基盤には[ClementGre/ThreeFingerDragOnWindows](https://github.com/ClementGre/ThreeFingerDragOnWindows)のコードを含みます。また、そのタッチパッド実装には[emoacht/RawInput.Touchpad](https://github.com/emoacht/RawInput.Touchpad)由来のコードが含まれます。両プロジェクトの元の著作権表示とMITライセンス本文は個別に保持しています。詳しい来歴は[ATTRIBUTION.md](ATTRIBUTION.md)、依存パッケージを含む通知は[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)を参照してください。

`fusion_pad_win`はAutodeskおよび各原著作者による公式プロジェクトではなく、承認・提携を示すものではありません。AutodeskおよびFusionは各権利者の商標です。
