using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// Alt + 左ドラッグ入力からオービット後の CameraState を計算するステートレスハンドラ。
    /// ヨー回転はワールド Y 軸基準、ピッチ回転はカメラローカル X 軸基準で適用する。
    /// </summary>
    public static class OrbitHandler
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

            // ピボット点を中心にカメラ位置を再計算（ピボット点・ピボット距離は不変）
            Vector3 newPosition = state.pivotPoint - newRotation * Vector3.forward * state.pivotDistance;

            return new CameraState(newPosition, newRotation, state.pivotPoint, state.pivotDistance);
        }
    }
}
