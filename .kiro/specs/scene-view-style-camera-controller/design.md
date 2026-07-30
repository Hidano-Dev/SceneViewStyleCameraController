# Design Document — SceneViewStyleCameraController

## Overview

本機能は、Unity の Game ビュー（Play モード実行中を含むランタイム）において任意の `Camera` コンポーネントに Unity エディタの Scene ビューと同等の視点操作を提供する `SceneViewStyleCameraController` MonoBehaviour を実装する。オービット・パン・ドリー・ルックアラウンド・フライスルー・FoV 操作の 6 操作系を Unity 新 Input System（`com.unity.inputsystem`）の直接 API のみで実現し、旧 `UnityEngine.Input` には一切依存しない。

操作の感度倍率は操作系ごとに独立したパラメータとして公開し、ScriptableObject アセットでまとめてインスペクタから参照できる。内部状態はカメラ位置・向き・ピボット点・ピボット距離の 4 要素で構成され、各操作はこの状態構造体を受け取って更新後の状態を返すステートレスハンドラで処理する。

開発者は本コンポーネントをカメラとは別の GameObject にアタッチすることも、カメラ自身の GameObject にアタッチすることも可能であり、既存の入力ハンドラや UI と競合しない形で導入できる。

### Goals

- Scene ビュー準拠の 6 操作系（オービット / パン / ドリー / ルックアラウンド / フライスルー / FoV）をランタイムで提供する
- `Time.unscaledDeltaTime` を使用してフレームレート非依存・`timeScale == 0` 耐性を確保する
- 操作系ごとの感度倍率を ScriptableObject プリセットとして管理し、バージョン間の入力感度差異を吸収する

### Non-Goals

- InputAction アセット / リバインド UI の提供
- 複数カメラの同時制御・Cinemachine / カメラスタック統合
- 物理コリジョン回避
- ゲームパッド・タッチ・XR デバイス対応
- 操作録画・リプレイ
- 「F キーでフレーミング」相当の機能

---

## Boundary Commitments

### This Spec Owns

- `SceneViewStyleCameraController` MonoBehaviour の全動作（入力処理・カメラ状態更新・カメラ Transform / fieldOfView 書き込み）
- `CameraState` 値型（ピボット点・ピボット距離・カメラ Transform 状態の正規表現）
- 各操作ハンドラ（`OrbitHandler`, `PanHandler`, `DollyHandler`, `LookAroundHandler`, `FlyThroughHandler`, `FovHandler`）の責務と契約
- `InputReaderService` の責務（新 Input System からのフレーム入力取得・UI ブロック判定）
- `SensitivitySettings` ScriptableObject の構造定義と全感度倍率パラメータの初期値
- `.asmdef` の依存宣言（`Unity.InputSystem`）

### Out of Boundary

- InputAction アセット / ActionMap の管理
- 対象カメラの `Camera` コンポーネント設定（Near/Far Clip, HDR 等）
- `EventSystem` の生存管理
- 他カメラ制御スクリプトとの競合解決（利用側の責任）
- Cinemachine / カメラスタックとの統合

### Allowed Dependencies

- `com.unity.inputsystem`（`Mouse.current`, `Keyboard.current` 直接 API）
- `UnityEngine.EventSystems.EventSystem`（UI ブロック判定のみ）
- `UnityEngine.Camera`（`fieldOfView`, `orthographic`, `transform` の読み書き）
- `UnityEngine.Time.unscaledDeltaTime`

### Revalidation Triggers

- `CameraState` の構造変更（フィールド追加 / 削除 / 型変更）
- `SensitivitySettings` のフィールド名変更（ScriptableObject アセットとのシリアライズ互換が失われる場合）
- Input System パッケージのメジャーバージョンアップ（API 互換性確認が必要）

---

## Architecture

### Architecture Pattern & Boundary Map

コンポーネントは **MonoBehaviour + ステートレスハンドラ** パターンで構成する。`SceneViewStyleCameraController` がオーケストレータとして入力読み取り・状態管理・カメラ書き込みを担い、各操作のロジックはステートレス静的クラスに委譲する。これにより操作ロジックを Unity ランタイムから分離してユニットテスト可能にする。

```mermaid
graph TB
    subgraph Runtime
        Mono[SceneViewStyleCameraController]
        InputReader[InputReaderService]
        State[CameraState]
        Cam[Camera Transform and fieldOfView]
    end

    subgraph Handlers
        Orbit[OrbitHandler]
        Pan[PanHandler]
        Dolly[DollyHandler]
        LookAround[LookAroundHandler]
        FlyThrough[FlyThroughHandler]
        Fov[FovHandler]
    end

    subgraph Config
        SensitivityPreset[SensitivitySettings ScriptableObject]
        SensitivityDirect[Inline Sensitivity Fields]
    end

    InputSystem[Unity Input System Mouse Keyboard]
    EventSystem[EventSystem UI Block]

    InputSystem --> InputReader
    EventSystem --> InputReader
    InputReader --> Mono
    SensitivityPreset --> Mono
    SensitivityDirect --> Mono
    Mono --> State
    State --> Orbit
    State --> Pan
    State --> Dolly
    State --> LookAround
    State --> FlyThrough
    State --> Fov
    Orbit --> State
    Pan --> State
    Dolly --> State
    LookAround --> State
    FlyThrough --> State
    Fov --> State
    State --> Mono
    Mono --> Cam
```

**Architecture Integration**:
- Selected pattern: MonoBehaviour + ステートレスハンドラ（責務分離・テスト容易性）
- 依存方向: `InputSystem` → `InputReaderService` → `SceneViewStyleCameraController` → `Handlers` → `CameraState` → `Camera`
- 既存パターン保持: Unity 標準の MonoBehaviour ライフサイクル（`Awake`, `OnEnable`, `OnDisable`, `Update`）
- `SensitivitySettings` が `null` の場合、MonoBehaviour 自身のインラインフィールドをフォールバックとして使用する

### Technology Stack

| レイヤ | 選択 / バージョン | 本機能における役割 | 備考 |
|--------|------------------|-------------------|------|
| Input | `com.unity.inputsystem` 1.7+ | マウスデルタ・スクロール・ボタン・キー読み取り | 直接 API（`Mouse.current`, `Keyboard.current`）を使用 |
| Runtime | Unity 2022.3 LTS 以上 | MonoBehaviour ライフサイクル・`Time.unscaledDeltaTime` | |
| Config | `UnityEngine.ScriptableObject` | 感度プリセットのアセット管理 | `CreateAssetMenu` でアセット作成を提供 |
| UI detection | `UnityEngine.EventSystems` | ポインタ UI オーバーラップ判定 | オプション依存（`EventSystem.current` null チェック必須） |

---

## File Structure Plan

### Directory Structure

```
Assets/
└── SceneViewStyleCameraController/
    ├── Runtime/
    │   ├── SceneViewStyleCameraController.asmdef   # Unity.InputSystem 依存を宣言
    │   ├── SceneViewStyleCameraController.cs        # MonoBehaviour オーケストレータ
    │   ├── CameraState.cs                           # ピボット点・距離・カメラ姿勢の値型
    │   ├── InputFrame.cs                            # フレームごとの入力スナップショット値型
    │   ├── InputReaderService.cs                    # 新 Input System 直接 API ラッパー
    │   ├── SensitivitySettings.cs                  # ScriptableObject 感度プリセット定義
    │   └── Handlers/
    │       ├── OrbitHandler.cs                      # Alt + 左ドラッグ オービット
    │       ├── PanHandler.cs                        # 中ボタンドラッグ パン
    │       ├── DollyHandler.cs                      # Alt + 右ドラッグ / ホイール ドリー
    │       ├── LookAroundHandler.cs                 # 右ドラッグ ルックアラウンド
    │       ├── FlyThroughHandler.cs                 # 右ボタン保持 + WASDQE フライスルー
    │       └── FovHandler.cs                        # Shift + ホイール FoV 操作
    └── Tests/
        ├── SceneViewStyleCameraController.Tests.asmdef   # Runtime asmdef を参照
        └── EditMode/
            ├── OrbitHandlerTests.cs
            ├── PanHandlerTests.cs
            ├── DollyHandlerTests.cs
            ├── LookAroundHandlerTests.cs
            ├── FlyThroughHandlerTests.cs
            ├── FovHandlerTests.cs
            └── CameraStateTests.cs
```

---

## System Flows

### Update ループの処理フロー

```mermaid
stateDiagram-v2
    [*] --> CheckEnabled : Update() 呼び出し
    CheckEnabled --> Idle : カメラ未割り当て or コンポーネント無効
    CheckEnabled --> ReadInput : カメラ割り当て済み

    ReadInput --> UIBlocked : ドラッグ開始 かつ IsPointerOverGameObject
    ReadInput --> ProcessInput : 通常入力

    UIBlocked --> Idle : 当フレーム終了

    ProcessInput --> OrbitOp : Alt + 左ドラッグ
    ProcessInput --> PanOp : 中ドラッグ or Alt + 中ドラッグ
    ProcessInput --> DollyOp : Alt + 右ドラッグ or Shift なしホイール
    ProcessInput --> LookAroundOp : 右ドラッグ（Alt なし）
    ProcessInput --> FlyOp : 右ボタン保持 + WASDQE
    ProcessInput --> FovOp : Shift + ホイール

    OrbitOp --> ApplyState
    PanOp --> ApplyState
    DollyOp --> ApplyState
    LookAroundOp --> ApplyState
    FlyOp --> ApplyState
    FovOp --> ApplyState

    ApplyState --> WriteCamera : Camera.transform / fieldOfView 書き込み
    WriteCamera --> [*]
    Idle --> [*]
```

> FlyThrough は右ボタン保持中に毎フレーム評価される継続操作である。他の操作は差分（delta）があるフレームのみハンドラを呼び出す。

### ピボット距離の更新フロー

```mermaid
graph LR
    DollyScroll[ホイールドリー] -->|カメラ位置を前後移動| UpdateDistance[ピボット距離スカラーを更新]
    Fov[FoV 操作] -->|カメラ位置を前後移動| UpdateDistance
    Orbit[オービット操作] -->|ピボット点不変・距離不変| NoDistanceChange[距離スカラー変更なし]
    LookAround[ルックアラウンド] -->|ピボット点を再配置| NoDistanceChange
    Pan[パン操作] -->|カメラとピボットを同量移動| NoDistanceChange
    DollyDrag[ドラッグドリー] -->|カメラとピボットを同量移動| NoDistanceChange
    FlyThrough[フライスルー] -->|カメラとピボットを同量移動| NoDistanceChange
```

---

## Requirements Traceability

| Requirement | Summary | Components | Interfaces | Flows |
|-------------|---------|------------|------------|-------|
| 1.1 | カメラ参照フィールド公開 | SceneViewStyleCameraController | `targetCamera` フィールド | — |
| 1.2 | 有効化時に入力処理開始 | SceneViewStyleCameraController | `OnEnable` | Update ループ |
| 1.3 | 未割り当て時の警告ログ | SceneViewStyleCameraController | `OnEnable` | — |
| 1.4 | 無効化時に入力処理停止 | SceneViewStyleCameraController | `OnDisable` | — |
| 1.5 | 別 GameObject でも動作 | SceneViewStyleCameraController | — | — |
| 1.6 | 実行中カメラ参照変更対応 | SceneViewStyleCameraController | `Update` の参照チェック | — |
| 2.1 | ピボット点の内部保持 | CameraState | `pivotPoint` フィールド | — |
| 2.2 | Alt + 左ドラッグでオービット | OrbitHandler | `OrbitHandler.Apply` | Update ループ |
| 2.3 | オービット中ピボット距離不変 | OrbitHandler, CameraState | `pivotDistance` 不変 | — |
| 2.4 | ピッチ −89〜+89 度クランプ | OrbitHandler | `Mathf.Clamp` | — |
| 2.5 | オービット感度倍率適用 | OrbitHandler, SensitivitySettings | `orbitSensitivity` | — |
| 2.6 | オービット中ピボット点不変 | OrbitHandler | `pivotPoint` 不変 | — |
| 3.1 | 中ドラッグでパン | PanHandler | `PanHandler.Apply` | Update ループ |
| 3.2 | Alt + 中ドラッグで同一パン挙動 | PanHandler | `InputFrame.isAltHeld` | — |
| 3.3 | パン量をピボット距離でスケーリング | PanHandler | `pivotDistance` 比例 | — |
| 3.4 | パン感度倍率適用 | PanHandler, SensitivitySettings | `panSensitivity` | — |
| 4.1 | Alt + 右ドラッグでドリー | DollyHandler | `DollyHandler.ApplyDrag` | Update ループ |
| 4.2 | Shift なしホイールでドリー | DollyHandler | `DollyHandler.ApplyScroll`, `InputFrame.scrollDelta` | — |
| 4.3 | ホイールドリー中ピボット点不変 | DollyHandler | `ApplyScroll`: `pivotPoint` 不変 | — |
| 4.4 | ドラッグドリー中ピボット点同量移動 | DollyHandler | `ApplyDrag`: `pivotPoint` 平行移動・距離維持 | — |
| 4.5 | ホイールドリーの最小距離クランプ | DollyHandler, CameraState | `minPivotDistance` | — |
| 4.6 | ドリー移動量を距離比例スケーリング | DollyHandler | `pivotDistance` 比例 | — |
| 4.7 | ドリー感度倍率適用 | DollyHandler, SensitivitySettings | `dollyDragSensitivity`, `dollyScrollSensitivity` | — |
| 5.1 | 右ドラッグ（Alt なし）でルックアラウンド | LookAroundHandler | `LookAroundHandler.Apply` | Update ループ |
| 5.2 | ルックアラウンド中カメラ位置不変 | LookAroundHandler | `cameraPosition` 不変 | — |
| 5.3 | ルックアラウンド後ピボット点再配置 | LookAroundHandler, CameraState | ピボット距離スカラー維持 | ピボット距離更新フロー |
| 5.4 | ルックアラウンド ピッチクランプ | LookAroundHandler | `Mathf.Clamp` | — |
| 5.5 | ルックアラウンド感度倍率適用 | LookAroundHandler, SensitivitySettings | `lookAroundSensitivity` | — |
| 6.1 | 右ボタン保持 + W/S で前後移動 | FlyThroughHandler | `FlyThroughHandler.Apply` | Update ループ |
| 6.2 | 右ボタン保持 + A/D で左右移動 | FlyThroughHandler | `FlyThroughHandler.Apply` | — |
| 6.3 | 右ボタン保持 + Q/E で上下移動 | FlyThroughHandler | `FlyThroughHandler.Apply` | — |
| 6.4 | Shift 加速倍率適用 | FlyThroughHandler, SensitivitySettings | `flyBoostMultiplier` | — |
| 6.5 | 右ボタン非押下時はフライ無効 | FlyThroughHandler | `InputFrame.isRightButtonHeld` | — |
| 6.6 | フライ感度倍率適用 | FlyThroughHandler, SensitivitySettings | `flyMoveSensitivity` | — |
| 6.7 | `Time.unscaledDeltaTime` 使用 | FlyThroughHandler | `InputFrame.unscaledDeltaTime` | — |
| 7.1 | 8 操作系の感度倍率フィールド公開 | SensitivitySettings | 全感度フィールド | — |
| 7.2 | 初期値の Scene ビュー準拠 | SensitivitySettings | 各フィールドのデフォルト値 | — |
| 7.3 | 変更の即時反映 | SceneViewStyleCameraController | 毎 Update で参照 | — |
| 7.4 | 感度 ≤ 0 時の無効化 | 各 Handler | 感度チェック | — |
| 7.5 | ScriptableObject プリセット対応 | SensitivitySettings, SceneViewStyleCameraController | `sensitivityPreset` フィールド | — |
| 8.1 | Shift + ホイールで FoV 操作 | FovHandler | `InputFrame.isShiftHeld`, `scrollDelta` | Update ループ |
| 8.2 | 構図保持計算（Dolly-Zoom 式） | FovHandler | `d_old × tan(FoV_old/2) = d_new × tan(FoV_new/2)` | ピボット距離更新フロー |
| 8.3 | FoV 中ピボット点不変 | FovHandler | `pivotPoint` 不変 | — |
| 8.4 | FoV 1〜179 度クランプ | FovHandler | `Mathf.Clamp` | — |
| 8.5 | 最小距離クランプ（FoV 前進時） | FovHandler | `minPivotDistance` | — |
| 8.6 | FoV 感度倍率適用 | FovHandler, SensitivitySettings | `fovSensitivity` | — |
| 8.7 | Orthographic カメラ時は FoV 無効 | FovHandler | `Camera.orthographic` チェック | — |
| 9.1 | フォーカス保持中の入力受付 | InputReaderService | アプリケーションフォーカス確認 | — |
| 9.2 | フォーカス喪失時の入力停止 | InputReaderService | `Application.isFocused` | — |
| 9.3 | UI オーバーラップ時の新規ドラッグ無効 | InputReaderService | `IsPointerOverGameObject()` | Update ループ |
| 9.4 | ドラッグ継続中は UI 判定しない | InputReaderService | `isDragging` フラグ | — |
| 9.5 | 対象外入力を消費しない | InputReaderService | 直接 API の読み取りのみ | — |
| 9.6 | `timeScale == 0` でも動作 | FlyThroughHandler, InputFrame | `Time.unscaledDeltaTime` | — |
| 10.1 | 有効化時の初期ピボット設定 | SceneViewStyleCameraController | `OnEnable` | — |
| 10.2 | 初期ピボット距離フィールド公開 | SceneViewStyleCameraController | `initialPivotDistance` | — |
| 10.3 | ルックアラウンド後ピボット点再配置 | LookAroundHandler, CameraState | — | ピボット距離更新フロー |
| 10.4 | パン / フライ後ピボット点平行移動 | PanHandler, FlyThroughHandler | — | — |
| 10.5 | ホイールドリー後ピボット距離スカラー更新 | DollyHandler, CameraState | `ApplyScroll` | ピボット距離更新フロー |
| 10.6 | ドラッグドリー後ピボット点平行移動・距離維持 | DollyHandler, CameraState | `ApplyDrag` | ピボット距離更新フロー |
| 10.7 | FoV 後ピボット距離スカラー更新 | FovHandler, CameraState | — | ピボット距離更新フロー |
| 10.8 | 初期ピボット距離 ≤ 0 の拒否 | SceneViewStyleCameraController | `OnValidate` | — |

---

## Components and Interfaces

### コンポーネント一覧

| Component | Domain/Layer | Intent | Req Coverage | Key Dependencies | Contracts |
|-----------|-------------|--------|--------------|-----------------|-----------|
| SceneViewStyleCameraController | Runtime / Orchestrator | 入力読み取り・状態管理・カメラ書き込みのオーケストレーション | 1.x, 7.3, 7.5, 9.x, 10.1, 10.2, 10.6b | InputReaderService (P0), SensitivitySettings (P1), Handlers (P0) | State |
| CameraState | Runtime / Value Type | ピボット点・ピボット距離・カメラ位置・カメラ回転の正規表現 | 2.1, 4.4, 5.3, 8.5, 10.x | — | State |
| InputFrame | Runtime / Value Type | フレームごとの入力スナップショット | 6.7, 9.x | — | State |
| InputReaderService | Runtime / Input | 新 Input System からのフレーム入力取得・UI ブロック判定 | 9.1, 9.2, 9.3, 9.4, 9.5, 9.6 | Mouse.current (P0), Keyboard.current (P0), EventSystem (P1) | Service |
| SensitivitySettings | Config / ScriptableObject | 8 操作系の感度倍率パラメータ管理 | 7.1, 7.2, 7.3, 7.4 | — | State |
| OrbitHandler | Handler / Static | Alt + 左ドラッグのオービットロジック | 2.2–2.6 | CameraState (P0) | Service |
| PanHandler | Handler / Static | 中ドラッグのパンロジック | 3.1–3.4 | CameraState (P0) | Service |
| DollyHandler | Handler / Static | Alt + 右ドラッグ / ホイールのドリーロジック | 4.1–4.7 | CameraState (P0) | Service |
| LookAroundHandler | Handler / Static | 右ドラッグ（Alt なし）のルックアラウンドロジック | 5.1–5.5 | CameraState (P0) | Service |
| FlyThroughHandler | Handler / Static | 右ボタン保持 + WASDQE のフライスルーロジック | 6.1–6.7 | CameraState (P0) | Service |
| FovHandler | Handler / Static | Shift + ホイールの FoV 操作ロジック | 8.1–8.7 | CameraState (P0) | Service |

---

### Runtime / Orchestrator

#### SceneViewStyleCameraController

| Field | Detail |
|-------|--------|
| Intent | MonoBehaviour オーケストレータ。入力読み取り、状態管理、ハンドラへの委譲、カメラへの書き込みを担う |
| Requirements | 1.1–1.6, 7.3, 7.5, 9.x, 10.1, 10.2, 10.6b |

**Responsibilities & Constraints**
- `OnEnable` で対象カメラ参照の検証、初期 `CameraState` の構築、初期ピボット点の設定を行う。
- `Update` で `InputReaderService.ReadFrame()` を呼び出し、`InputFrame` に応じた操作ハンドラを選択して `CameraState` を更新し、`Camera.transform` と `Camera.fieldOfView` に書き込む。
- 対象カメラが未割り当ての場合、`Update` 内のすべての処理をスキップし、`OnEnable` 時に 1 回だけ `Debug.LogWarning` を出力する。
- `SensitivitySettings` が `null` の場合、インラインフィールドの値を使用する。
- `OnValidate` で `initialPivotDistance <= 0` を検出したら警告ログを出力し、値を直前の有効値に戻す。

**Dependencies**
- Inbound: なし（Unity ランタイムが `Update` を呼び出す）
- Outbound: `InputReaderService` — フレーム入力取得（P0）
- Outbound: `OrbitHandler`, `PanHandler`, `DollyHandler`, `LookAroundHandler`, `FlyThroughHandler`, `FovHandler` — 状態更新委譲（P0）
- External: `UnityEngine.Camera` — Transform / fieldOfView 書き込み（P0）
- External: `SensitivitySettings` ScriptableObject — 感度パラメータ読み取り（P1）

**Contracts**: State [x]

##### State Management

- **State model**: `CameraState` を `private` フィールドとして保持。`Update` の末尾で Camera へ反映する。
- **Persistence & consistency**: セッション中のみ存在。コンポーネント無効化でカメラへの書き込みが停止するが、内部 `CameraState` は保持される。`OnEnable` で再初期化される。
- **Concurrency strategy**: Unity ランタイムはシングルスレッド実行のため競合なし。

##### Service Interface

```csharp
// SceneViewStyleCameraController の公開インスペクタフィールド（抜粋）
// [SerializeField] Camera targetCamera;
// [SerializeField] SensitivitySettings sensitivityPreset;  // null 許容（インラインフォールバック）
// [SerializeField] float initialPivotDistance = 10f;
// [SerializeField] float minPivotDistance = 0.1f;
// [SerializeField] SensitivitySettings inlineSensitivity;  // sensitivityPreset が null 時のフォールバック
```

- Preconditions: `targetCamera != null` のとき入力処理を実行する
- Postconditions: 毎 `Update` 末尾で `targetCamera.transform` と `targetCamera.fieldOfView` が最新 `CameraState` を反映する
- Invariants: `CameraState.pivotDistance >= minPivotDistance`

**Implementation Notes**
- Integration: 対象カメラは同一 GameObject でなくても参照可能。
- Validation: `OnValidate()` で `initialPivotDistance > 0` を保証する。実行中の変更は次フレームから反映。
- Risks: `targetCamera` が実行中に破棄された場合、`Update` で `null` チェックが必要。

---

### Runtime / Value Types

#### CameraState

| Field | Detail |
|-------|--------|
| Intent | カメラ視点状態の正規表現。全ハンドラが受け取り・返却する値型 |
| Requirements | 2.1, 2.3, 4.3, 4.4, 5.2, 5.3, 8.3, 8.5, 10.x |

**Contracts**: State [x]

##### State Management

```csharp
// CameraState の構造（値型）
// struct CameraState {
//     Vector3 position;        // カメラのワールド位置
//     Quaternion rotation;     // カメラのワールド回転
//     Vector3 pivotPoint;      // ピボット点のワールド座標
//     float pivotDistance;     // カメラ〜ピボット間距離（>= minPivotDistance）
// }
```

- **State model**: 不変に近い値型（struct）。ハンドラは新しい `CameraState` を返す。
- **Invariants**: `pivotDistance >= minPivotDistance`（強制は各ハンドラと SceneViewStyleCameraController が担う）

---

#### InputFrame

| Field | Detail |
|-------|--------|
| Intent | 1 フレームの入力スナップショット。InputReaderService が生成し、ハンドラに渡す |
| Requirements | 6.7, 9.1–9.6 |

**Contracts**: State [x]

```csharp
// InputFrame の構造（値型）
// struct InputFrame {
//     Vector2 mouseDelta;          // Mouse.current.delta.ReadValue()
//     float scrollDelta;           // Mouse.current.scroll.ReadValue().y
//     bool isLeftButtonHeld;
//     bool isRightButtonHeld;
//     bool isMiddleButtonHeld;
//     bool isAltHeld;
//     bool isShiftHeld;
//     bool isWHeld; bool isSHeld; bool isAHeld; bool isDHeld;
//     bool isQHeld; bool isEHeld;
//     float unscaledDeltaTime;     // Time.unscaledDeltaTime
//     bool isDragBlockedByUI;      // ドラッグ開始フレームに UI オーバーラップがあったか
//
//     static InputFrame Empty;     // デバイス未接続 / フォーカス喪失時のデフォルト
// }
```

---

### Runtime / Input

#### InputReaderService

| Field | Detail |
|-------|--------|
| Intent | 新 Input System の直接 API からフレームごとの入力を読み取り、UI ブロック判定を付加して `InputFrame` を返す |
| Requirements | 9.1, 9.2, 9.3, 9.4, 9.5, 9.6 |

**Responsibilities & Constraints**
- `Mouse.current` / `Keyboard.current` の null チェックを行い、デバイス未接続時は `InputFrame.Empty` を返す。
- `Application.isFocused` が `false` の場合は `InputFrame.Empty` を返す。
- 新規ドラッグ開始フレーム（ボタン押下瞬間かつ既存ドラッグ非実施）に `EventSystem.current.IsPointerOverGameObject()` を評価し、`isDragBlockedByUI` を設定する。
- ドラッグ継続中は `isDragBlockedByUI` を変更しない（9.4 の保証）。
- 入力イベントの消費（`event.Use()` 等）は行わない（9.5）。

**Dependencies**
- External: `UnityEngine.InputSystem.Mouse` — デルタ・スクロール・ボタン状態（P0）
- External: `UnityEngine.InputSystem.Keyboard` — キー状態（P0）
- External: `UnityEngine.EventSystems.EventSystem` — UI ブロック判定（P1、null 許容）
- External: `UnityEngine.Application.isFocused` — フォーカス状態（P0）

**Contracts**: Service [x]

##### Service Interface

```csharp
// internal class InputReaderService {
//     InputFrame ReadFrame();
// }
```

- Preconditions: なし（デバイス未接続・フォーカス喪失は内部処理）
- Postconditions: 返却する `InputFrame` は `Time.unscaledDeltaTime` を含む当フレームのスナップショット
- Invariants: ドラッグ継続中は `isDragBlockedByUI` を変更しない

**Implementation Notes**
- Risks: `EventSystem.current` が `null` のシーン（UI なし）では UI ブロックなしとみなす。

---

### Config / ScriptableObject

#### SensitivitySettings

| Field | Detail |
|-------|--------|
| Intent | 8 操作系の感度倍率パラメータを保持する ScriptableObject アセット |
| Requirements | 7.1, 7.2, 7.3, 7.4, 7.5 |

**Responsibilities & Constraints**
- `[CreateAssetMenu]` 属性でプロジェクトから直接アセット作成を可能にする。
- 各フィールドは `[Range(0, 10)]` 等でインスペクタ表示を補助するが、値は負を含まない float とする。
- SceneViewStyleCameraController は毎 `Update` で `SensitivitySettings` の値を参照する（要件 7.3 の即時反映）。

**Contracts**: State [x]

##### State Management

```csharp
// [CreateAssetMenu(fileName = "SensitivitySettings", menuName = "SceneViewCamera/SensitivitySettings")]
// class SensitivitySettings : ScriptableObject {
//     float orbitSensitivity        = 0.3f;    // オービット（度/px）
//     float panSensitivity          = 0.001f;  // パン（world units/px・距離1m基準）
//     float dollyDragSensitivity    = 0.005f;  // ドリー右ドラッグ（距離1m あたり m/px）
//     float dollyScrollSensitivity  = 0.1f;    // ドリーホイール（距離1m あたり m/tick）
//     float lookAroundSensitivity   = 0.3f;    // ルックアラウンド（度/px）
//     float flyMoveSensitivity      = 5.0f;    // フライスルー移動（m/s）
//     float flyBoostMultiplier      = 5.0f;    // Shift 加速倍率
//     float fovSensitivity          = 2.0f;    // FoV 変化量（度/tick）
// }
```

- **Invariants**: 各フィールドが 0 以下の場合、対応操作系は無効化される（ハンドラ側で判定）。

**Implementation Notes**
- Integration: `SceneViewStyleCameraController` は `sensitivityPreset` が `null` の場合、インラインの `SensitivitySettings` フィールドにフォールバックする。
- Validation: `OnValidate()` で負値を 0 にクランプする処理を追加することを推奨する。

---

### Handler / Static

#### OrbitHandler

| Field | Detail |
|-------|--------|
| Intent | Alt + 左ドラッグ入力からオービット後の `CameraState` を計算する |
| Requirements | 2.2–2.6 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class OrbitHandler {
//     static CameraState Apply(
//         CameraState state,
//         Vector2 mouseDelta,
//         float sensitivity,
//         float minPivotDistance
//     );
// }
```

- Preconditions: `sensitivity > 0`
- Postconditions: `state.pivotPoint` 不変。`state.pivotDistance` 不変。ピッチ角 −89〜+89 度にクランプ。
- Invariants: ヨー回転はワールド Y 軸基準。ピッチ回転はカメラローカル X 軸基準。

---

#### PanHandler

| Field | Detail |
|-------|--------|
| Intent | 中ボタンドラッグ入力からパン後の `CameraState` を計算する |
| Requirements | 3.1–3.4 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class PanHandler {
//     static CameraState Apply(
//         CameraState state,
//         Vector2 mouseDelta,
//         float sensitivity,
//         float minPivotDistance
//     );
// }
```

- Preconditions: `sensitivity > 0`
- Postconditions: `state.position` と `state.pivotPoint` が同量平行移動。移動量は `mouseDelta × sensitivity × pivotDistance` に比例。`state.pivotDistance` 不変。

---

#### DollyHandler

| Field | Detail |
|-------|--------|
| Intent | Alt + 右ドラッグまたはホイール入力からドリー後の `CameraState` を計算する |
| Requirements | 4.1–4.7 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class DollyHandler {
//     // ホイールドリー: ピボット固定・カメラのみ移動
//     static CameraState ApplyScroll(
//         CameraState state,
//         float dollyAmount,     // 正値 = 前進（ピボットへ接近）
//         float sensitivity,
//         float minPivotDistance
//     );
//     // ドラッグドリー: ピボットをカメラと同量移動・距離維持
//     static CameraState ApplyDrag(
//         CameraState state,
//         float dollyAmount,     // 正値 = 前進
//         float sensitivity,
//         float minPivotDistance
//     );
// }
```

- Preconditions: `sensitivity > 0`
- Postconditions（共通）: 移動量は `dollyAmount × sensitivity × pivotDistance`（ピボット距離に比例）。`state.rotation` 不変。
- Postconditions（`ApplyScroll`）: `state.pivotPoint` 不変。`state.pivotDistance` は `minPivotDistance` 以上にクランプ。`state.position` はビュー前方向に移動。
- Postconditions（`ApplyDrag`）: `state.position` と `state.pivotPoint` が同量平行移動。`state.pivotDistance` 不変（元のピボット位置を通り越して前進可能）。

---

#### LookAroundHandler

| Field | Detail |
|-------|--------|
| Intent | 右ドラッグ（Alt なし）入力からルックアラウンド後の `CameraState` を計算する |
| Requirements | 5.1–5.5 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class LookAroundHandler {
//     static CameraState Apply(
//         CameraState state,
//         Vector2 mouseDelta,
//         float sensitivity,
//         float minPivotDistance
//     );
// }
```

- Preconditions: `sensitivity > 0`
- Postconditions: `state.position` 不変。`state.pivotPoint` を `position + newForward × pivotDistance` に再配置。ピッチ −89〜+89 度クランプ。`state.pivotDistance` 不変。

---

#### FlyThroughHandler

| Field | Detail |
|-------|--------|
| Intent | 右ボタン保持中の WASDQE キー入力からフライスルー後の `CameraState` を計算する |
| Requirements | 6.1–6.7 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class FlyThroughHandler {
//     static CameraState Apply(
//         CameraState state,
//         InputFrame frame,
//         float moveSensitivity,
//         float boostMultiplier,
//         float minPivotDistance
//     );
// }
```

- Preconditions: `frame.isRightButtonHeld == true`。`moveSensitivity > 0`
- Postconditions: `state.position` と `state.pivotPoint` が同量移動。移動量は `speed × frame.unscaledDeltaTime`。Shift 押下時は `speed × boostMultiplier`。`state.pivotDistance` 不変。
- Invariants: Q/E 移動はワールド上下（`Vector3.up` / `Vector3.down`）。W/S/A/D はカメラローカル前後左右。

---

#### FovHandler

| Field | Detail |
|-------|--------|
| Intent | Shift + ホイール入力から FoV 操作後の `CameraState` と `fieldOfView` を計算する |
| Requirements | 8.1–8.7 |

**Contracts**: Service [x]

##### Service Interface

```csharp
// static class FovHandler {
//     static (CameraState newState, float newFov) Apply(
//         CameraState state,
//         float currentFov,
//         float scrollDelta,
//         float sensitivity,
//         float minPivotDistance,
//         bool isOrthographic
//     );
// }
```

- Preconditions: `sensitivity > 0`。`isOrthographic == false`（true の場合は即時リターンで入力状態をそのまま返す）
- Postconditions: `state.pivotPoint` 不変。`newFov` は 1〜179 度にクランプ。`state.pivotDistance` は `d_new = d_old × tan(FoV_old/2) / tan(FoV_new/2)` で更新（`minPivotDistance` 以上）。

---

## Data Models

### Domain Model

`CameraState` は本コンポーネントの中心的な集約ルートであり、すべての操作ハンドラが受け取り・返却する値型である。

```mermaid
graph LR
    CameraState -->|owns| PivotPoint[pivotPoint Vector3]
    CameraState -->|owns| PivotDistance[pivotDistance float]
    CameraState -->|owns| Position[position Vector3]
    CameraState -->|owns| Rotation[rotation Quaternion]

    PivotDistance -->|derives| Constraint[minPivotDistance クランプ]
```

**Business rules & invariants**:
- `pivotDistance >= minPivotDistance`（minPivotDistance デフォルト 0.1f）
- ルックアラウンド後: `pivotPoint = position + rotation * Vector3.forward * pivotDistance`
- オービット後: `position = pivotPoint - rotation * Vector3.forward * pivotDistance`

### Logical Data Model

| フィールド | 型 | 不変条件 | 更新操作 |
|-----------|-----|---------|---------|
| `position` | `Vector3` | — | Orbit, Pan, Dolly, LookAround, FlyThrough, Fov |
| `rotation` | `Quaternion` | 正規化 | Orbit, LookAround |
| `pivotPoint` | `Vector3` | — | Pan, FlyThrough（平行移動のみ）; LookAround（再配置） |
| `pivotDistance` | `float` | `>= minPivotDistance` | Dolly, Fov |

---

## Error Handling

### Error Strategy

本コンポーネントは Unity の `MonoBehaviour` ライフサイクル内で動作する。エラーは例外スロースではなく、ログ出力と処理スキップによる**Graceful Degradation** で処理する。

### Error Categories and Responses

| カテゴリ | 状況 | 対応 |
|---------|------|------|
| 設定エラー | `targetCamera == null` | `OnEnable` 時に `Debug.LogWarning` 1 回。`Update` 処理スキップ |
| 設定エラー | `initialPivotDistance <= 0` | `OnValidate` / `OnEnable` で警告ログ、前回有効値を使用 |
| 設定エラー | 感度倍率 `<= 0` | 当該ハンドラ内で早期リターン（操作無効化） |
| デバイスエラー | `Mouse.current == null` | `InputFrame.Empty` を返す（例外なし） |
| 環境エラー | `Application.isFocused == false` | `InputFrame.Empty` を返す |
| 仕様上の無効操作 | Orthographic カメラへの FoV 操作 | `FovHandler` で早期リターン（状態変更なし） |
| 境界値 | ドリー / FoV でピボット距離が最小値未満 | `minPivotDistance` にクランプ（フォールバック） |

### Monitoring

- `Debug.LogWarning` は `targetCamera == null` と `initialPivotDistance <= 0` の 2 条件のみ。頻繁なログ出力を避けるため、有効化ごとに 1 回に限定する。
- デバッグ用に `[ContextMenu("Reset Pivot to Camera Forward")]` を提供することを推奨するが、必須ではない。

---

## Testing Strategy

### Unit Tests（EditMode）

- `OrbitHandlerTests`: ピボット距離不変性・ピッチクランプ（89 度超え入力）・ゼロ感度での早期リターン
- `PanHandlerTests`: 移動量がピボット距離に比例することの検証・感度倍率適用
- `DollyHandlerTests`: 最小距離クランプ・ホイールドリーのピボット点不変性・ドラッグドリーのピボット点同量移動・距離比例スケーリング
- `LookAroundHandlerTests`: カメラ位置不変性・ピボット点再配置計算・ピッチクランプ
- `FlyThroughHandlerTests`: Shift 加速倍率・Q/E ワールド軸移動・右ボタン非押下時の無操作
- `FovHandlerTests`: Dolly-Zoom 式の数値検証・FoV クランプ（1 度 / 179 度）・Orthographic 時の無操作・最小距離クランプ
- `CameraStateTests`: `pivotDistance >= minPivotDistance` 不変条件

### Integration Tests（PlayMode）

- `SceneViewStyleCameraController` の `OnEnable` / `OnDisable` ライフサイクルと入力処理開始・停止の検証
- `sensitivityPreset == null` 時のインラインフォールバック動作確認
- `targetCamera` 実行中切り替えが次フレームから反映されることの確認
- `Time.timeScale = 0` 時のフライスルー動作確認（`unscaledDeltaTime` 使用）

### Performance

- `Update` 1 フレーム分の処理時間を Unity Profiler で計測し、0.1ms 未満であることを確認する（ハンドラは純粋な数値計算のみ）。

---

## Supporting References

詳細な調査ログ・設計判断の根拠は `research.md` を参照。

- [Class Mouse | Input System 1.14.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/api/UnityEngine.InputSystem.Mouse.html)
- [Unity Manual: ScriptableObject](https://docs.unity3d.com/Manual/class-ScriptableObject.html)
- [Unity Scripting API: CameraSettings (SceneView)](https://docs.unity3d.com/ScriptReference/SceneView.CameraSettings.html)
