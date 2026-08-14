using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// フォーカス対象のバウンディング球（中心 + 半径）から、対象を画面中央に収める
    /// CameraState を計算するステートレスハンドラ（Scene ビューの F キー / Frame Selected 相当）。
    /// 回転は変更せず、現在の視線方向を保ったままカメラを後退位置に配置する。
    /// pivotPoint はバウンズ中心に移動し、pivotDistance はフレーミング距離に更新される。
    /// - 透視投影: 距離 = 半径 / sin(min(垂直FoV, 水平FoV) / 2)。縦横どちらでもはみ出さない距離。
    /// - 直交投影: 距離はクリップ面を考慮した安全距離（半径 × 2）。画面内への収まりは
    ///   orthographicSize 側で行う（<see cref="ComputeOrthographicSize"/>）。
    /// </summary>
    public static class FocusHandler
    {
        // バウンズがゼロサイズ（空の GameObject 等）の場合でも破綻しないための下限半径
        private const float MinBoundsRadius = 1e-3f;

        // 直交投影時のカメラ〜ピボット距離係数（フレーミング自体は orthographicSize で決まる）
        private const float OrthographicDistanceFactor = 2f;

        public static CameraState Apply(
            CameraState state,
            Vector3 boundsCenter,
            float boundsRadius,
            float verticalFovDeg,
            float aspect,
            bool isOrthographic,
            float minPivotDistance)
        {
            float radius = Mathf.Max(boundsRadius, MinBoundsRadius);

            float distance;
            if (isOrthographic)
            {
                distance = radius * OrthographicDistanceFactor;
            }
            else
            {
                float halfVertical = Mathf.Clamp(verticalFovDeg, 1f, 179f) * 0.5f * Mathf.Deg2Rad;
                float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * Mathf.Max(aspect, MinBoundsRadius));
                float halfLimiting = Mathf.Min(halfVertical, halfHorizontal);
                distance = radius / Mathf.Sin(halfLimiting);
            }

            distance = Mathf.Max(distance, minPivotDistance);

            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 newPosition = boundsCenter - forward * distance;

            return new CameraState(newPosition, state.rotation, boundsCenter, distance);
        }

        /// <summary>
        /// フォーカスアニメーション用のイージング（ease-out cubic）。
        /// 出だしが速く終端に向かって減速する、Scene ビューのフレーミングに近い曲線。
        /// </summary>
        public static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        /// <summary>
        /// 2 つの CameraState を補間する（t は 0〜1 にクランプ）。
        /// フォーカスは回転を変えないため、両端でピボットが前方軸上にあれば
        /// position / pivotPoint / pivotDistance の線形補間でも
        /// 「ピボットはカメラ前方軸上」の不変条件が補間中ずっと保たれる。
        /// </summary>
        public static CameraState Interpolate(CameraState from, CameraState to, float t)
        {
            t = Mathf.Clamp01(t);
            return new CameraState(
                Vector3.Lerp(from.position, to.position, t),
                Quaternion.Slerp(from.rotation, to.rotation, t),
                Vector3.Lerp(from.pivotPoint, to.pivotPoint, t),
                Mathf.Lerp(from.pivotDistance, to.pivotDistance, t));
        }

        /// <summary>
        /// 直交投影カメラでバウンディング球（半径）を縦横ともに収める orthographicSize を返す。
        /// orthographicSize は縦の半分の高さ。横幅は size × aspect のため、
        /// aspect &lt; 1（縦長画面）では横方向が律速になる。
        /// </summary>
        public static float ComputeOrthographicSize(float boundsRadius, float aspect)
        {
            float radius = Mathf.Max(boundsRadius, MinBoundsRadius);
            return radius * Mathf.Max(1f, 1f / Mathf.Max(aspect, MinBoundsRadius));
        }
    }
}
