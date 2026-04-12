# Research & Design Decisions

---
**Purpose**: ディスカバリーフェーズで得た調査結果、アーキテクチャ上の検討事項、および設計判断の根拠を記録する。

---

## Summary

- **Feature**: `scene-view-style-camera-controller`
- **Discovery Scope**: New Feature（グリーンフィールド — C# ソースファイルは未存在）
- **Key Findings**:
  - Unity 新 Input System の直接 API（`Mouse.current` / `Keyboard.current`）を `Update()` 内で使用する方式が、MonoBehaviour カメラコントローラに最も適合する。InputActionAsset は本コンポーネントの用途に対してオーバーエンジニアリングとなる。
  - `Mouse.current.delta.ReadValue()` はフレーム間の累積差分を返す。スクロールは `Mouse.current.scroll.ReadValue().y`、キー状態は `Keyboard.current.<key>.isPressed` で取得できる。
  - ScriptableObject による感度プリセットはインスペクタ参照のみとし、ランタイム中の動的切り替えは行わない（要件 7.5）。`CreateAssetMenu` 属性でアセット作成を容易にする。

## Research Log

### Unity 新 Input System — 直接 API

- **Context**: `MonoBehaviour.Update()` 内でマウスデルタ・スクロール・キー状態を単一コンポーネントから読み取る最小構成を検証する必要があった。
- **Sources Consulted**:
  - [Class Mouse | Input System 1.14.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/api/UnityEngine.InputSystem.Mouse.html)
  - [Mouse support | Input System 1.0.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.0/manual/Mouse.html)
- **Findings**:
  - `Mouse.current` は現在アクティブなマウスデバイスを返す（未接続時は `null`）。
  - `Mouse.current.delta.ReadValue()` → `Vector2`（フレーム差分）
  - `Mouse.current.scroll.ReadValue().y` → `float`（垂直スクロール量）
  - `Mouse.current.leftButton.isPressed` / `.rightButton.isPressed` / `.middleButton.isPressed` → ボタン押下状態
  - `Keyboard.current.<key>.isPressed` でフライスルー用キー（WASDQE）・修飾キー（Alt, Shift）を取得。
  - InputActionAsset 方式に比べ、直接 API はバインディング設定ファイルが不要で、デバッグのオーバーヘッドが小さい。
- **Implications**:
  - `InputReaderService` はデバイス直接読み取り方式で実装する。
  - `Mouse.current == null` チェックをフレームごとに行い、デバイス未接続時に例外を防ぐ。

### Assembly Definition（.asmdef）依存関係

- **Context**: 要件に `com.unity.inputsystem` への `.asmdef` 依存明示が必要と記載されている。
- **Sources Consulted**: Unity パッケージマネージャドキュメント
- **Findings**:
  - `.asmdef` の `references` に `"Unity.InputSystem"` を追加することで依存を明示できる。
  - テスト用 `.asmdef`（`EditMode` / `PlayMode`）は別アセンブリとし、本体 `.asmdef` を参照する。
- **Implications**:
  - `SceneViewStyleCameraController.asmdef` を Runtime フォルダに配置し、`Unity.InputSystem` を参照。
  - テスト用に `SceneViewStyleCameraController.Tests.asmdef` を別フォルダに配置する。

### Scene ビューの FoV 操作挙動（Dolly-Zoom 相当）

- **Context**: 要件 8.2 の `d_old × tan(FoV_old/2) = d_new × tan(FoV_new/2)` 式の設計への反映を確認。
- **Findings**:
  - Unity Scene ビューは、Shift+ホイールで FoV を変更しつつカメラ位置をビュー軸方向へ移動し、被写体の視覚サイズを一定に保つ。
  - 上記式を解くと `d_new = d_old × tan(FoV_old/2) / tan(FoV_new/2)`。
  - 新カメラ位置 = ピボット点 + カメラ前方逆方向 × `d_new`。
  - FoV は `Camera.fieldOfView`（1〜179 度）でクランプ。
- **Implications**:
  - `FovOperationHandler` は FoV 変化量をスクロール量 × 感度倍率として算出し、上記式でカメラ位置を再計算する。
  - ピボット点は変化させず、ピボット距離スカラーを `d_new` に更新する。

### ピボット距離の管理

- **Context**: 要件 10 全体。Unity Scene ビューのピボット距離管理との整合性確認。
- **Findings**:
  - Unity Scene ビューはカメラとピボット（注視点）間の距離を単一スカラーで管理する。
  - ドリー・FoV 操作はピボット点のワールド座標を変えず、ピボット距離スカラーを更新する。
  - ルックアラウンドはピボット点を `カメラ位置 + forward × pivotDistance` に再配置する。
  - パン・フライスルーはカメラとピボット点を同量平行移動する（距離スカラー不変）。
- **Implications**:
  - `CameraState` が `pivotPoint（Vector3）` と `pivotDistance（float）` を両方保持する。
  - 各オペレーションハンドラは `CameraState` を受け取り、更新後の状態を返すステートレス設計とする。

### EventSystem との共存（UI オーバーラップ判定）

- **Context**: 要件 9.3 — ポインタが UI 要素上にある場合のドラッグ無効化。
- **Findings**:
  - `UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()` で判定可能。
  - UI が存在しない場合は `EventSystem.current == null` になりえるため、null チェックが必要。
  - 判定タイミングはドラッグ開始時（ボタン押下瞬間）のみとし、ドラッグ継続中は判定しない（要件 9.4）。
- **Implications**:
  - `InputReaderService` がドラッグ開始フレームで `IsPointerOverGameObject()` を評価し、`isBlockedByUI` フラグを設定する。
  - ドラッグ継続中はフラグを変更しない。

### `Time.unscaledDeltaTime` の使用

- **Context**: 要件 6.7 / 9.6 — `timeScale == 0` でも動作すること。
- **Findings**:
  - `Time.unscaledDeltaTime` は `timeScale` 非依存のフレーム時間を返す。
  - 移動・回転量の算出に一貫して使用することで、ゲームのポーズ中でもカメラ操作が可能になる。
- **Implications**:
  - フライスルー移動はすべて `Time.unscaledDeltaTime` を乗じる。回転系（オービット・ルックアラウンド）はデルタそのものが変位量のため乗算不要。

## Architecture Pattern Evaluation

| オプション | 説明 | 強み | リスク / 制限 | 備考 |
|----------|------|------|--------------|------|
| 単一 MonoBehaviour | すべてのロジックを 1 クラスに集約 | シンプル・導入容易 | テスト困難・肥大化しやすい | 小規模なら許容できるが、本機能は操作系 6 種で肥大化必至 |
| MonoBehaviour + ステートレスハンドラ | MonoBehaviour が入力・状態管理を担い、各操作系をピュアな静的クラスに分割 | テスト容易・責務明確 | 軽微な間接参照オーバーヘッド | 今回採用。Unity 新 Input System との相性が良い |
| State Machine + Command パターン | 操作ごとに State / Command を定義 | 拡張性高い | 設計・実装コストが高い | 本機能の複雑度には過剰 |

## Design Decisions

### Decision: 直接 API vs InputActionAsset

- **Context**: 入力取得に InputAction アセット方式と直接 API 方式のどちらを使うか。
- **Alternatives Considered**:
  1. `InputActionAsset` + `InputActionMap` — バインディングをアセットで管理
  2. 直接 API（`Mouse.current` / `Keyboard.current`）— コード内で直接読み取り
- **Selected Approach**: 直接 API
- **Rationale**: 本コンポーネントは固定のマウス + キーボードバインディングのみを使用し、リバインド UI は要件外。アセット管理コストを排除し、コンポーネント単体で完結する配置を優先する。
- **Trade-offs**: リバインドは不可になるが、要件に含まれないため問題なし。デバイス未接続時の null チェックが必要。
- **Follow-up**: `Mouse.current == null` / `Keyboard.current == null` ガードを `InputReaderService.ReadFrame()` の冒頭で確認する。

### Decision: ScriptableObject 感度プリセット — インスペクタ参照のみ

- **Context**: 要件 7.5 — 感度パラメータをまとめた ScriptableObject をインスペクタから参照できること。ランタイム中の動的切り替えは不要。
- **Alternatives Considered**:
  1. ScriptableObject への参照フィールド（変更は `null` チェックと Copy-on-first-use）
  2. ランタイム中の `INotifyPropertyChanged` 連携（動的切り替え）
- **Selected Approach**: インスペクタ参照フィールドのみ。`OnEnable()` 時に参照を確定し、以降は読み取り専用として扱う。
- **Rationale**: 要件 7.5 が明示的に「ランタイム中のプロファイル動的切り替えはサポートしない」と定めているため。
- **Trade-offs**: ランタイム中の切り替えは不可になるが仕様上問題なし。ScriptableObject が `null` の場合は MonoBehaviour 自身のインスペクタフィールドにフォールバックする。
- **Follow-up**: ScriptableObject が `null` の場合に `SensitivitySettings` を直接フィールドから読み取るフォールバックロジックを `SceneViewStyleCameraController` 内で確認する。

### Decision: ステートレスオペレーションハンドラ

- **Context**: 操作系ごとのロジック分割方法。
- **Alternatives Considered**:
  1. MonoBehaviour 内にすべてのオービット・パン・ドリーロジックをメソッドとして記述
  2. 各操作系を static クラスのメソッドとして分離（ステートレス）
- **Selected Approach**: ステートレス static クラス（`OrbitHandler`, `PanHandler`, `DollyHandler`, `LookAroundHandler`, `FlyThroughHandler`, `FovHandler`）
- **Rationale**: `CameraState` を値として受け渡すことで、Unity ランタイムから切り離してユニットテスト可能になる。
- **Trade-offs**: 間接参照が増えるが、パフォーマンス影響は無視できる。
- **Follow-up**: `CameraState` の mutable / immutable 設計を実装時に確定する（struct vs class）。

## Risks & Mitigations

- `Mouse.current == null` でのフレーム例外 — `InputReaderService.ReadFrame()` 冒頭でデバイス存在確認を行い、未接続時は `InputFrame.Empty` を返す。
- EventSystem 未存在シーンでの NullReferenceException — `EventSystem.current != null` チェックを `InputReaderService` で行い、存在しない場合は UI ブロックなしとみなす。
- オービット時のジンバルロック — ピッチ角を −89〜+89 度にクランプし、ワールド Y 軸固定のヨー回転と組み合わせることで回避。
- ドリー後のピボット距離が最小値未満になるケース — `CameraState.pivotDistance` は `minPivotDistance` 以上にクランプする。
- orthographic カメラへの FoV 操作 — `FovHandler` の冒頭で `Camera.orthographic` チェックを行い、true の場合は即時リターン（要件 8.7）。

## References

- [Class Mouse | Input System 1.14.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/api/UnityEngine.InputSystem.Mouse.html)
- [Mouse support | Input System 1.0.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.0/manual/Mouse.html)
- [Unity Manual: ScriptableObject](https://docs.unity3d.com/Manual/class-ScriptableObject.html)
- [Unity Scripting API: CameraSettings (SceneView)](https://docs.unity3d.com/ScriptReference/SceneView.CameraSettings.html)
