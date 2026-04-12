using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// Alt + 右ドラッグまたはマウスホイール入力からドリー後の CameraState を計算するステートレスハンドラ。
    /// カメラ位置をビュー前方向に移動させ、pivotDistance を更新する。pivotPoint は不変。
    /// </summary>
    public static class DollyHandler
    {
        public static CameraState Apply(
            CameraState state,
            float dollyAmount,
            float sensitivity,
            float minPivotDistance)
        {
            if (sensitivity <= 0f)
                return state;

            float moveAmount = dollyAmount * sensitivity;

            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 newPosition = state.position + forward * moveAmount;

            float newPivotDistance = Vector3.Distance(state.pivotPoint, newPosition);

            // ドリー方向によっては pivotPoint を通り越す可能性があるため、
            // pivotPoint からカメラへのベクトルが反転していないかチェックし、
            // minPivotDistance でクランプする
            Vector3 pivotToCamera = newPosition - state.pivotPoint;
            Vector3 originalPivotToCamera = state.position - state.pivotPoint;

            // カメラがピボット点を通り越した（内積が負 = 方向が反転）場合もクランプ
            if (Vector3.Dot(pivotToCamera, originalPivotToCamera) < 0f || newPivotDistance < minPivotDistance)
            {
                newPivotDistance = minPivotDistance;
                newPosition = state.pivotPoint - forward * minPivotDistance;
            }

            return new CameraState(newPosition, state.rotation, state.pivotPoint, newPivotDistance);
        }
    }
}
