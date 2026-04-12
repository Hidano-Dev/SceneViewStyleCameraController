using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// 右ボタン保持中の WASDQE キー入力からフライスルー後の CameraState を計算するステートレスハンドラ。
    /// position と pivotPoint を同量移動させ、pivotDistance は不変。
    /// </summary>
    public static class FlyThroughHandler
    {
        public static CameraState Apply(
            CameraState state,
            InputFrame frame,
            float moveSensitivity,
            float boostMultiplier,
            float minPivotDistance)
        {
            if (moveSensitivity <= 0f)
                return state;

            if (!frame.isRightButtonHeld)
                return state;

            // カメラローカル軸
            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 right = state.rotation * Vector3.right;

            // 移動方向の算出
            Vector3 direction = Vector3.zero;

            if (frame.isWHeld) direction += forward;
            if (frame.isSHeld) direction -= forward;
            if (frame.isDHeld) direction += right;
            if (frame.isAHeld) direction -= right;
            if (frame.isEHeld) direction += Vector3.up;
            if (frame.isQHeld) direction -= Vector3.up;

            if (direction == Vector3.zero)
                return state;

            direction.Normalize();

            // 速度算出: sensitivity × boost(Shift) × deltaTime
            float speed = moveSensitivity;
            if (frame.isShiftHeld)
                speed *= boostMultiplier;

            Vector3 movement = direction * speed * frame.unscaledDeltaTime;

            return new CameraState(
                state.position + movement,
                state.rotation,
                state.pivotPoint + movement,
                state.pivotDistance);
        }
    }
}
