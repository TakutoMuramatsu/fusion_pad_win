# Changelog

このプロジェクトの重要な変更を記録します。形式は[Keep a Changelog](https://keepachangelog.com/ja/1.1.0/)を参考にし、バージョンは[Semantic Versioning](https://semver.org/lang/ja/)に従います。

## [Unreleased]

### Fixed

- Fusionから開いたファイル選択／アップロードダイアログ内で、2本指操作が画面移動へ変換される問題を修正
- 押し出し、面のオフセット、合成グループ作成などのコマンドパレット表示中も、3Dビュー上でパン／オービット／ズームできるよう修正
- バージョン更新スクリプトがAppX manifestのWindows最小バージョンまで置換する問題を修正

### Changed

- プロジェクト自身と継承元2件のMITライセンスを分離し、出典・著作権・改変範囲を追跡できる帰属表示へ整理
- 自己完結型配布物へWindows App SDK MLを含む依存パッケージのライセンス／第三者通知を収録
- コントリビューションの権利確認ルールとコミュニティ行動規範を追加
- OSS公開向けにREADME、コントリビューションガイド、セキュリティポリシー、Issue／Pull Requestテンプレートを整備
- 1クリックで最新版インストーラーを取得できる配布ページを追加
- タグからGitHub Release、固定名インストーラー、SHA-256を自動生成する公開フローを追加
- 使用されていない旧ThreeFingerDrag画面・処理・画像とUI依存関係を削除

## [0.1.23] - 2026-08-20

### Added

- Fusionの3Dビューとブラウザ／データパネルを区別する表示領域判定

### Changed

- 3Dビュー外の2本指操作をWindows標準スクロールとして通過させるよう変更

## [0.1.22] - 2026-08-20

### Fixed

- 高速な横スワイプ後に残る慣性ホイール入力が3Dビューへ混入する問題を修正

[Unreleased]: https://github.com/TakutoMuramatsu/fusion_pad_win/commits/main
[0.1.23]: https://github.com/TakutoMuramatsu/fusion_pad_win/commit/453af5af60dfe19736484f5e52fe5b89f37f5ee5
[0.1.22]: https://github.com/TakutoMuramatsu/fusion_pad_win/commit/02239f617c33b8c56db93fc698b86aeaeb84ba5d
