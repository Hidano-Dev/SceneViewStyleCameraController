# Requirements Document

## Introduction

本仕様は、Unity の Game ビュー上での入力（マウス＋キーボード）により、任意の `Camera` コンポーネントに対して Unity エディタの Scene ビューと同等の視点操作を行える `SceneViewStyleCameraController` コンポーネントの要求を定義する。開発者はランタイムおよび Play モード中に Scene ビューと同等の直感的なカメラ操作（オービット・パン・ドリー・ルックアラウンド・フライスルー）を利用でき、カットシーンの確認・インゲームデバッグ・カメラ位置の微調整を効率化できる。

入力感度は操作系ごとに独立した倍率パラメータで調整可能とし、Unity バージョン間のスケール差異を吸収する。また、Scene ビューの「FoV を変えても被写体サイズを保つ」Dolly-Zoom 相当の FoV 操作も提供する。

本ドキュメントは仕様のベースラインとして確定前のレビューを前提とする。

## Boundary Context

- **In scope**:
  - Game ビュー（Play モード実行中を含むランタイム）で任意の `Camera` を操作するコンポーネントの提供
  - Unity Scene ビューに準拠した Alt 系ショートカット（オービット / パン / ドリー）のエミュレーション
  - マウス右ドラッグ＋WASDQE によるフライスルー操作
  - 各操作系（オービット / パン / ドリー / ルックアラウンド / フライ移動 / FoV）に対する感度倍率設定
  - ビューポート構図を保ったまま FoV を変更する操作（カメラをビュー方向に前後させて画角差を補正）
- **Out of scope**:
  - エディタ拡張としての Scene ビュー機能の改変
  - 複数カメラの同時制御、カメラスタック / Cinemachine との統合
  - 物理衝突を考慮したカメラのコリジョン回避
  - ゲームパッド・タッチ・XR デバイス対応（将来拡張として残置）
  - 操作内容の録画・リプレイ
  - Scene ビュー「F キーで選択オブジェクトにフレーミング」相当の機能
- **Adjacent expectations**:
  - 対象 `Camera` の `transform` と `fieldOfView` を直接書き換えるため、他のカメラ制御スクリプトと同時使用する場合は利用側で競合を調整すること
  - 入力取得は Unity の新 Input System（`com.unity.inputsystem`）のみを前提とし、旧 `UnityEngine.Input` は使用しない。Assembly Definition（`.asmdef`）で `com.unity.inputsystem` への依存を明示する
  - ピボット距離はカメラとピボット間の距離を単一スカラー値として管理し、マウスホイールのドリー操作および FoV 操作のみがこの値を変更する（Alt＋右ドラッグのドリーはピボット点ごと移動するため距離を変えない。Unity Scene ビューの実挙動に準拠）

## Requirements

### Requirement 1: 操作対象カメラの割り当てと有効化

**Objective:** As a Unity 開発者, I want Game ビューで操作したい任意の `Camera` をコンポーネントに割り当てて有効化できる, so that 目的のカメラに限定して Scene ビュー風の操作を行える

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall インスペクタ上で操作対象となる `Camera` への参照フィールドを公開する
2. When コンポーネントが有効化され、かつ対象カメラ参照が割り当て済みである, the SceneViewStyleCameraController shall 次フレーム以降の入力処理を開始する
3. If 対象カメラ参照が未割り当てのまま有効化される, the SceneViewStyleCameraController shall 入力処理を行わず、`Debug.LogWarning` をコンポーネントの有効化ごとに 1 回だけ出力する
4. When コンポーネントが無効化または破棄される, the SceneViewStyleCameraController shall 入力処理を停止し、以降のフレームで対象カメラの `transform` および `fieldOfView` への書き込みを行わない
5. The SceneViewStyleCameraController shall 対象カメラ自身の GameObject にアタッチされていない状態でも正常に動作する
6. When 実行中にカメラ参照が別の `Camera` に変更される, the SceneViewStyleCameraController shall 次フレームから新しいカメラを操作対象として切り替える

### Requirement 2: Scene ビュー準拠のオービット操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に Alt＋左ドラッグでカメラをピボット点周りに回転できる, so that 注視対象を中心に構図を決められる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall 現在のピボット点（注視点）をワールド座標で内部状態として保持する
2. When Alt キーが押下された状態でマウス左ボタンのドラッグ差分が発生する, the SceneViewStyleCameraController shall ピボット点を中心としたヨー（水平）およびピッチ（垂直）回転をカメラに適用する
3. While オービット操作中, the SceneViewStyleCameraController shall ピボット点からカメラ位置までの距離を変化させない
4. The SceneViewStyleCameraController shall ピッチ角を −89 度〜＋89 度の範囲にクランプし、ジンバルロックを回避する
5. When オービット入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 で定義するオービット感度倍率を乗じた角度差分で回転量を算出する
6. While オービット操作中, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更しない

### Requirement 3: Scene ビュー準拠のパン操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に中ボタンドラッグ（および Alt＋中ボタンドラッグ）でカメラ平面内のパンができる, so that 構図の平行位置を微調整できる

#### Acceptance Criteria

1. When マウス中ボタンのドラッグ差分が発生する, the SceneViewStyleCameraController shall カメラのローカル右軸および上軸方向へカメラ位置とピボット点を同じ量だけ平行移動する
2. When Alt キーが押下された状態でマウス中ボタンのドラッグ差分が発生する, the SceneViewStyleCameraController shall 中ボタンドラッグ単体と同一のパン挙動を行う
3. The SceneViewStyleCameraController shall パン移動量をピボット点からカメラまでの距離に比例してスケーリングし、遠景でのドラッグ操作が近景と同等の視覚的変化量をもたらすように調整する
4. When パン入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 で定義するパン感度倍率を乗じた移動量で位置更新を行う

### Requirement 4: Scene ビュー準拠のドリー（ズーム）操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に Alt＋右ドラッグおよびマウスホイールでカメラをビュー方向に前後移動できる, so that ピボット点への接近・離脱を行える

#### Acceptance Criteria

1. When Alt キーが押下された状態でマウス右ボタンのドラッグ差分が発生する, the SceneViewStyleCameraController shall マウスの水平方向差分に応じてカメラをビュー前方向へ前後移動させる
2. When Shift キーが押下されていない状態でマウスホイールのスクロール差分が発生する, the SceneViewStyleCameraController shall スクロール量に応じてカメラをビュー前方向へ前後移動させる
3. While マウスホイールによるドリー操作中, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更せず、カメラ位置のみを更新する
4. While Alt＋右ドラッグによるドリー操作中, the SceneViewStyleCameraController shall ピボット点をカメラと同一の移動ベクトルで平行移動し、ピボット距離スカラーを維持する（Unity Scene ビューの実挙動に準拠。元のピボット位置を通り越して前進し続けられる）
5. If マウスホイールによるドリー後のカメラ位置がピボット点に対して設定された最小距離を下回る, the SceneViewStyleCameraController shall カメラ位置を最小距離の位置でクランプし、それ以上の接近を行わない
6. The SceneViewStyleCameraController shall ドリー移動量をピボット点からカメラまでの距離に比例してスケーリングし、遠景でのドリー操作が近景より大きな移動量をもたらすように調整する
7. When ドリー入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 で定義するドリー感度倍率を乗じた移動量で位置更新を行う

### Requirement 5: ルックアラウンド（右ドラッグ単体）操作

**Objective:** As a Unity 開発者, I want Alt キーなしのマウス右ドラッグ単体でカメラ位置を中心にヨー／ピッチ回転できる, so that FPS 的な見回しができる

#### Acceptance Criteria

1. When Alt キーが押下されていない状態でマウス右ボタンのドラッグ差分が発生する, the SceneViewStyleCameraController shall カメラ自身の位置を中心としたヨーおよびピッチ回転をカメラに適用する
2. While ルックアラウンド操作中, the SceneViewStyleCameraController shall カメラのワールド座標位置を変化させない
3. When ルックアラウンドによる回転が適用される, the SceneViewStyleCameraController shall 回転後のビュー前方向ベクトルに基づき、内部で保持するピボット距離（スカラー値）を維持した位置にピボット点を再配置する
4. The SceneViewStyleCameraController shall ルックアラウンド時のピッチ角を −89 度〜＋89 度の範囲にクランプする
5. When ルックアラウンド入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 で定義するルックアラウンド感度倍率を乗じた角度差分で回転量を算出する

### Requirement 6: フライスルー（右ドラッグ保持＋WASDQE）操作

**Objective:** As a Unity 開発者, I want Scene ビュー同様に右ドラッグ保持中の WASDQE キーでカメラを自由移動できる, so that 空間内を歩き回るように視点を動かせる

#### Acceptance Criteria

1. While マウス右ボタンが押下されている状態で W または S キーが押下される, the SceneViewStyleCameraController shall カメラのローカル前方または後方へカメラ位置とピボット点を移動する
2. While マウス右ボタンが押下されている状態で A または D キーが押下される, the SceneViewStyleCameraController shall カメラのローカル右または左方向へカメラ位置とピボット点を移動する
3. While マウス右ボタンが押下されている状態で Q または E キーが押下される, the SceneViewStyleCameraController shall ワールド下方向または上方向へカメラ位置とピボット点を移動する
4. While マウス右ボタンが押下されており、かつ Shift キーが同時に押下されている, the SceneViewStyleCameraController shall フライスルー移動速度に設定された加速倍率を乗じた速度で移動する
5. While マウス右ボタンが押下されていない, the SceneViewStyleCameraController shall WASDQE キーによるフライスルー移動を行わない
6. When フライスルー移動量が算出される, the SceneViewStyleCameraController shall Requirement 7 で定義するフライ移動感度倍率を乗じた移動量で位置更新を行う
7. The SceneViewStyleCameraController shall フライスルー移動を `Time.unscaledDeltaTime` に基づいてフレームレート非依存で算出する

### Requirement 7: 操作系ごとの感度倍率設定

**Objective:** As a Unity 開発者, I want 各操作系ごとに独立した感度倍率をインスペクタで設定できる, so that Unity バージョン間の入力感度差異を吸収して常に意図した操作感を得られる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall 以下の操作系それぞれに対して独立した感度倍率パラメータをインスペクタ上に公開する: オービット、パン、ドリー（右ドラッグ）、ドリー（ホイール）、ルックアラウンド、フライ移動、フライ加速、FoV 変更
2. The SceneViewStyleCameraController shall 各感度倍率の初期値を Unity Scene ビューの操作感に近い値としてパラメータ化して提供し、初期値の妥当性を「Scene ビュー上の同一操作量と比較して ±20% 以内の視覚的変化量」を検証基準とする
3. When インスペクタ上で感度倍率値が変更される, the SceneViewStyleCameraController shall 変更値を次フレーム以降の入力処理に即時反映する
4. If 感度倍率値が 0 以下に設定される, the SceneViewStyleCameraController shall 当該操作系の入力を無効化し、負値による動作方向の反転は行わない
5. The SceneViewStyleCameraController shall 全感度倍率パラメータをまとめて `ScriptableObject` アセットとしてインスペクタから参照・適用できる手段を提供する（ランタイム中のプロファイル動的切り替えはサポートしない）

### Requirement 8: ビューポート構図を保つ FoV 操作

**Objective:** As a Unity 開発者, I want ビューポート上の被写体サイズを保ったまま FoV を変更できる, so that 構図を崩さずに遠近感だけを調整できる

#### Acceptance Criteria

1. The SceneViewStyleCameraController shall Shift キーが押下された状態でのマウスホイールスクロールを FoV 変更入力として受け付ける
2. When FoV 変更入力の差分が発生する, the SceneViewStyleCameraController shall `d_old × tan(FoV_old / 2) = d_new × tan(FoV_new / 2)` の関係を満たす新しい FoV 値とカメラ位置を同一フレームで適用する
3. While FoV 操作中, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更しない
4. The SceneViewStyleCameraController shall FoV を Unity の `Camera.fieldOfView` が許容する範囲（1 度〜179 度）内にクランプする
5. If 構図保持計算の結果としてカメラ位置がピボット点から設定された最小距離を下回る, the SceneViewStyleCameraController shall カメラ位置を最小距離でクランプし、それ以上の FoV 変化による前進を行わない
6. When FoV 変更入力の差分が発生する, the SceneViewStyleCameraController shall Requirement 7 で定義する FoV 感度倍率を乗じた変化量で FoV を更新する
7. If 操作対象カメラの `orthographic` プロパティが `true` である, the SceneViewStyleCameraController shall FoV 操作を無効化する

### Requirement 9: 入力受付条件と他入力との共存

**Objective:** As a Unity 開発者, I want ゲームの他 UI・入力と競合しない形でカメラ操作を受け付けさせたい, so that 既存ゲーム入力を破壊せずに本機能を導入できる

#### Acceptance Criteria

1. Where アプリケーションウィンドウ（Game ビュー）がフォーカスを保持している, the SceneViewStyleCameraController shall 本仕様で定義するすべての入力処理を受け付ける
2. If アプリケーションウィンドウがフォーカスを失っている, the SceneViewStyleCameraController shall すべての入力処理を行わない
3. If ポインタが UI 要素（`EventSystem.current.IsPointerOverGameObject()` が `true`）の上にある状態で新規ドラッグ開始入力が発生する, the SceneViewStyleCameraController shall 当該ドラッグ入力の受け付けを行わない
4. While 既にドラッグ操作を受け付けている最中にポインタが UI 要素上に移動する, the SceneViewStyleCameraController shall 当該ドラッグ操作を継続し、途中での操作中断は行わない
5. The SceneViewStyleCameraController shall 本仕様の操作系に属さないキーおよびマウスボタンの入力イベントを消費しない
6. When `Time.timeScale` が 0 である, the SceneViewStyleCameraController shall `Time.unscaledDeltaTime` を使用してすべての移動・回転量を算出する

### Requirement 10: ピボット点の初期化と更新

**Objective:** As a Unity 開発者, I want 初期ピボット点が妥当な位置に自動設定され、操作に応じて正しく更新される, so that 初回操作時から Scene ビューに近い感覚でオービット・パン・FoV を行える

#### Acceptance Criteria

1. When コンポーネントが有効化され、かつ対象カメラが割り当て済みである, the SceneViewStyleCameraController shall 対象カメラのビュー前方向へ設定された初期ピボット距離だけ離れた点を初期ピボット点として設定する
2. The SceneViewStyleCameraController shall 初期ピボット距離をインスペクタから変更できる数値フィールドとして公開し、デフォルト値を持つ
3. When ルックアラウンドによってカメラが回転する, the SceneViewStyleCameraController shall ピボット点を「カメラ前方へ内部保持するピボット距離だけ離れた位置」に再配置する（ピボット距離スカラーは変更しない）
4. When パンまたはフライスルーによってカメラが平行移動する, the SceneViewStyleCameraController shall ピボット点を同一の移動ベクトルで平行移動する（ピボット距離スカラーは変更しない）
5. When マウスホイールのドリーによってカメラ位置がビュー方向に移動する, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更せず、ピボット距離スカラーを新しいカメラ〜ピボット間距離に更新する
6. When Alt＋右ドラッグのドリーによってカメラ位置がビュー方向に移動する, the SceneViewStyleCameraController shall ピボット点を同一の移動ベクトルで平行移動する（ピボット距離スカラーは変更しない）
7. When FoV 操作によってカメラ位置が前後する, the SceneViewStyleCameraController shall ピボット点のワールド座標を変更せず、ピボット距離スカラーを新しいカメラ〜ピボット間距離に更新する
8. If 初期ピボット距離として 0 以下の値が設定される, the SceneViewStyleCameraController shall 設定値を無視して直前の有効な初期ピボット距離を使用し、警告ログを出力する
