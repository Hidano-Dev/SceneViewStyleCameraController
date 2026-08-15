using SceneViewStyleCameraController.Handlers;
using UnityEngine;

namespace SceneViewStyleCameraController
{
    public class SceneViewStyleCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Camera targetCamera;

        [Header("Sensitivity Preset")]
        [SerializeField] private SensitivitySettings sensitivityPreset;

        [Header("Pivot")]
        [Tooltip("初期注視点として使う Transform。未設定時はカメラ前方の点が注視点になる（距離は Initial Pivot Distance とカメラのグローバル Z 座標の絶対値の小さい方）。")]
        [SerializeField] private Transform defaultPivotTarget;
        [SerializeField] private float initialPivotDistance = 10f;
        [SerializeField] private float minPivotDistance = 0.1f;

        [Header("Focus")]
        [Tooltip("F キー押下時のフォーカス対象。エディタ再生中は Hierarchy で選択中のシーンオブジェクトが優先され、未選択時（およびビルド実行時）にこの Transform が使われる。")]
        [SerializeField] private Transform focusTarget;
        [Tooltip("フォーカス時の移動アニメーション時間（秒）。0 で即時移動。")]
        [SerializeField, Min(0f)] private float focusAnimationDuration = 0.25f;

        [Header("Inline Sensitivity")]
        [Tooltip("有効にすると Preset の有無にかかわらずインライン感度値を使用する。無効時は Preset の値を使用する（Preset 未設定時はインライン値にフォールバック）。")]
        [SerializeField] private bool inlineSensitivityEnabled;
        [SerializeField] private float orbitSensitivity = 0.3f;
        [SerializeField] private float panSensitivity = 0.001f;
        [SerializeField] private float dollyDragSensitivity = 0.005f;
        [SerializeField] private float dollyScrollSensitivity = 0.1f;
        [SerializeField] private float lookAroundSensitivity = 0.3f;
        [SerializeField] private float flyMoveSensitivity = 5.0f;
        [SerializeField] private float flyBoostMultiplier = 5.0f;
        [SerializeField] private float fovSensitivity = 2.0f;

        private CameraState _cameraState;
        private CameraState _initialCameraState;
        private float _initialFov;
        private InputReaderService _inputReader;
        private bool _isActive;
        private float _lastValidInitialPivotDistance = 10f;
        private Camera _lastTargetCamera;
        private float _currentFov;

        private bool _isFocusAnimating;
        private float _focusAnimElapsed;
        private CameraState _focusAnimStartState;
        private CameraState _focusAnimTargetState;
        private float _focusAnimStartOrthoSize;
        private float _focusAnimTargetOrthoSize;

        internal CameraState CurrentState => _cameraState;
        internal bool IsActive => _isActive;

        // インライン感度が有効なら Preset の有無にかかわらずインライン値を使用する。
        // 毎フレーム評価するため、Play モード中の Inspector 編集も即時反映される。
        private bool UseInlineSensitivity => inlineSensitivityEnabled || sensitivityPreset == null;

        internal float GetOrbitSensitivity() =>
            UseInlineSensitivity ? orbitSensitivity : sensitivityPreset.OrbitSensitivity;
        internal float GetPanSensitivity() =>
            UseInlineSensitivity ? panSensitivity : sensitivityPreset.PanSensitivity;
        internal float GetDollyDragSensitivity() =>
            UseInlineSensitivity ? dollyDragSensitivity : sensitivityPreset.DollyDragSensitivity;
        internal float GetDollyScrollSensitivity() =>
            UseInlineSensitivity ? dollyScrollSensitivity : sensitivityPreset.DollyScrollSensitivity;
        internal float GetLookAroundSensitivity() =>
            UseInlineSensitivity ? lookAroundSensitivity : sensitivityPreset.LookAroundSensitivity;
        internal float GetFlyMoveSensitivity() =>
            UseInlineSensitivity ? flyMoveSensitivity : sensitivityPreset.FlyMoveSensitivity;
        internal float GetFlyBoostMultiplier() =>
            UseInlineSensitivity ? flyBoostMultiplier : sensitivityPreset.FlyBoostMultiplier;
        internal float GetFovSensitivity() =>
            UseInlineSensitivity ? fovSensitivity : sensitivityPreset.FovSensitivity;

        internal float MinPivotDistance => minPivotDistance;

        /// <summary>
        /// F キー押下時のフォーカス対象（ビルド実行時・エディタで未選択時のフォールバック）。
        /// スクリプトから差し替え可能。
        /// </summary>
        public Transform FocusTarget
        {
            get => focusTarget;
            set => focusTarget = value;
        }

        private void OnEnable()
        {
            _isActive = false;

            if (targetCamera == null)
            {
                targetCamera = ResolveTargetCamera();
            }

            if (targetCamera == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SceneViewStyleCameraController)}] targetCamera is not assigned and no camera " +
                    "was found on this GameObject or in the scene. " +
                    "Input processing will be disabled until a camera is assigned.",
                    this);
                return;
            }

            InitializeState();
        }

        /// <summary>
        /// targetCamera 未設定時のフォールバック解決。
        /// 自身の GameObject 上の Camera を優先し、なければシーン内で depth が最大の Camera を返す。
        /// </summary>
        private Camera ResolveTargetCamera()
        {
            if (TryGetComponent<Camera>(out var ownCamera))
                return ownCamera;

            Camera highestDepthCamera = null;
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (highestDepthCamera == null || camera.depth > highestDepthCamera.depth)
                    highestDepthCamera = camera;
            }

            return highestDepthCamera;
        }

        private void OnDisable()
        {
            _isActive = false;
            _inputReader = null;
            _lastTargetCamera = null;
            _isFocusAnimating = false;
        }

        private void OnValidate()
        {
            if (initialPivotDistance <= 0f)
            {
                Debug.LogWarning(
                    $"[{nameof(SceneViewStyleCameraController)}] initialPivotDistance must be greater than 0. " +
                    $"Reverting to previous valid value ({_lastValidInitialPivotDistance}).",
                    this);
                initialPivotDistance = _lastValidInitialPivotDistance;
            }
            else
            {
                _lastValidInitialPivotDistance = initialPivotDistance;
            }
        }

        private void Update()
        {
            if (targetCamera == null)
            {
                if (_isActive)
                {
                    _isActive = false;
                    _lastTargetCamera = null;
                }
                return;
            }

            if (targetCamera != _lastTargetCamera)
            {
                InitializeState();
            }

            if (!_isActive)
                return;

            // 外部編集を検出した場合、フォーカスアニメーションは古い目標へ向かい続けないよう中断する
            if (SyncFromExternalChanges())
                CancelFocusAnimation();

            var frame = _inputReader.ReadFrame();

            // Ctrl+R → 初期状態にリセット
            if (frame.isCtrlHeld && frame.isRPressed)
            {
                CancelFocusAnimation();
                _cameraState = _initialCameraState;
                _currentFov = _initialFov;
                WriteCameraState();
                return;
            }

            bool isDragging = frame.isLeftButtonHeld || frame.isRightButtonHeld || frame.isMiddleButtonHeld;
            bool dragBlocked = frame.isDragBlockedByUI && isDragging;
            bool hasScrollInput = Mathf.Abs(frame.scrollDelta) > 0f;

            // F → フォーカス対象を画面中央にフレーミング（Scene ビューの Frame Selected 相当）
            if (frame.isFPressed && !frame.isCtrlHeld)
            {
                if (Focus(ResolveFocusTarget()))
                    return;
            }

            // フォーカスアニメーション中はドラッグ・スクロール入力で中断し（その場で停止して
            // 通常の入力処理へ移行）、入力がなければ補間を進める。Scene ビュー同様、途中で操作を奪える。
            if (_isFocusAnimating)
            {
                if ((isDragging && !dragBlocked) || hasScrollInput)
                {
                    CancelFocusAnimation();
                }
                else
                {
                    AdvanceFocusAnimation(frame.unscaledDeltaTime);
                    return;
                }
            }

            var state = _cameraState;

            if (!dragBlocked)
            {
                // Alt + left drag → Orbit
                if (frame.isAltHeld && frame.isLeftButtonHeld && !frame.isRightButtonHeld && !frame.isMiddleButtonHeld)
                {
                    state = OrbitHandler.Apply(state, frame.mouseDelta, GetOrbitSensitivity(), minPivotDistance);
                }
                // Middle drag (with or without Alt) → Pan
                else if (frame.isMiddleButtonHeld)
                {
                    state = PanHandler.Apply(state, frame.mouseDelta, GetPanSensitivity(), minPivotDistance);
                }
                // Alt + right drag → Dolly (drag-based, pivot stays fixed)
                else if (frame.isAltHeld && frame.isRightButtonHeld)
                {
                    float dollyDelta = frame.mouseDelta.x + frame.mouseDelta.y;
                    state = DollyHandler.ApplyDrag(state, dollyDelta, GetDollyDragSensitivity(), minPivotDistance);
                }
                // Right drag without Alt → LookAround + FlyThrough
                else if (frame.isRightButtonHeld && !frame.isAltHeld)
                {
                    state = LookAroundHandler.Apply(state, frame.mouseDelta, GetLookAroundSensitivity(), minPivotDistance);
                    state = FlyThroughHandler.Apply(state, frame, GetFlyMoveSensitivity(), GetFlyBoostMultiplier(), minPivotDistance);
                }
            }

            // Shift + scroll → FoV (independent of drag)
            if (frame.isShiftHeld && hasScrollInput)
            {
                var result = FovHandler.Apply(
                    state, _currentFov, frame.scrollDelta, GetFovSensitivity(),
                    minPivotDistance, targetCamera.orthographic);
                state = result.newState;
                _currentFov = result.newFov;
            }
            // Scroll without Shift → Dolly (scroll-based, moves pivot together with camera)
            else if (!frame.isShiftHeld && hasScrollInput)
            {
                state = DollyHandler.ApplyScroll(state, frame.scrollDelta, GetDollyScrollSensitivity(), minPivotDistance);
            }

            _cameraState = state;

            WriteCameraState();
        }

        /// <summary>
        /// Inspector 等の外部からカメラの Transform / FoV が編集された場合に内部状態へ取り込む。
        /// 前フレームで自分が書き込んだ値との差分で外部編集を検出する。
        /// Transform 変更時は pivotDistance を維持し、新しい前方軸上にピボットを再配置する
        /// （ハンドラ群の不変条件「ピボットはカメラ前方軸上」を保つため）。
        /// </summary>
        /// <returns>外部編集を検出して内部状態へ取り込んだ場合 true。</returns>
        internal bool SyncFromExternalChanges()
        {
            var t = targetCamera.transform;
            bool changed = false;

            if (t.position != _cameraState.position || t.rotation != _cameraState.rotation)
            {
                _cameraState = new CameraState(
                    t.position,
                    t.rotation,
                    t.position + t.rotation * Vector3.forward * _cameraState.pivotDistance,
                    _cameraState.pivotDistance);
                changed = true;
            }

            if (!Mathf.Approximately(targetCamera.fieldOfView, _currentFov))
            {
                _currentFov = targetCamera.fieldOfView;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// 指定した Transform を画面中央にフレーミングする（Scene ビューの F キー相当）。
        /// 回転は保ったまま、対象の階層全体のバウンズが収まる距離までカメラを移動し、
        /// ピボット点をバウンズ中心へ移す。Focus Animation Duration が 0 より大きい場合は
        /// イージング付きでスムーズに移動する。対象が null またはコントローラ非アクティブ時は何もしない。
        /// </summary>
        /// <returns>フォーカスを開始（即時移動時は実行）した場合 true。</returns>
        public bool Focus(Transform target) => Focus(target, instant: false);

        /// <summary>
        /// <see cref="Focus(Transform)"/> のアニメーション制御付きオーバーロード。
        /// instant に true を渡すと Focus Animation Duration の設定にかかわらず即時移動する。
        /// </summary>
        public bool Focus(Transform target, bool instant)
        {
            if (!_isActive || target == null || targetCamera == null)
                return false;

            var bounds = FocusBoundsCalculator.Calculate(target);
            float radius = bounds.extents.magnitude;

            var targetState = FocusHandler.Apply(
                _cameraState, bounds.center, radius,
                _currentFov, targetCamera.aspect, targetCamera.orthographic, minPivotDistance);
            float targetOrthoSize = targetCamera.orthographic
                ? FocusHandler.ComputeOrthographicSize(radius, targetCamera.aspect)
                : 0f;

            if (instant || focusAnimationDuration <= 0f)
            {
                CancelFocusAnimation();
                _cameraState = targetState;
                if (targetCamera.orthographic)
                    targetCamera.orthographicSize = targetOrthoSize;
                WriteCameraState();
                return true;
            }

            // アニメーション中の再フォーカスも現在の補間位置を始点に滑らかに繋がる
            _isFocusAnimating = true;
            _focusAnimElapsed = 0f;
            _focusAnimStartState = _cameraState;
            _focusAnimTargetState = targetState;
            _focusAnimStartOrthoSize = targetCamera.orthographicSize;
            _focusAnimTargetOrthoSize = targetOrthoSize;
            return true;
        }

        /// <summary>
        /// フォーカスアニメーションを deltaTime 秒ぶん進め、補間状態をカメラへ書き込む。
        /// 経過が Focus Animation Duration に達したら完了する。
        /// </summary>
        internal void AdvanceFocusAnimation(float deltaTime)
        {
            if (!_isFocusAnimating)
                return;

            _focusAnimElapsed += deltaTime;
            float t = focusAnimationDuration <= 0f
                ? 1f
                : Mathf.Clamp01(_focusAnimElapsed / focusAnimationDuration);
            float eased = FocusHandler.EaseOutCubic(t);

            _cameraState = FocusHandler.Interpolate(_focusAnimStartState, _focusAnimTargetState, eased);

            if (targetCamera.orthographic)
            {
                targetCamera.orthographicSize = Mathf.Lerp(
                    _focusAnimStartOrthoSize, _focusAnimTargetOrthoSize, eased);
            }

            if (t >= 1f)
                _isFocusAnimating = false;

            WriteCameraState();
        }

        /// <summary>フォーカスアニメーションをその場で停止する（状態は現在の補間位置のまま）。</summary>
        internal void CancelFocusAnimation()
        {
            _isFocusAnimating = false;
        }

        internal bool IsFocusAnimating => _isFocusAnimating;

        /// <summary>
        /// F キー押下時のフォーカス対象を解決する。
        /// エディタ再生中は Hierarchy の選択オブジェクト（シーン内のもの）を優先し、
        /// 未選択時およびビルド実行時は focusTarget フィールドにフォールバックする。
        /// </summary>
        private Transform ResolveFocusTarget()
        {
#if UNITY_EDITOR
            var selected = UnityEditor.Selection.activeTransform;
            if (selected != null)
                return selected;
#endif
            return focusTarget;
        }

        private void WriteCameraState()
        {
            targetCamera.transform.position = _cameraState.position;
            targetCamera.transform.rotation = _cameraState.rotation;
            targetCamera.fieldOfView = _currentFov;
        }

        private void InitializeState()
        {
            var t = targetCamera.transform;
            var position = t.position;
            var rotation = t.rotation;
            Vector3 pivotPoint;
            float pivotDistance;

            var toTarget = defaultPivotTarget != null
                ? defaultPivotTarget.position - position
                : Vector3.zero;

            if (defaultPivotTarget != null && toTarget.sqrMagnitude > 1e-8f)
            {
                // 指定された注視点を向き、その点をピボットとして初期化する。
                // ハンドラ群は「ピボットはカメラ前方軸上にある」不変条件を前提とするため、
                // 距離クランプ後もピボットは前方軸上に再配置する。
                pivotDistance = Mathf.Max(toTarget.magnitude, minPivotDistance);
                rotation = Quaternion.LookRotation(toTarget);
                pivotPoint = position + rotation * Vector3.forward * pivotDistance;
            }
            else
            {
                if (defaultPivotTarget != null)
                {
                    Debug.LogWarning(
                        $"[{nameof(SceneViewStyleCameraController)}] defaultPivotTarget is at the same position " +
                        "as the camera. Falling back to the forward-axis pivot.",
                        this);
                }

                // 未設定時はカメラ前方の点をピボットにする。
                // 距離は initialPivotDistance とカメラのグローバル Z 座標の絶対値の小さい方
                // （原点付近を注視している配置でカメラより奥にピボットが行き過ぎないようにする）。
                // Z=0 付近でゼロ距離にならないよう minPivotDistance を下限とする。
                pivotDistance = Mathf.Max(
                    Mathf.Min(initialPivotDistance, Mathf.Abs(position.z)),
                    minPivotDistance);
                pivotPoint = position + rotation * Vector3.forward * pivotDistance;
            }

            _cameraState = new CameraState(
                position,
                rotation,
                pivotPoint,
                pivotDistance
            );

            _initialCameraState = _cameraState;
            _currentFov = targetCamera.fieldOfView;
            _initialFov = _currentFov;
            _inputReader = new InputReaderService();
            _lastTargetCamera = targetCamera;
            _isFocusAnimating = false;
            _isActive = true;

            WriteCameraState();
        }
    }
}
