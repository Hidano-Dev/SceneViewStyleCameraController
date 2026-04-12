# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-04-12

### Added

- `SceneViewStyleCameraController` MonoBehaviour コンポーネント
- Scene ビュー準拠の操作系
  - Alt + 左ドラッグによるオービット（ピボット中心回転）
  - 中ボタンドラッグによるパン（平行移動）
  - Alt + 右ドラッグ / ホイールによるドリー（前後移動）
  - 右ドラッグによるルックアラウンド（FPS 風見回し）
  - 右ドラッグ + WASDQE によるフライスルー（Shift 加速対応）
- Shift + ホイールによる構図維持 FoV 操作（Dolly-Zoom 方式）
- Ctrl + R による初期状態リセット
- `SensitivitySettings` ScriptableObject による感度プリセット管理
- 操作系ごとの独立した感度倍率（8 系統）
- UI 要素上でのドラッグ開始ブロック（EventSystem 連携）
- `Time.unscaledDeltaTime` ベースのフレームレート非依存動作
- 直交投影カメラでの FoV 操作自動無効化
