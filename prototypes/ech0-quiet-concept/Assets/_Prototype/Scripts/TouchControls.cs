// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// On-screen controls for a phone, in landscape. A thumb that lands on the left of the screen
    /// (not on a button) is a joystick that walks; one that lands anywhere else (not on a button)
    /// turns the camera, or moves the crack's ring while E is held. The bottom-right corner is kept
    /// free for that thumb; round buttons sit on an arc around it: sprint (a toggle that switches
    /// off when you stop walking), the Sphere, E, jump; the two end ones sit a little closer to the corner, and Q outside the arc. E moves to the left at
    /// a yellow crack, so the left thumb holds it while the right one steers the ring. Also the
    /// counters, the settings menu, restart, and upgrades 1-4 at the hearth. Where each button sits
    /// and its size come from <see cref="ButtonLayout"/> (the player can drag them in the
    /// <see cref="LayoutEditor"/>); their darkness from <see cref="GameSettings"/>. While the menu or
    /// the editor is open, touches go to them instead.
    /// Runs before every other script, so their reads see this frame's touches.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class TouchControls : MonoBehaviour
    {
        public enum Button { Fire, Jump, Sprint, Use, Invisibility, Stats, Restart, Buy1, Buy2, Buy3, Buy4, Settings }
        const int ButtonCount = 12;
        const int RoleJoystick = -1, RoleLook = -2, RoleMenu = -3;

        /// <summary>Walk direction from the joystick, x right and y forward.</summary>
        public static Vector2 Move { get; private set; }
        /// <summary>This frame's drag of the look thumb, in pixels, y up.</summary>
        public static Vector2 LookPixels { get; private set; }
        /// <summary>While the settings menu or the layout editor is open: the first finger, GUI space.</summary>
        public static Vector2 MenuPointer { get; private set; }
        /// <summary>That finger touched down this frame.</summary>
        public static bool MenuPointerBegan { get; private set; }
        /// <summary>That finger is still down.</summary>
        public static bool MenuPointerHeld { get; private set; }
        /// <summary>The sprint toggle is on.</summary>
        public static bool SprintOn { get; private set; }

        static readonly bool[] _held = new bool[ButtonCount];
        static readonly bool[] _pressed = new bool[ButtonCount];

        /// <summary>Button b went down this frame.</summary>
        public static bool Pressed(Button b) => _pressed[(int)b];
        /// <summary>Button b is held.</summary>
        public static bool Held(Button b) => _held[(int)b];

        struct Finger { public int Role; public Vector2 Start, Last; }
        readonly Dictionary<int, Finger> _fingers = new Dictionary<int, Finger>();
        readonly HashSet<int> _seen = new HashSet<int>();
        Vector2 _stickOrigin, _stickNow;
        bool _stickActive;
        GUIStyle _label;
        Texture2D _white;
        static Texture2D _circle;
        static bool _useLeft;          // E sits on the off side (at a yellow crack): the left, or the right when left-handed
        static float _useMovedTime = -100f;

        /// <summary>Adds the controls when the game runs on a phone.</summary>
        public static void CreateIfTouch()
        {
            if (GameInput.Touch) new GameObject("Touch controls").AddComponent<TouchControls>();
        }

        static float Unit => Mathf.Min(Screen.width, Screen.height) / 720f;

        /// <summary>Where button b sits on screen (GUI space: origin top-left), and whether it is shown.</summary>
        static bool Layout(Button b, out Rect r)
        {
            float u = Unit, w = Screen.width, h = Screen.height;
            var player = PlayerController.Instance;
            bool finished = player != null && player.Finished;
            bool playing = player != null && !finished;
            switch (b)
            {
                case Button.Jump: r = ButtonLayout.RectOf(ButtonLayout.Slot.Jump); return playing;
                case Button.Fire: r = ButtonLayout.RectOf(ButtonLayout.Slot.Fire); return playing;
                case Button.Use: r = ButtonLayout.RectOf(_useLeft ? ButtonLayout.Slot.UseCrack : ButtonLayout.Slot.Use); return playing;
                case Button.Sprint: r = ButtonLayout.RectOf(ButtonLayout.Slot.Sprint); return playing;
                case Button.Invisibility: r = ButtonLayout.RectOf(ButtonLayout.Slot.Invisibility); return playing && (player.InvisibilitySeconds > 0f || player.Invisible);
                case Button.Stats: r = ButtonLayout.RectOf(ButtonLayout.Slot.Stats); return player != null;
                case Button.Settings: r = ButtonLayout.RectOf(ButtonLayout.Slot.Settings); return player != null;
                case Button.Restart: r = new Rect(w / 2f - 120 * u, h - 140 * u, 240 * u, 100 * u); return finished;
                default:
                    int i = b - Button.Buy1;
                    r = new Rect(w / 2f + (i - 2) * 130 * u + 10 * u, h * 0.58f - 120 * u, 110 * u, 100 * u);
                    var hall = MetroHall.Instance;
                    return playing && player.Underground && hall != null && hall.PlayerNearHearth;
            }
        }

        /// <summary>Puts E on the left at a yellow crack; it stays where it is while held.</summary>
        static void PlaceUse()
        {
            if (_held[(int)Button.Use]) return;
            bool left = YellowCrack.Near != null || YellowCrack.Active != null;
            if (left == _useLeft) return;
            _useLeft = left;
            _useMovedTime = Time.time;
        }

        static bool IsRound(Button b) => b == Button.Fire || b == Button.Jump || b == Button.Sprint || b == Button.Use || b == Button.Invisibility;

        /// <summary>A soft white disc, for round buttons.</summary>
        public static Texture2D Circle()
        {
            if (_circle != null) return _circle;
            const int n = 128;
            _circle = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(c - d));
                }
            _circle.SetPixels(px);
            _circle.Apply();
            return _circle;
        }

        static string Caption(Button b)
        {
            switch (b)
            {
                case Button.Fire: return "Сфера";
                case Button.Jump: return "Стрибок";
                case Button.Sprint: return SprintOn ? "БІГ" : "біг";
                case Button.Invisibility: return "Q";
                case Button.Use: return "E";
                case Button.Stats: return "F1";
                case Button.Restart: return "Ще раз";
                case Button.Settings: return "Меню";
                default: return ((int)(b - Button.Buy1) + 1).ToString();
            }
        }

        void Update()
        {
            for (int i = 0; i < ButtonCount; i++) _pressed[i] = _held[i] = false;
            LookPixels = Vector2.zero;
            MenuPointerBegan = MenuPointerHeld = false;
            bool menuPointerTaken = false;
            _stickActive = false;
            _seen.Clear();

            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var t in screen.touches)
                {
                    if (!t.press.isPressed) continue;
                    int id = t.touchId.ReadValue();
                    Vector2 pos = t.position.ReadValue();
                    _seen.Add(id);
                    if (!_fingers.TryGetValue(id, out var f))
                    {
                        f = new Finger { Role = RoleFor(pos), Start = pos, Last = pos };
                        if (f.Role == RoleMenu)
                        {
                            GameSettings.AddTap(new Vector2(pos.x, Screen.height - pos.y));
                            if (!menuPointerTaken) MenuPointerBegan = true;
                        }
                        if (f.Role >= 0)
                        {
                            _pressed[f.Role] = true;
                            if (f.Role == (int)Button.Sprint) SprintOn = !SprintOn;
                        }
                    }
                    if (f.Role == RoleMenu && !menuPointerTaken)
                    {
                        menuPointerTaken = true;
                        MenuPointerHeld = true;
                        MenuPointer = new Vector2(pos.x, Screen.height - pos.y);
                    }
                    if (f.Role >= 0) _held[f.Role] = true;
                    else if (f.Role == RoleLook) LookPixels += pos - f.Last;
                    else if (!_stickActive)
                    {
                        _stickActive = true;
                        _stickOrigin = f.Start;
                        _stickNow = pos;
                    }
                    f.Last = pos;
                    _fingers[id] = f;
                }
            }
            // Forget lifted fingers.
            var gone = new List<int>();
            foreach (var id in _fingers.Keys) if (!_seen.Contains(id)) gone.Add(id);
            foreach (var id in gone) _fingers.Remove(id);

            PlaceUse();

            Vector2 stick = Vector2.zero;
            if (_stickActive)
            {
                stick = (_stickNow - _stickOrigin) / (Tuning.TouchStickRadius * Unit);
                if (stick.magnitude > 1f) stick.Normalize();
                if (stick.magnitude < Tuning.TouchStickDeadZone) stick = Vector2.zero;
            }
            Move = stick;
            if (stick == Vector2.zero) SprintOn = false; // stopping ends the run, so the toggle never surprises you
        }

        /// <summary>What a thumb landing at pos (screen space, origin bottom-left) controls.</summary>
        static int RoleFor(Vector2 pos)
        {
            Vector2 gui = new Vector2(pos.x, Screen.height - pos.y);
            if (LayoutEditor.Active) return RoleMenu;
            if (GameSettings.Open)
                return Layout(Button.Settings, out Rect menu) && Grow(menu).Contains(gui) ? (int)Button.Settings : RoleMenu;
            for (int i = 0; i < ButtonCount; i++)
                if (Layout((Button)i, out Rect r) && Grow(r).Contains(gui)) return i;
            bool stickSide = ButtonLayout.StickOnRight ? pos.x > Screen.width * 0.55f : pos.x < Screen.width * 0.45f;
            return stickSide ? RoleJoystick : RoleLook;
        }

        static Rect Grow(Rect r) { float g = 12f * Unit; return new Rect(r.x - g, r.y - g, r.width + 2 * g, r.height + 2 * g); }

        void OnGUI()
        {
            GUI.depth = -10;
            GUI.matrix = Matrix4x4.identity;
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _white = Texture2D.whiteTexture;
            }
            _label.fontSize = Mathf.RoundToInt(26 * Unit);
            for (int i = 0; i < ButtonCount; i++)
            {
                if (!Layout((Button)i, out Rect r)) continue;
                bool lit = _held[i] || (i == (int)Button.Sprint && SprintOn)
                           || (i == (int)Button.Use && Time.time - _useMovedTime < 0.6f); // E just moved: show where
                GUI.color = lit ? new Color(1f, 0.8f, 0.4f, 0.45f) : new Color(0f, 0f, 0f, GameSettings.ButtonAlpha);
                GUI.DrawTexture(r, IsRound((Button)i) ? Circle() : _white);
                GUI.color = new Color(1f, 0.9f, 0.7f, 0.8f);
                GUI.Label(r, Caption((Button)i), _label);
            }
            if (_stickActive)
            {
                float u = Unit, rad = Tuning.TouchStickRadius * u;
                Vector2 o = new Vector2(_stickOrigin.x, Screen.height - _stickOrigin.y);
                Vector2 k = o + new Vector2(Move.x, -Move.y) * rad;
                GUI.color = new Color(1f, 1f, 1f, 0.12f);
                GUI.DrawTexture(new Rect(o.x - rad, o.y - rad, rad * 2, rad * 2), _white);
                GUI.color = new Color(1f, 0.85f, 0.5f, 0.5f);
                GUI.DrawTexture(new Rect(k.x - 30 * u, k.y - 30 * u, 60 * u, 60 * u), _white);
            }
            GUI.color = Color.white;
        }
    }
}
