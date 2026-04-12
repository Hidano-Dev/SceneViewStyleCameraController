using UnityEngine;

namespace SceneViewStyleCameraController
{
    /// <summary>
    /// カメラ視点状態の正規表現。全ハンドラが受け取り・返却する値型。
    /// pivotDistance は常に minPivotDistance 以上となる制約を各ハンドラおよびオーケストレータが保証する。
    /// </summary>
    public struct CameraState
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 pivotPoint;
        public float pivotDistance;

        public CameraState(Vector3 position, Quaternion rotation, Vector3 pivotPoint, float pivotDistance)
        {
            this.position = position;
            this.rotation = rotation;
            this.pivotPoint = pivotPoint;
            this.pivotDistance = pivotDistance;
        }
    }
}
