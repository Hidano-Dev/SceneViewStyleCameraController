using UnityEngine;

namespace SceneViewStyleCameraController
{
    /// <summary>
    /// 1 フレームの入力スナップショット。InputReaderService が生成し、ハンドラに渡す値型。
    /// </summary>
    public struct InputFrame
    {
        public Vector2 mouseDelta;
        public float scrollDelta;

        public bool isLeftButtonHeld;
        public bool isRightButtonHeld;
        public bool isMiddleButtonHeld;

        public bool isAltHeld;
        public bool isShiftHeld;
        public bool isCtrlHeld;

        public bool isWHeld;
        public bool isSHeld;
        public bool isAHeld;
        public bool isDHeld;
        public bool isQHeld;
        public bool isEHeld;
        public bool isRPressed;
        public bool isFPressed;

        public float unscaledDeltaTime;
        public bool isDragBlockedByUI;

        /// <summary>
        /// デバイス未接続・フォーカス喪失時のデフォルト。すべて 0 / false。
        /// </summary>
        public static InputFrame Empty => default;
    }
}
