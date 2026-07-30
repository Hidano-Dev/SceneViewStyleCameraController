using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// Shift + ホイール入力から FoV 操作後の CameraState と fieldOfView を計算するステートレスハンドラ。
    /// Dolly-Zoom 式 (d_old × tan(FoV_old/2) = d_new × tan(FoV_new/2)) に基づき、
    /// ビューポート構図を保ったまま FoV とカメラ位置を同一フレームで更新する。
    /// pivotPoint は不変。pivotDistance は新しいカメラ〜ピボット間距離に更新される。
    /// カメラ〜ピボット距離が minPivotDistance に達した場合は距離のみクランプし、
    /// FoV は要求どおり変化させる（クランプ域では構図維持よりも FoV 操作の継続を優先する）。
    /// </summary>
    public static class FovHandler
    {
        public static (CameraState newState, float newFov) Apply(
            CameraState state,
            float currentFov,
            float scrollDelta,
            float sensitivity,
            float minPivotDistance,
            bool isOrthographic)
        {
            if (isOrthographic || sensitivity <= 0f)
                return (state, currentFov);

            float newFov = currentFov + scrollDelta * sensitivity;
            newFov = Mathf.Clamp(newFov, 1f, 179f);

            // Dolly-Zoom 式: d_new = d_old × tan(FoV_old/2) / tan(FoV_new/2)
            float tanOldHalf = Mathf.Tan(currentFov * 0.5f * Mathf.Deg2Rad);
            float tanNewHalf = Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);

            // minPivotDistance でクランプ。FoV は逆算せず要求値のまま維持する。
            // （FoV を逆算すると d × tan(FoV/2) が不変量として固定され、
            //   一度クランプすると FoV がそれ以上広がらなくなるため）
            float newPivotDistance = Mathf.Max(
                state.pivotDistance * tanOldHalf / tanNewHalf,
                minPivotDistance);

            // カメラ位置をピボット点から新しい距離に配置
            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 newPosition = state.pivotPoint - forward * newPivotDistance;

            var newState = new CameraState(newPosition, state.rotation, state.pivotPoint, newPivotDistance);
            return (newState, newFov);
        }
    }
}
