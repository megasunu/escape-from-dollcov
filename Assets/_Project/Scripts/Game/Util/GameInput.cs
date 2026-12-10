using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 입력을 한곳에 모은다. 나중에 새 입력 체계나 키 재설정으로 바꿀 때 이 파일만 고치면 된다.
    /// </summary>
    public static class GameInput
    {
        static Vector3 s_LastMouse;
        static int s_LastFrame = -1;
        static Vector2 s_MouseDelta;

        public static Vector2 Move
        {
            get
            {
                float x = 0, y = 0;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public static Vector3 MousePosition => Input.mousePosition;

        /// <summary>프레임당 마우스 이동량(화면 좌표).</summary>
        public static Vector2 MouseDelta
        {
            get
            {
                if (s_LastFrame != Time.frameCount)
                {
                    var p = Input.mousePosition;
                    s_MouseDelta = s_LastFrame < 0 ? Vector2.zero : (Vector2)(p - s_LastMouse);
                    s_LastMouse = p;
                    s_LastFrame = Time.frameCount;
                }
                return s_MouseDelta;
            }
        }

        public static bool FireHeld => Input.GetMouseButton(0);
        public static bool FirePressed => Input.GetMouseButtonDown(0);
        public static bool Reload => Input.GetKeyDown(KeyCode.R);
        /// <summary>다른 종류의 탄으로 바꿔 넣기</summary>
        public static bool CycleAmmo => Input.GetKeyDown(KeyCode.T);
        public static bool Interact => Input.GetKeyDown(KeyCode.F);
        public static bool ToggleInventory => Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I);
        public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
        public static bool Walk => Input.GetKey(KeyCode.LeftControl);
        public static bool RotateLeft => Input.GetKeyDown(KeyCode.Q);
        public static bool RotateRight => Input.GetKeyDown(KeyCode.E);
        public static bool RotateDragHeld => Input.GetMouseButton(2);
        public static float Zoom => Input.mouseScrollDelta.y;
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
        public static bool Help => Input.GetKeyDown(KeyCode.F1);
        public static bool Slot1 => Input.GetKeyDown(KeyCode.Alpha1);
        public static bool Slot2 => Input.GetKeyDown(KeyCode.Alpha2);
        public static bool UseBleed => Input.GetKeyDown(KeyCode.Alpha3);
        public static bool UseSplint => Input.GetKeyDown(KeyCode.Alpha4);
        public static bool UseMedkit => Input.GetKeyDown(KeyCode.Alpha5);
        public static bool UsePainkiller => Input.GetKeyDown(KeyCode.Alpha6);
        public static bool UseSurgery => Input.GetKeyDown(KeyCode.Alpha7);
        public static bool UseFood => Input.GetKeyDown(KeyCode.Alpha8);
        public static bool CenterCamera => Input.GetKeyDown(KeyCode.Space);
        public static bool Crouch => Input.GetKeyDown(KeyCode.C);
        public static bool Throw => Input.GetKeyDown(KeyCode.G);
        public static bool ThrowSmoke => Input.GetKeyDown(KeyCode.H);
        public static bool Flashlight => Input.GetKeyDown(KeyCode.L);
        public static bool Map => Input.GetKeyDown(KeyCode.M);
    }
}
