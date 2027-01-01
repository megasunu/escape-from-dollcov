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

        // ── 마우스 묶기 (1인칭 정조준) ──
        static bool s_Locked;
        static Vector3 s_SavedMouse, s_MouseOffset, s_OffsetMouse;
        static int s_RestoreFrame = -1, s_OffsetFrame = -1;

        /// <summary>
        /// 마우스 자리. 묶인 동안에는 묶기 전 자리를 돌려준다. 실행판은 풀릴 때 마우스가 화면 가운데로 옮겨지므로
        /// 묶기 전 자리와의 차이를 더해 주고, 마우스를 움직이는 대로 차이를 없앤다 (브라우저는 제자리로 돌아와 차이가 없다).
        /// </summary>
        public static Vector3 MousePosition
        {
            get
            {
                if (s_Locked || Time.frameCount <= s_RestoreFrame) return s_SavedMouse;
                var m = Input.mousePosition;
                if (s_RestoreFrame >= 0) { s_RestoreFrame = -1; s_MouseOffset = s_SavedMouse - m; s_OffsetMouse = m; }
                if (Cursor.visible) s_MouseOffset = Vector3.zero; // 가방·일시 정지에서는 진짜 마우스가 보인다
                if (s_MouseOffset != Vector3.zero && s_OffsetFrame != Time.frameCount)
                {
                    s_OffsetFrame = Time.frameCount;
                    s_MouseOffset = Vector3.MoveTowards(s_MouseOffset, Vector3.zero, (m - s_OffsetMouse).magnitude * 0.35f);
                    s_OffsetMouse = m;
                }
                return m + s_MouseOffset;
            }
        }

        public static void LockMouse(bool on)
        {
            if (on == s_Locked) return;
            if (on) { s_SavedMouse = MousePosition; s_Locked = true; Cursor.lockState = CursorLockMode.Locked; }
            else { s_Locked = false; Cursor.lockState = CursorLockMode.None; s_RestoreFrame = Time.frameCount + 2; }
        }

        /// <summary>시선 돌리기용 마우스 이동량 (묶여 있어도 들어온다). 한 프레임에 수백 화소씩 튄 값은 브라우저가 잘못 보낸 것이라 버린다.</summary>
        public static Vector2 LookDelta
        {
            get
            {
                var d = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
                return d.sqrMagnitude > 40f * 40f ? Vector2.zero : d;
            }
        }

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

        public static bool FireHeld => Input.GetMouseButton(0) && !MouseOnMap;
        public static bool FirePressed => Input.GetMouseButtonDown(0) && !MouseOnMap;
        public static bool RotateDragHeld => Input.GetMouseButton(2) && !MouseOnMap;
        /// <summary>우클릭을 누르고 있음 (투척 조준).</summary>
        public static bool AimHeld => Input.GetMouseButton(1) && !MouseOnMap;
        /// <summary>출격 지도를 펼쳐 놓았는지 (휠이 카메라 대신 지도를 확대한다).</summary>
        public static bool MapShown;

        /// <summary>마우스가 펼친 지도 위에 있는지 묻는 함수 (지도 화면이 넣는다).</summary>
        public static System.Func<bool> MapHit;
        static bool s_OnMap;
        static int s_OnMapFrame = -1;

        /// <summary>
        /// 지금 마우스 단추가 지도의 것인지. 지도 위에서 누르면 뗄 때까지 총·정조준·카메라로 가지 않고,
        /// 지도 밖에서 누른 채 들어오거나 정조준으로 마우스가 묶여 있으면 지도가 가로채지 않는다.
        /// </summary>
        public static bool MouseOnMap
        {
            get
            {
                if (s_OnMapFrame == Time.frameCount) return s_OnMap;
                s_OnMapFrame = Time.frameCount;
                int held = 0, pressed = 0;
                for (int b = 0; b < 3; b++) { if (Input.GetMouseButton(b)) held++; if (Input.GetMouseButtonDown(b)) pressed++; }
                if (held == pressed) s_OnMap = MapShown && !s_Locked && MapHit != null && MapHit();
                return s_OnMap;
            }
        }

        /// <summary>지도 화면이 쓰는 마우스 단추 (0 왼쪽, 1 오른쪽).</summary>
        public static bool MapPressed(int button) => MouseOnMap && Input.GetMouseButtonDown(button);
        public static bool MapHeld(int button) => MouseOnMap && Input.GetMouseButton(button);
        /// <summary>카메라 확대. 투척 키를 누르고 있거나 지도를 펼친 동안은 0.</summary>
        public static float Zoom => ThrowHeld || MapShown ? 0f : Input.mouseScrollDelta.y;
        public static float Scroll => Input.mouseScrollDelta.y;
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
        public static bool Help => Input.GetKeyDown(KeyCode.F1);

        public static bool Reload => Down(Action.Reload);
        public static bool CycleAmmo => Down(Action.CycleAmmo);
        public static bool Interact => Down(Action.Interact);
        public static bool ToggleInventory => Down(Action.Inventory) || (Input.GetKeyDown(KeyCode.Tab) && System.Array.IndexOf(Keys, KeyCode.Tab) < 0);
        public static bool Sprint => Held(Action.Sprint);
        public static bool Walk => Held(Action.Walk);
        public static bool RotateLeft => Down(Action.RotateLeft);
        public static bool RotateRight => Down(Action.RotateRight);
        public static bool Slot1 => Down(Action.Slot1);
        public static bool Slot2 => Down(Action.Slot2);
        public static bool Slot3 => Down(Action.Slot3);
        /// <summary>근접 공격 키 (눌렀음).</summary>
        public static bool MeleeAttack => Down(Action.Melee);
        public static bool UseBleed => Down(Action.UseBleed);
        public static bool UseSplint => Down(Action.UseSplint);
        public static bool UseMedkit => Down(Action.UseMedkit);
        public static bool UsePainkiller => Down(Action.UsePainkiller);
        public static bool UseSurgery => Down(Action.UseSurgery);
        public static bool UseFood => Down(Action.UseFood);
        public static bool CenterCamera => Down(Action.CenterCamera);
        public static bool Crouch => Down(Action.Crouch);
        public static bool ThrowHeld => Held(Action.Throw);
        public static bool ThrowReleased => Input.GetKeyUp(Keys[(int)Action.Throw]);
        public static bool Flashlight => Down(Action.Flashlight);
        public static bool Underbarrel => Down(Action.Underbarrel);
        public static bool Map => Down(Action.Map);

        // ── 키 재설정 ────────────────────────────

        public enum Action
        {
            Reload, CycleAmmo, Interact, Inventory, Sprint, Walk, RotateLeft, RotateRight,
            Slot1, Slot2, Slot3, Melee, UseBleed, UseSplint, UseMedkit, UsePainkiller, UseSurgery, UseFood,
            CenterCamera, Crouch, Throw, Flashlight, Map, Underbarrel,
        }

        public static readonly string[] ActionNames =
        {
            "재장전 / 고장 손보기", "탄 종류 바꾸기", "줍기 / 상자 열기", "가방", "달리기", "천천히 걷기", "카메라 왼쪽 회전", "카메라 오른쪽 회전",
            "1번 무기 (주무기 칸)", "2번 무기 (주무기 칸)", "3번 무기 (근접 무기 칸)",
            "근접 공격 (근접 무기·총검, 또는 3번 칸의 보조무기 근접 무기로 바로)", "지혈", "부목", "구급상자", "진통제", "수술 도구", "먹기 / 마시기",
            "카메라 가운데로", "앉기", "투척물 들기 (누른 채 휠 또는 1·2·3으로 종류 고르기)", "손전등", "지도",
            "부착 무기 바꾸기 (하부 유탄발사기·산탄총)",
        };

        static readonly KeyCode[] s_Defaults =
        {
            KeyCode.R, KeyCode.T, KeyCode.F, KeyCode.I, KeyCode.LeftShift, KeyCode.LeftControl, KeyCode.Q, KeyCode.E,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.V,
            KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
            KeyCode.Space, KeyCode.C, KeyCode.G, KeyCode.L, KeyCode.M, KeyCode.B,
        };

        static KeyCode[] s_Keys;

        static KeyCode[] Keys
        {
            get
            {
                if (s_Keys == null)
                {
                    s_Keys = (KeyCode[])s_Defaults.Clone();
                    var saved = new bool[s_Keys.Length];
                    for (int i = 0; i < s_Keys.Length; i++)
                    {
                        int v = PlayerPrefs.GetInt("key_" + (Action)i, -1);
                        if (v > 0 && System.Enum.IsDefined(typeof(KeyCode), v)) { s_Keys[i] = (KeyCode)v; saved[i] = true; }
                    }
                    // 예전에 바꿔 둔 키가 새로 생긴 동작(3번 무기, 근접 공격)이나 바뀐 기본 키와 겹치면, 바꿔 둔 쪽을 남기고 기본값 쪽을 비운다
                    for (int i = 0; i < s_Keys.Length; i++)
                    {
                        if (saved[i]) continue;
                        for (int j = 0; j < s_Keys.Length; j++)
                            if (j != i && saved[j] && s_Keys[j] == s_Keys[i]) { s_Keys[i] = KeyCode.None; break; }
                    }
                }
                return s_Keys;
            }
        }

        public static KeyCode Key(Action a) => Keys[(int)a];
        static bool Down(Action a) => Input.GetKeyDown(Keys[(int)a]);
        static bool Held(Action a) => Input.GetKey(Keys[(int)a]);

        public static void Rebind(Action a, KeyCode k)
        {
            // 같은 키를 쓰던 다른 동작과 맞바꾼다
            var keys = Keys;
            for (int i = 0; i < keys.Length; i++)
                if (i != (int)a && keys[i] == k) { keys[i] = keys[(int)a]; PlayerPrefs.SetInt("key_" + (Action)i, (int)keys[i]); }
            keys[(int)a] = k;
            PlayerPrefs.SetInt("key_" + a, (int)k);
            PlayerPrefs.Save();
        }

        public static void ResetBindings()
        {
            s_Keys = (KeyCode[])s_Defaults.Clone();
            for (int i = 0; i < s_Keys.Length; i++) PlayerPrefs.DeleteKey("key_" + (Action)i);
            PlayerPrefs.Save();
        }

        /// <summary>화면에 보일 키 이름.</summary>
        public static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.LeftShift: return "왼쪽 Shift";
                case KeyCode.RightShift: return "오른쪽 Shift";
                case KeyCode.LeftControl: return "왼쪽 Ctrl";
                case KeyCode.RightControl: return "오른쪽 Ctrl";
                case KeyCode.LeftAlt: return "왼쪽 Alt";
                case KeyCode.Space: return "Space";
                case KeyCode.Tab: return "Tab";
                case KeyCode.Mouse3: return "마우스 4";
                case KeyCode.Mouse4: return "마우스 5";
                case KeyCode.None: return "없음";
            }
            string n = k.ToString();
            if (n.StartsWith("Alpha")) return n.Substring(5);
            if (n.StartsWith("Keypad")) return "숫자판 " + n.Substring(6);
            return n;
        }
    }
}
