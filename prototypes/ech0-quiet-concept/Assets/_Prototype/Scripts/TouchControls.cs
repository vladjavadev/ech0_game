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
    /// turns the camera, or moves the crack's ring while E is held. Buttons: the Sphere, jump,
    /// sprint (a toggle that switches off when you stop walking), E (held for a crack, on the left so
    /// the right thumb can steer the ring), Q, the counters, restart, and upgrades 1-4 at the hearth.
    /// Runs before every other script, so their reads see this frame's touches.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class TouchControls : MonoBehaviour
    {
        public enum Button { Fire, Jump, Sprint, Use, Invisibility, Stats, Restart, Buy1, Buy2, Buy3, Buy4 }
        const int ButtonCount = 11;
        const int RoleJoystick = -1, RoleLook = -2;

        /// <summary>Walk direction from the joystick, x right and y forward.</summary>
        public static Vector2 Move { get; private set; }
        /// <summary>This frame's drag of the look thumb, in pixels, y up.</summary>
        public static Vector2 LookPixels { get; private set; }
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
                case Button.Fire: r = new Rect(w - 210 * u, h - 230 * u, 170 * u, 170 * u); return playing;
                case Button.Jump: r = new Rect(w - 370 * u, h - 150 * u, 130 * u, 130 * u); return playing;
                case Button.Sprint: r = new Rect(w - 370 * u, h - 300 * u, 130 * u, 130 * u); return playing;
                case Button.Invisibility: r = new Rect(w - 200 * u, h - 370 * u, 120 * u, 120 * u); return playing && player.InvisibilityCharges > 0;
                case Button.Use: r = new Rect(40 * u, h - 470 * u, 140 * u, 140 * u); return playing;
                case Button.Stats: r = new Rect(w - 150 * u, 100 * u, 130 * u, 70 * u); return player != null;
                case Button.Restart: r = new Rect(w / 2f - 120 * u, h - 140 * u, 240 * u, 100 * u); return finished;
                default:
                    int i = b - Button.Buy1;
                    r = new Rect(w / 2f + (i - 2) * 130 * u + 10 * u, h * 0.58f - 120 * u, 110 * u, 100 * u);
                    var hall = MetroHall.Instance;
                    return playing && player.Underground && hall != null && hall.PlayerNearHearth;
            }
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
                default: return ((int)(b - Button.Buy1) + 1).ToString();
            }
        }

        void Update()
        {
            for (int i = 0; i < ButtonCount; i++) _pressed[i] = _held[i] = false;
            LookPixels = Vector2.zero;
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
                        if (f.Role >= 0)
                        {
                            _pressed[f.Role] = true;
                            if (f.Role == (int)Button.Sprint) SprintOn = !SprintOn;
                        }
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
            for (int i = 0; i < ButtonCount; i++)
                if (Layout((Button)i, out Rect r) && Grow(r).Contains(gui)) return i;
            return pos.x < Screen.width * 0.45f ? RoleJoystick : RoleLook;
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
                bool lit = _held[i] || (i == (int)Button.Sprint && SprintOn);
                GUI.color = lit ? new Color(1f, 0.8f, 0.4f, 0.45f) : new Color(0f, 0f, 0f, 0.35f);
                GUI.DrawTexture(r, _white);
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
