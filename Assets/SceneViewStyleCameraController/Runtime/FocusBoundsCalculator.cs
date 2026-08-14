using UnityEngine;

namespace SceneViewStyleCameraController
{
    /// <summary>
    /// フォーカス対象 Transform の階層全体からワールド空間バウンズを算出するユーティリティ。
    /// Scene ビューの Frame Selected と同様に Renderer のバウンズを優先し、
    /// Renderer が無い場合は Collider、どちらも無い場合は Transform 位置を中心とする
    /// 単位サイズのバウンズにフォールバックする。
    /// </summary>
    internal static class FocusBoundsCalculator
    {
        internal static Bounds Calculate(Transform target)
        {
            if (TryEncapsulate(target.GetComponentsInChildren<Renderer>(), out var rendererBounds))
                return rendererBounds;

            if (TryEncapsulate(target.GetComponentsInChildren<Collider>(), out var colliderBounds))
                return colliderBounds;

            return new Bounds(target.position, Vector3.one);
        }

        private static bool TryEncapsulate(Renderer[] renderers, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            foreach (var renderer in renderers)
            {
                Encapsulate(ref bounds, ref hasBounds, renderer.bounds);
            }
            return hasBounds;
        }

        private static bool TryEncapsulate(Collider[] colliders, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            foreach (var collider in colliders)
            {
                Encapsulate(ref bounds, ref hasBounds, collider.bounds);
            }
            return hasBounds;
        }

        private static void Encapsulate(ref Bounds bounds, ref bool hasBounds, Bounds addition)
        {
            if (hasBounds)
            {
                bounds.Encapsulate(addition);
            }
            else
            {
                bounds = addition;
                hasBounds = true;
            }
        }
    }
}
