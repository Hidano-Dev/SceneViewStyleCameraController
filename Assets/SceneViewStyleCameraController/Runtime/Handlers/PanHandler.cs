using UnityEngine;

namespace SceneViewStyleCameraController.Handlers
{
    /// <summary>
    /// 中ボタンドラッグ入力からパン後の CameraState を計算するステートレスハンドラ。
    /// カメラのローカル右軸・上軸方向へ position と pivotPoint を同量移動させる。
    /// 移動量は mouseDelta * sensitivity * pivotDistance に比例し、遠景と近景で視覚的変化量が等しくなる。
    /// </summary>
    public static class PanHandler
    {
        public static CameraState Apply(
            CameraState state,
            Vector2 mouseDelta,
            float sensitivity,
            float minPivotDistance)
        {
            if (sensitivity <= 0f)
                return state;

            Vector3 right = state.rotation * Vector3.right;
            Vector3 up = state.rotation * Vector3.up;

            Vector3 offset = (-mouseDelta.x * right + -mouseDelta.y * up) * sensitivity * state.pivotDistance;

            return new CameraState(
                state.position + offset,
                state.rotation,
                state.pivotPoint + offset,
                state.pivotDistance);
        }
    }
}
