# Requirements Document

## Introduction

本仕様は、Unity の Game ビュー上での入力（マウス + キーボード）により、任意の `Camera` コンポーネントに対して Unity エディタの Scene ビューと同等の視点操作を行える `SceneViewStyleCameraController` の要求を定義する。開発者はランタイムや Play モード中に Scene ビュー同様の直感的なカメラ操作を行えるようになり、カットシーンの確認、インゲームデバッグ、カメラ位置の微調整などを効率化できる。

加えて、Unity バージョンによって入力感度・移動量のスケールが変化する既知の事象に対応するため、各操作系には独立した倍率（感度）を設定可能とする。また、Scene ビューにある「カメラを前後させて FoV を変えても構図を保つ」挙動（Dolly Zoom 相当）も FoV 操作として提供する。

本ドキュメントは素案であり、レビューおよび合意形成を経て確定する前提のものである。

## Boundary Context

- **In scope**:
  - Game ビュー（Play モード実行中を含むランタイム入力）で任意の `Camera` を操作するコンポーネントの提供
  - Unity Scene ビューに準拠した Alt 系ショートカット（オービット / パン / ドリー）のエミュレーション
  - マウス右ドラッグ + WASDQE によるフライスルー操作
  - 各操作系（オービット / パン / ドリー / ルックアラウンド / フライ移動 / FoV）に対する感度倍率設定
  - ビューポート構図を保ったまま FoV を変更する操作（カメラをビュー方向に前後させることで画角差を補正）
- **Out of scope**:
  - エディタ拡張としての Scene ビュー機能の改変
  - 複数カメラの同時制御、カメラスタック / Cinemachine との統合
  - 物理衝突を考慮したカメラのコリジョン回避
  - 入力デバイス（ゲームパッド、タッチ、XR）対応（将来拡張として残置）
  - 操作内容の録画・リプレイ
- **Adjacent expectations**:
  - 対象 `Camera` の `transform` と `fieldOfView` を直接書き換えるため、他のカメラ制御スクリプトと同時使用する場合は利用側で調整すること
  - 入力取得は Unity の新 Input System（`com.unity.inputsystem`）のみを前提とし、旧 `UnityEngine.Input` は使用しない

## Requirements

### Requirement 1: 操作対象カメラの割り当てと有効化

**Objective:** As a Unity 開発者, I want Game ビューで操作したい任意の `Camera` をコンポーネントに割り当てて有効化できる, so that 目的のカメラに限定して Scene ビュー風の操作を行える

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall インスペクタ上で操作対象となる `Camera` への参照を保持する
2. When コンポーネントが有効化され、かつ対象カメラが割り当て済みである, the SceneViewStyleCameraController shall 以降のフレームで入力処理を開始する
3. If 対象カメラが未割り当てのまま有効化される, the SceneViewStyleCameraController shall 入力処理を行わず、警告ログを一度だけ出力する
4. When コンポーネントが無効化または破棄される, the SceneViewStyleCameraController shall 入力処理を停止し、対象カメラの `transform` と `fieldOfView` への書き込みを行わない
5. The SceneViewStyleCameraController shall 対象カメラ自身にアタッチされていなくても動作するものとする

### Requirement 2: Scene ビュー準拠のオービット操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に Alt + 左ドラッグでカメラをピボット周りに回転できる, so that 注視対象を中心に構図を決められる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall 現在のピボット点（注視点）をワールド座標で保持する
2. When Alt キーが押されながらマウス左ボタンでドラッグが行われる, the SceneViewStyleCameraController shall ピボット点を中心としたヨー / ピッチ回転をカメラに適用する
3. While オービット中, the SceneViewStyleCameraController shall ピボット点からカメラまでの距離を一定に保つ
4. The SceneViewStyleCameraController shall ピッチ角をジンバルロック回避のため ±89 度以内にクランプする
5. When オービット入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 のオービット倍率を適用した角度差分で回転量を算出する

### Requirement 3: Scene ビュー準拠のパン操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に中ボタンドラッグ（および Alt + 中ボタンドラッグ）でカメラ平面内のパンができる, so that 構図位置を微調整できる

#### Acceptance Criteria

1. When マウス中ボタンでドラッグが行われる, the SceneViewStyleCameraController shall カメラのローカル右 / 上軸に沿ってカメラ位置とピボット点を同じ量だけ平行移動する
2. When Alt キーが押されながらマウス中ボタンでドラッグが行われる, the SceneViewStyleCameraController shall 中ボタンドラッグと同一のパン挙動を行う
3. The SceneViewStyleCameraController shall パンの移動量を「ピボット点からカメラまでの距離」に比例してスケーリングし、遠景でもドラッグ量に対する見え方が Scene ビューに近くなるよう調整する
4. When パン入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 のパン倍率を適用した移動量で位置更新を行う

### Requirement 4: Scene ビュー準拠のドリー（ズーム）操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に Alt + 右ドラッグおよびマウスホイールでカメラをビュー方向に前後移動できる, so that ピボットへの接近・離脱を行える

#### Acceptance Criteria

1. When Alt キーが押されながらマウス右ボタンでドラッグが行われる, the SceneViewStyleCameraController shall マウスの水平方向差分に応じてカメラをビュー前方向に前後移動させる
2. When マウスホイールがスクロールされる, the SceneViewStyleCameraController shall スクロール量に応じてカメラをビュー前方向に前後移動させる
3. While ドリー中, the SceneViewStyleCameraController shall ピボット点の位置を変更せず、カメラ位置のみを更新する
4. If カメラがピボット点に対して設定された最小距離を下回る, the SceneViewStyleCameraController shall カメラ位置を最小距離でクランプする
5. When ドリー入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 のドリー倍率を適用した移動量で位置更新を行う

### Requirement 5: ルックアラウンド（右ドラッグ）操作

**Objective:** As a Unity 開発者, I want マウス右ドラッグ単体でカメラ位置を中心にヨー / ピッチ回転できる, so that FPS 的な見回しができる

#### Acceptance Criteria

1. When Alt キーが押されずマウス右ボタンでドラッグが行われる, the SceneViewStyleCameraController shall カメラ自身の位置を中心にヨー / ピッチ回転を適用する
2. While ルックアラウンド中, the SceneViewStyleCameraController shall カメラ位置を固定し、回転後のビュー前方向ベクトルに基づいてピボット点を「従来の距離を保つ位置」に更新する
3. The SceneViewStyleCameraController shall ルックアラウンド時のピッチ角を ±89 度以内にクランプする
4. When ルックアラウンド入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 のルックアラウンド倍率を適用した角度差分で回転量を算出する

### Requirement 6: フライスルー（右ドラッグ + WASDQE）操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に右ドラッグ保持中の WASDQE でカメラを自由移動できる, so that 空間内を歩き回るように視点を動かせる

#### Acceptance Criteria

1. While マウス右ボタンが押下されている, when W / S キーが押下される, the SceneViewStyleCameraController shall カメラのローカル前方 / 後方へカメラとピボット点を移動する
2. While マウス右ボタンが押下されている, when A / D キーが押下される, the SceneViewStyleCameraController shall カメラのローカル左 / 右方向へカメラとピボット点を移動する
3. While マウス右ボタンが押下されている, when Q / E キーが押下される, the SceneViewStyleCameraController shall ワールド下 / 上方向へカメラとピボット点を移動する
4. While マウス右ボタンが押下されている, when Shift キーが同時に押下される, the SceneViewStyleCameraController shall 本 Requirement の移動速度に加速倍率（設定値）を乗じる
5. While マウス右ボタンが押下されていない, the SceneViewStyleCameraController shall 本 Requirement で定義した WASDQE 入力によるカメラ移動を行わない
6. When フライスルー移動が発生する, the SceneViewStyleCameraController shall Requirement 7 のフライ移動倍率を適用した移動量で位置更新を行う

### Requirement 7: 操作系ごとの感度倍率（Unity バージョン差異吸収）

**Objective:** As a Unity 開発者, I want 各操作系ごとに独立した感度倍率を設定できる, so that Unity バージョン間の入力感度差異を吸収して常に目的の操作感を得られる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall 以下の操作系に対して独立した倍率パラメータを保持する: オービット、パン、ドリー、ルックアラウンド、フライ移動、フライ加速、FoV 変更
2. The SceneViewStyleCameraController shall 各倍率の既定値を Scene ビューの体感に近くなる値で提供する
3. When インスペクタ上で倍率値が変更される, the SceneViewStyleCameraController shall 変更値を次フレーム以降の入力処理に反映する
4. Where 倍率値が 0 以下に設定される, the SceneViewStyleCameraController shall 当該操作系の入力を無効化する（負値による反転挙動は行わない）
5. The SceneViewStyleCameraController shall 倍率パラメータを `ScriptableObject` または同等のプリセット化可能な形式で外部保存できる手段を提供する

### Requirement 8: ビューポート構図を保つ FoV 操作

**Objective:** As a Unity 開発者, I want Scene ビュー上部の Camera メニューと同様に、ビューポート上の被写体サイズを保ったまま FoV を変更できる, so that 構図を崩さずに遠近感だけを調整できる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall FoV 変更用の入力チャネル（例: キー操作、または専用ショートカット + ホイール）を 1 系統以上提供する
2. When FoV 変更入力が発生する, the SceneViewStyleCameraController shall 現在の FoV とピボット点までの距離を `d_old * tan(FoV_old/2) = d_new * tan(FoV_new/2)` の関係で保ちつつ、新しい FoV と新しいカメラ位置を同時に適用する
3. While FoV 操作中, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更しない
4. The SceneViewStyleCameraController shall FoV を Unity の `Camera.fieldOfView` が許容する範囲内（1〜179 度）でクランプする
5. If 上記距離計算の結果、カメラがピボット点を貫通または設定最小距離を下回る, the SceneViewStyleCameraController shall 最小距離でクランプし、以降の FoV 変更は許容範囲内でのみ適用する
6. When FoV 変更入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 の FoV 倍率を適用した変化量で FoV を更新する
7. The SceneViewStyleCameraController shall 操作対象カメラが直交投影（`orthographic == true`）の場合、本 Requirement の FoV 操作を無効化する

### Requirement 9: 入力受付条件と他入力との共存

**Objective:** As a Unity 開発者, I want ゲームの他 UI / 入力と競合しない形でカメラ操作を受け付けさせたい, so that 既存のゲーム入力を壊さずに本機能を導入できる

#### Acceptance Criteria

1. Where Game ビュー（アプリケーションウィンドウ）がフォーカスされている, the SceneViewStyleCameraController shall 本仕様の入力処理を受け付ける
2. While ポインタが UI 要素（`EventSystem.current.IsPointerOverGameObject` 相当）上にある, the SceneViewStyleCameraController shall 新規のドラッグ開始入力を無視する
3. While ドラッグ開始済みの操作中にポインタが UI 上に移動する, the SceneViewStyleCameraController shall 当該操作を継続する（操作の途中切断を行わない）
4. The SceneViewStyleCameraController shall 本仕様に属さないキー / ボタン入力を消費しない
5. When `Time.timeScale` が 0 の場合でも, the SceneViewStyleCameraController shall `Time.unscaledDeltaTime` を用いて操作を成立させる

### Requirement 10: ピボット点の初期化と追従

**Objective:** As a Unity 開発者, I want 初期ピボット点が妥当な位置に設定され、必要に応じて更新される, so that 初回操作時から Scene ビューに近い感覚でオービット / パン / FoV を行える

#### Acceptance Criteria

1. When コンポーネントが初めて有効化される, the SceneViewStyleCameraController shall 対象カメラのビュー前方向に設定された初期距離だけ離れた点を初期ピボット点として設定する
2. The SceneViewStyleCameraController shall インスペクタから初期ピボット距離の既定値を変更する手段を提供する
3. When ルックアラウンドまたはフライスルーでカメラが移動 / 回転する, the SceneViewStyleCameraController shall ピボット点を「カメラ前方に従来のピボット距離を保った位置」に更新する
4. When パンまたはフライスルーでカメラが平行移動する, the SceneViewStyleCameraController shall ピボット点を同じ移動量だけ平行移動する
5. When ドリーまたは FoV 操作でカメラ位置のみが変化する, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更しない
