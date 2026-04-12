using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// 右ドラッグ（Alt なし）入力からルックアラウンド後の CameraState を計算するステートレスハンドラ。
    /// カメラ位置を固定したままヨー・ピッチ回転を適用し、ピボット点を新しい前方向に再配置する。
    /// </summary>
    public static class LookAroundHandler
    {
        private const float MinPitch = -89f;
        private const float MaxPitch = 89f;

        public static CameraState Apply(
            CameraState state,
            Vector2 mouseDelta,
            float sensitivity,
            float minPivotDistance)
        {
            if (sensitivity <= 0f)
                return state;

            float yawDelta = mouseDelta.x * sensitivity;
            float pitchDelta = -mouseDelta.y * sensitivity;

            // 現在のオイラー角を取得
            Vector3 currentEuler = state.rotation.eulerAngles;
            float currentPitch = currentEuler.x;
            // Unity のオイラー角を -180..180 範囲に正規化
            if (currentPitch > 180f)
                currentPitch -= 360f;

            // ピッチクランプ
            float newPitch = Mathf.Clamp(currentPitch + pitchDelta, MinPitch, MaxPitch);
            float newYaw = currentEuler.y + yawDelta;

            // 新しい回転を構築
            Quaternion newRotation = Quaternion.Euler(newPitch, newYaw, 0f);

            // カメラ位置は固定、ピボット点を新しい前方向に再配置（pivotDistance は不変）
            Vector3 newForward = newRotation * Vector3.forward;
            Vector3 newPivotPoint = state.position + newForward * state.pivotDistance;

            return new CameraState(state.position, newRotation, newPivotPoint, state.pivotDistance);
        }
    }
}
