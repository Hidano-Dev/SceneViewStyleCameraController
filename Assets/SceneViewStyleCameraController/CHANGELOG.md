# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.0] - 2026-08-15

### Fixed

- Alt + 右ドラッグのドリーでピボット点がカメラと同量移動していたのを、本家 Scene ビューに合わせてピボット固定に修正（1.1.0 での変更を取り消し。マウスホイールと同様、ピボットは動かさずカメラのみ前後移動し、`Min Pivot Distance` でクランプする）

### Added

- F キーによるフォーカス機能（Scene ビューの Frame Selected 相当）。対象の階層全体の Renderer バウンズ（無い場合は Collider、どちらも無い場合は位置中心の単位バウンズ）が画面に収まる距離まで、回転を保ったままカメラを移動し、ピボット点をバウンズ中心へ移す
  - フォーカス対象: エディタ再生中は Hierarchy で選択中のシーンオブジェクトを優先し、未選択時およびビルド実行時は新設の `Focus Target`（Inspector / `FocusTarget` プロパティ）にフォールバック
  - フォーカス移動は ease-out イージング付きのスムーズアニメーション（`Focus Animation Duration`、デフォルト 0.25 秒、0 で即時移動）。アニメーション中にドラッグ・スクロール操作をするとその場で中断して通常操作へ移行し、再フォーカス時は現在位置から滑らかに繋がる
  - スクリプト API `Focus(Transform)` で任意の Transform へフォーカス可能（`Focus(Transform, bool instant)` で即時移動の強制も可）
  - 直交投影カメラでは `orthographicSize` を対象が収まるサイズに更新

## [1.2.0] - 2026-07-30

### Added

- Inline Sensitivity に `Enable` チェックボックスを追加（有効時は Preset の有無にかかわらずインライン感度値でオーバーライド。無効時はインラインフィールドが編集不可になり、Preset の値を使用。Preset 未設定時は従来どおりインライン値にフォールバック）
- Inspector に `Copy From Preset` ボタンを追加（Preset 設定時のみ有効。Preset の各感度値をインライン側へコピー）

### Changed

- Play モード中にインライン感度値を変更した場合も即時反映されるように（感度値は毎フレーム評価される）

## [1.1.0] - 2026-07-30

### Changed

- ドリー移動量をピボット距離に比例してスケーリングするように変更（遠景ほど速く、近景ほど遅く。Unity Scene ビューの実挙動に準拠）
- Alt + 右ドラッグのドリーでピボット点をカメラと同量平行移動するように変更（ピボット距離を維持し、元のピボット位置を通り越して前進し続けられる。マウスホイールは従来どおりピボット固定でカメラのみ移動）
- 上記に伴い `DollyHandler.Apply` を `ApplyScroll`（ホイール用）と `ApplyDrag`（右ドラッグ用）に分割
- ドリー感度の初期値を調整: `Dolly Drag Sensitivity` 0.05 → 0.005、`Dolly Scroll Sensitivity` 1.0 → 0.1（距離比例スケーリング導入のため。ピボット距離 10 で従来と同等の速度）

## [1.0.4] - 2026-07-17

### Added

- Inspector 等の外部からのカメラ Transform / FoV 編集を内部状態へ自動同期（再生中にマウス操作と Inspector の数値編集を相互に併用可能に。同期時はピボット距離を維持し、ピボットを新しい前方軸上へ再配置）

### Changed

- `Default Pivot Target` 未設定時の初期ピボット距離を `Initial Pivot Distance` とカメラのグローバル Z 座標の絶対値の小さい方に変更（下限は `Min Pivot Distance`。原点付近を注視する配置でピボットがカメラより奥へ行き過ぎないようにするため）

## [1.0.3] - 2026-07-13

### Changed

- Prefab `SceneViewStyleCamera` の構成と初期値を調整（Camera を子 GameObject に分離し、初期位置・向きを変更。FoV 60 → 12、Near Clip 0.3 → 0.01）

## [1.0.2] - 2026-07-13

### Added

- `Default Pivot Target`: 初期注視点を `Transform` で指定可能に（設定時はカメラが有効化時にその点を向き、ピボット点となる）
- `Target Camera` 未設定時の自動解決（同一 GameObject 上の `GetComponent` → シーン内 `depth` 最大の `Camera`）
- デフォルト感度プリセット `Settings/DefaultSensitivitySettings.asset`
- セットアップ済み Prefab `Prefabs/SceneViewStyleCamera.prefab`（Camera / AudioListener / コントローラ同梱、シーンのカメラと置き換えるだけで使用可能）

## [1.0.1] - 2026-04-16

### Changed

- Alt + 右ドラッグのドリー入力をマウス Y 移動のみから X + Y 移動の合算に変更（Scene ビューの挙動に合わせ、横方向のドラッグでもドリーできるように）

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
