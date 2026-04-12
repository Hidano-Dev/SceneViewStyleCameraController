# 実装計画

## タスク一覧

- [ ] 1. プロジェクト基盤：Assembly Definition と値型の定義
- [ ] 1.1 Assembly Definition ファイルを作成し、`com.unity.inputsystem` への依存を宣言する
  - `Assets/SceneViewStyleCameraController/Runtime/` ディレクトリに `.asmdef` を配置する
  - `com.unity.inputsystem` を `references` に追加し、`Unity.InputSystem` が解決できることをコンパイルで確認する
  - テスト用 `.asmdef`（`SceneViewStyleCameraController.Tests`）も作成し、Runtime asmdef を参照する
  - コンパイルエラーなしでプロジェクトがビルドされること
  - _Requirements: 9.5_

- [ ] 1.2 `CameraState` 値型を実装する
  - `position`（Vector3）、`rotation`（Quaternion）、`pivotPoint`（Vector3）、`pivotDistance`（float）の 4 フィールドを持つ `struct` を定義する
  - `pivotDistance` は常に `minPivotDistance` 以上となる制約をコメントで明記する
  - 全フィールドを初期化するコンストラクタを提供する
  - `CameraState` のインスタンスをハンドラに渡して新インスタンスが返せること（値型コピーの動作確認）
  - _Requirements: 2.1, 4.4, 5.3, 8.5, 10.1, 10.2_

- [ ] 1.3 `InputFrame` 値型を実装する
  - `mouseDelta`、`scrollDelta`、各ボタン・キーの `bool` フィールド、`unscaledDeltaTime`、`isDragBlockedByUI` を定義する
  - `static InputFrame Empty` を定義し、すべてデフォルト値（0 / false）で初期化する
  - `InputFrame.Empty` が返されたとき、ハンドラが操作なしとして処理できること
  - _Requirements: 6.7, 9.1, 9.2_

- [ ] 2. `SensitivitySettings` ScriptableObject の実装
  - `[CreateAssetMenu]` 属性を付与し、プロジェクトから「SceneViewCamera/SensitivitySettings」でアセット作成できるようにする
  - 8 操作系（オービット・パン・ドリー右ドラッグ・ドリーホイール・ルックアラウンド・フライ移動・フライ加速倍率・FoV）の感度倍率フィールドを `[SerializeField]` で定義する
  - 各フィールドに Scene ビュー準拠の初期値（orbitSensitivity=0.3f、panSensitivity=0.001f 等）を設定する
  - `OnValidate()` で負値を 0 にクランプし、インスペクタ上で負値を入力しても 0 に戻ること
  - アセット作成後にインスペクタで全フィールドが表示され、初期値が設定されていること
  - _Requirements: 7.1, 7.2, 7.3, 7.4, 7.5_

- [ ] 3. `InputReaderService` の実装
  - `Mouse.current` / `Keyboard.current` の null チェックを行い、デバイス未接続時は `InputFrame.Empty` を返す
  - `Application.isFocused` が `false` の場合は `InputFrame.Empty` を返す（フォーカス喪失時の入力停止）
  - 新規ドラッグ開始フレーム（ボタン押下瞬間かつ既存ドラッグ非実施）に `EventSystem.current?.IsPointerOverGameObject()` を評価し、`isDragBlockedByUI` を設定する
  - ドラッグ継続中は `isDragBlockedByUI` を変更しない内部フラグを持つ
  - `input.Use()` 等の入力イベント消費を一切行わない
  - `ReadFrame()` が呼ばれたとき、フォーカスあり・デバイスあり・UI オーバーラップなしの条件で当フレームの入力値を含む `InputFrame` が返ること
  - _Requirements: 9.1, 9.2, 9.3, 9.4, 9.5, 9.6_

- [ ] 4. 操作ハンドラの実装（6 クラス）
- [ ] 4.1 (P) `OrbitHandler` を実装する
  - `Apply(CameraState, Vector2 mouseDelta, float sensitivity, float minPivotDistance)` を静的メソッドとして定義する
  - `sensitivity <= 0` のとき入力なしとして元の `CameraState` をそのまま返す
  - ヨー回転をワールド Y 軸基準、ピッチ回転をカメラローカル X 軸基準で適用する
  - ピッチ角を −89〜+89 度にクランプし、ジンバルロックを回避する
  - `pivotPoint` と `pivotDistance` が変化しないこと、カメラ位置がピボット点を中心に正しく回転することをユニットテストで確認する
  - _Requirements: 2.2, 2.3, 2.4, 2.5, 2.6_
  - _Boundary: OrbitHandler_

- [ ] 4.2 (P) `PanHandler` を実装する
  - `Apply(CameraState, Vector2 mouseDelta, float sensitivity, float minPivotDistance)` を静的メソッドとして定義する
  - `sensitivity <= 0` のとき元の `CameraState` をそのまま返す
  - カメラのローカル右軸・上軸方向へ `position` と `pivotPoint` を同量移動させる
  - 移動量を `mouseDelta × sensitivity × pivotDistance` に比例させることで遠景と近景で視覚的変化量が等しくなるようにする
  - `pivotDistance` が不変で、`position` と `pivotPoint` の差分ベクトルが移動前後で等しいことをユニットテストで確認する
  - _Requirements: 3.1, 3.2, 3.3, 3.4_
  - _Boundary: PanHandler_

- [ ] 4.3 (P) `DollyHandler` を実装する
  - `Apply(CameraState, float dollyAmount, float sensitivity, float minPivotDistance)` を静的メソッドとして定義する
  - `sensitivity <= 0` のとき元の `CameraState` をそのまま返す
  - カメラ位置をビュー前方向に `dollyAmount × sensitivity` だけ移動させ、`pivotDistance` を更新する
  - ドリー後の `pivotDistance` が `minPivotDistance` を下回る場合はカメラ位置を最小距離でクランプする
  - `pivotPoint` が変化せず、`pivotDistance` が最小距離以上にクランプされることをユニットテストで確認する
  - _Requirements: 4.1, 4.2, 4.3, 4.4, 4.5_
  - _Boundary: DollyHandler_

- [ ] 4.4 (P) `LookAroundHandler` を実装する
  - `Apply(CameraState, Vector2 mouseDelta, float sensitivity, float minPivotDistance)` を静的メソッドとして定義する
  - `sensitivity <= 0` のとき元の `CameraState` をそのまま返す
  - カメラ位置を固定したままヨー・ピッチ回転を適用し、ピッチを −89〜+89 度にクランプする
  - 回転後に `pivotPoint` を `position + newForward × pivotDistance` に再配置する（`pivotDistance` スカラーは不変）
  - `position` が変化せず、`pivotPoint` が新しい前方向ベクトルの延長上に正しく配置されることをユニットテストで確認する
  - _Requirements: 5.1, 5.2, 5.3, 5.4, 5.5, 10.3_
  - _Boundary: LookAroundHandler_

- [ ] 4.5 (P) `FlyThroughHandler` を実装する
  - `Apply(CameraState, InputFrame, float moveSensitivity, float boostMultiplier, float minPivotDistance)` を静的メソッドとして定義する
  - `moveSensitivity <= 0` のとき元の `CameraState` をそのまま返す
  - W/S をカメラローカル前後、A/D をカメラローカル左右、Q/E をワールド下方向・上方向への移動として適用する
  - 移動量を `speed × frame.unscaledDeltaTime` とし、Shift 押下時は `speed × boostMultiplier` とする
  - `frame.isRightButtonHeld == false` のとき移動しないことを確認する
  - `position` と `pivotPoint` が同量移動し、`pivotDistance` が不変であることをユニットテストで確認する
  - _Requirements: 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7, 10.4_
  - _Boundary: FlyThroughHandler_

- [ ] 4.6 (P) `FovHandler` を実装する
  - `Apply(CameraState, float currentFov, float scrollDelta, float sensitivity, float minPivotDistance, bool isOrthographic)` を静的メソッドとして定義する
  - `isOrthographic == true` または `sensitivity <= 0` のとき入力を無視して元の状態をそのまま返す
  - `d_new = d_old × tan(FoV_old/2) / tan(FoV_new/2)` で新 FoV とカメラ位置を同一フレームで更新する
  - 新 FoV を 1〜179 度にクランプし、`pivotDistance` を `minPivotDistance` 以上にクランプする
  - `pivotPoint` が不変で、Dolly-Zoom 式の制約が満たされ、FoV が 1〜179 度の範囲に収まることをユニットテストで確認する
  - _Requirements: 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 10.6_
  - _Boundary: FovHandler_

- [ ] 5. `SceneViewStyleCameraController` MonoBehaviour の実装
- [ ] 5.1 インスペクタフィールドとライフサイクルの基本実装を行う
  - `targetCamera`、`sensitivityPreset`、`initialPivotDistance`（デフォルト 10f）、`minPivotDistance`（デフォルト 0.1f）、インラインフォールバック用感度フィールドを `[SerializeField]` で公開する
  - `OnEnable` で `targetCamera` 未割り当てを検出し `Debug.LogWarning` を 1 回だけ出力してアーリーリターンする
  - `OnEnable` で `targetCamera` が割り当て済みの場合、カメラの現在 Transform から初期 `CameraState` を構築し、ピボット点を「カメラ前方 × `initialPivotDistance`」の位置に設定する
  - `OnValidate` で `initialPivotDistance <= 0` を検出したら警告ログを出力して直前の有効値に戻す
  - `OnDisable` で入力処理フラグをリセットし、以降の `Update` でカメラへの書き込みを行わないようにする
  - コンポーネントが別 GameObject にアタッチされた状態でも `targetCamera` 参照が動作すること
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 10.1, 10.2, 10.6_

- [ ] 5.2 `Update` ループでの入力振り分けとカメラ書き込みを実装する
  - `Update` 冒頭で `targetCamera` の null チェックを行い、null または変更されていれば状態を更新してスキップ or 切り替え処理を行う
  - `InputReaderService.ReadFrame()` を呼び出し、`isDragBlockedByUI` かつ新規ドラッグ開始フレームのとき当操作をスキップする
  - 入力条件に応じて該当ハンドラを呼び出し（Alt+左ドラッグ→Orbit、中ドラッグ→Pan、Alt+右ドラッグまたはShiftなしホイール→Dolly、右ドラッグAltなし→LookAround、右ボタン保持+WASDQE→FlyThrough、Shift+ホイール→Fov）`CameraState` を更新する
  - `sensitivityPreset` が null のときインラインフィールド値を使用するフォールバックロジックを組み込む
  - `Update` 末尾で `targetCamera.transform.position / rotation` と `targetCamera.fieldOfView` に `CameraState` の値を書き込む
  - 実行中に `targetCamera` を別カメラに差し替えたとき、次フレームから新カメラに書き込まれること
  - _Requirements: 1.2, 1.4, 1.6, 7.3, 7.4, 7.5, 9.1, 9.2, 9.3, 9.4, 9.5, 9.6_

- [ ] 6. 統合検証：全操作系の動作確認
- [ ] 6.1 オービット・パン・ドリーの統合動作を検証する
  - Alt+左ドラッグでカメラがピボット点周りに回転し、`pivotDistance` が不変であることを確認する
  - 中ボタンドラッグおよび Alt+中ボタンドラッグで同一のパン挙動となることを確認する
  - Alt+右ドラッグおよびホイールスクロールでドリーが機能し、最小距離クランプが動作することを確認する
  - 3 操作をシーケンシャルに実行しても `CameraState` が整合した状態を保つこと
  - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 3.1, 3.2, 3.3, 3.4, 4.1, 4.2, 4.3, 4.4, 4.5_

- [ ] 6.2 ルックアラウンド・フライスルー・FoV の統合動作を検証する
  - 右ドラッグ（Alt なし）でカメラ位置固定のままヨー・ピッチ回転し、ピボット点が新前方向に再配置されることを確認する
  - 右ボタン保持中に WASDQE でフレームレート非依存のカメラ移動が機能し、Shift 加速が適用されることを確認する
  - Shift+ホイールで Dolly-Zoom 式を満たす FoV 変更とカメラ位置更新が同一フレームで行われることを確認する
  - Orthographic カメラに対して FoV 操作が無効化されることを確認する
  - _Requirements: 5.1, 5.2, 5.3, 5.4, 5.5, 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7, 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7_

- [ ] 6.3 感度倍率設定と入力共存の統合動作を検証する
  - `SensitivitySettings` アセットをコンポーネントに割り当て、各感度倍率変更が次フレームに即時反映されることを確認する
  - 感度倍率を 0 以下に設定したとき対応操作系が無効化（入力があっても動作しない）されることを確認する
  - UI 要素上でのドラッグ開始がブロックされ、既存ドラッグ中の UI 侵入では操作が継続されることを確認する
  - `Time.timeScale = 0` の状態でもフライスルー移動が `unscaledDeltaTime` ベースで動作することを確認する
  - _Requirements: 7.1, 7.2, 7.3, 7.4, 7.5, 9.1, 9.2, 9.3, 9.4, 9.5, 9.6_

- [ ] 6.4 ピボット点ライフサイクルの統合動作を検証する
  - コンポーネント有効化時にピボット点が「カメラ前方 × `initialPivotDistance`」に自動設定されることを確認する
  - `initialPivotDistance` に 0 以下を設定したとき警告ログが出力され、直前の有効値が使用されることを確認する
  - パン・フライスルー後にピボット点がカメラと同量平行移動し、ドリー・FoV 後にピボット距離スカラーが更新されることを確認する
  - _Requirements: 10.1, 10.2, 10.3, 10.4, 10.5, 10.6_

- [ ]* 7.1 各ハンドラのユニットテスト（EditMode）を拡充する
  - `OrbitHandlerTests`、`PanHandlerTests`、`DollyHandlerTests`、`LookAroundHandlerTests`、`FlyThroughHandlerTests`、`FovHandlerTests`、`CameraStateTests` の各テストクラスに境界値・エッジケースのテストメソッドを追加する
  - ピッチクランプ境界値（±89 度）、感度 0 無効化、最小距離クランプ、Dolly-Zoom 式の精度、`unscaledDeltaTime` 反映を個別にテストする
  - すべての EditMode テストがパスすること（Unity Test Runner で確認）
  - _Requirements: 2.4, 4.4, 5.4, 7.4, 8.2, 8.4, 8.5, 9.6_
