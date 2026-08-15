using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// マウスホイールまたは Alt + 右ドラッグ入力からドリー後の CameraState を計算するステートレスハンドラ。
    /// 移動量はいずれも dollyAmount * sensitivity * pivotDistance で、ピボット距離に比例して速度が変わる
    /// （遠景ほど速く、近景ほど遅い。Unity Scene ビューの実挙動に準拠）。
    /// ApplyScroll（ホイール用）・ApplyDrag（Alt + 右ドラッグ用）とも挙動は同一で、
    /// pivotPoint は不変。カメラのみ前後移動し、pivotDistance を更新する
    /// （minPivotDistance でクランプ。感度設定を分けるため入口のみ分離している）。
    /// </summary>
    public static class DollyHandler
    {
        public static CameraState ApplyScroll(
            CameraState state,
            float dollyAmount,
            float sensitivity,
            float minPivotDistance)
        {
            return Apply(state, dollyAmount, sensitivity, minPivotDistance);
        }

        public static CameraState ApplyDrag(
            CameraState state,
            float dollyAmount,
            float sensitivity,
            float minPivotDistance)
        {
            return Apply(state, dollyAmount, sensitivity, minPivotDistance);
        }

        private static CameraState Apply(
            CameraState state,
            float dollyAmount,
            float sensitivity,
            float minPivotDistance)
        {
            if (sensitivity <= 0f)
                return state;

            float moveAmount = dollyAmount * sensitivity * state.pivotDistance;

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
