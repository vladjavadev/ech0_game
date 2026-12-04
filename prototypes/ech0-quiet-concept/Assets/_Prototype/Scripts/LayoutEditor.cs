// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Where each phone button sits and how big it is. Defaults: an arc around the free bottom-right
    /// corner. A moved button keeps its centre as a share of the screen, so a layout fits another
    /// phone too. Kept in PlayerPrefs.
    /// </summary>
    public static class ButtonLayout
    {
        /// <summary>Movable buttons. UseCrack is E's place at a yellow crack.</summary>
        public enum Slot { Fire, Jump, Sprint, Use, UseCrack, Invisibility, Stats, Settings }
        public const int SlotCount = 8;

        static readonly Vector2[] Center = new Vector2[SlotCount]; // GUI space (origin top-left), share of the screen
        static readonly float[] Scale = new float[SlotCount];
        static readonly bool[] Moved = new bool[SlotCount];
        static bool _loaded;

        /// <summary>The walking joystick is on the right half (and turning the camera on the left).</summary>
        public static bool StickOnRight { get; set; }

        static float U => Mathf.Min(Screen.width, Screen.height) / 720f;

        /// <summary>The button's size in 720p pixels before its own scale: width, height.</summary>
        static Vector2 BaseSize(Slot s)
        {
            switch (s)
            {
                case Slot.Fire: return new Vector2(Tuning.TouchFireButton, Tuning.TouchFireButton);
                case Slot.UseCrack: return new Vector2(140f, 140f);
                case Slot.Invisibility: return new Vector2(Tuning.TouchArcButton - 10f, Tuning.TouchArcButton - 10f);
                case Slot.Stats:
                case Slot.Settings: return new Vector2(130f, 70f);
                default: return new Vector2(Tuning.TouchArcButton, Tuning.TouchArcButton);
            }
        }

        /// <summary>Round on screen (the others are rectangles).</summary>
        public static bool IsRound(Slot s) => s != Slot.Stats && s != Slot.Settings;

        /// <summary>The default centre in pixels, GUI space: the arc around the bottom-right corner.</summary>
        static Vector2 DefaultCenter(Slot s)
        {
            float u = U, w = Screen.width, h = Screen.height, r = Tuning.TouchArcRadius;
            switch (s)
            {
                case Slot.Sprint: return OnArc(9f, r * Tuning.TouchArcEndFactor, s);
                case Slot.Fire: return OnArc(34f, r, s);
                case Slot.Use: return OnArc(58f, r, s);
                case Slot.Jump: return OnArc(82f, r * Tuning.TouchArcEndFactor, s);
                case Slot.Invisibility: return OnArc(46f, r + Tuning.TouchQGap, s);
                case Slot.UseCrack: return new Vector2(110f * u, h - 400f * u);
                case Slot.Stats: return new Vector2(w - 85f * u, 135f * u);
                default: return new Vector2(w - 235f * u, 135f * u); // Settings
            }
        }

        static Vector2 OnArc(float degrees, float radius, Slot s)
        {
            float u = U, w = Screen.width, h = Screen.height, size = BaseSize(s).x * u, m = 10f * u;
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Min(w - radius * u * Mathf.Cos(a), w - size / 2f - m),
                               Mathf.Min(h - radius * u * Mathf.Sin(a), h - size / 2f - m));
        }

        /// <summary>The button's rectangle on screen now (GUI space), kept inside the screen.</summary>
        public static Rect RectOf(Slot s)
        {
            Load();
            int i = (int)s;
            Vector2 size = BaseSize(s) * U * Scale[i];
            Vector2 c = Moved[i] ? new Vector2(Center[i].x * Screen.width, Center[i].y * Screen.height) : DefaultCenter(s);
            c.x = Mathf.Clamp(c.x, size.x / 2f, Screen.width - size.x / 2f);
            c.y = Mathf.Clamp(c.y, size.y / 2f, Screen.height - size.y / 2f);
            return new Rect(c.x - size.x / 2f, c.y - size.y / 2f, size.x, size.y);
        }

        /// <summary>Moves a button's centre to a point in pixels (GUI space).</summary>
        public static void MoveTo(Slot s, Vector2 pixels)
        {
            int i = (int)s;
            Moved[i] = true;
            Center[i] = new Vector2(Mathf.Clamp01(pixels.x / Screen.width), Mathf.Clamp01(pixels.y / Screen.height));
        }

        public static float ScaleOf(Slot s) { Load(); return Scale[(int)s]; }
        public static void SetScale(Slot s, float scale) { Scale[(int)s] = Mathf.Clamp(Mathf.Round(scale * 10f) / 10f, 0.6f, 1.8f); }

        /// <summary>Back to the arc, default sizes, joystick on the left.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < SlotCount; i++) { Moved[i] = false; Scale[i] = 1f; }
            StickOnRight = false;
        }

        /// <summary>A copy of the whole layout, for the editor's Cancel.</summary>
        public static string Snapshot()
        {
            Load();
            var sb = new System.Text.StringBuilder();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < SlotCount; i++)
                sb.Append(Moved[i] ? 1 : 0).Append(',').Append(Center[i].x.ToString(inv)).Append(',')
                  .Append(Center[i].y.ToString(inv)).Append(',').Append(Scale[i].ToString(inv)).Append(';');
            sb.Append(StickOnRight ? 1 : 0);
            return sb.ToString();
        }

        /// <summary>Restores a copy made by Snapshot; a broken one gives the defaults.</summary>
        public static void Restore(string data)
        {
            ResetAll();
            if (string.IsNullOrEmpty(data)) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var parts = data.Split(';');
            if (parts.Length != SlotCount + 1) return;
            for (int i = 0; i < SlotCount; i++)
            {
                var f = parts[i].Split(',');
                if (f.Length != 4) continue;
                Moved[i] = f[0] == "1";
                float.TryParse(f[1], System.Globalization.NumberStyles.Float, inv, out Center[i].x);
                float.TryParse(f[2], System.Globalization.NumberStyles.Float, inv, out Center[i].y);
                if (!float.TryParse(f[3], System.Globalization.NumberStyles.Float, inv, out Scale[i]) || Scale[i] <= 0f) Scale[i] = 1f;
            }
            StickOnRight = parts[SlotCount] == "1";
        }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            Restore(PlayerPrefs.GetString("ech0.layout", ""));
        }

        public static void Save()
        {
            PlayerPrefs.SetString("ech0.layout", Snapshot());
            PlayerPrefs.Save();
        }

        public static string Caption(Slot s)
        {
            switch (s)
            {
                case Slot.Fire: return "Сфера";
                case Slot.Jump: return "Стрибок";
                case Slot.Sprint: return "біг";
                case Slot.Use: return "E";
                case Slot.UseCrack: return "E\nрозкол";
                case Slot.Invisibility: return "Q";
                case Slot.Stats: return "F1";
                default: return "Меню";
            }
        }
    }

    /// <summary>
    /// The "Розставити кнопки" screen, opened from the settings menu on a phone (the game stays
    /// paused): drag any button with a finger, tap one to change its size with − / +, put the
    /// joystick on the left or the right, then Готово (save), Скасувати or Стандартно.
    /// </summary>
    public class LayoutEditor : MonoBehaviour
    {
        /// <summary>The editor is on screen; touches go to it.</summary>
        public static bool Active { get; private set; }

        static string _before;
        static int _selected = -1;
        static bool _dragging;
        static Vector2 _grab; // the finger's offset from the button's centre
        static int _openedFrame = -1;

        /// <summary>The frame the editor closed: the menu ignores that frame's tap (it was Готово or Скасувати).</summary>
        public static int ClosedFrame { get; private set; } = -1;

        Texture2D _white;
        GUIStyle _label, _hint;

        static float U => Mathf.Min(Screen.width, Screen.height) / 720f;

        /// <summary>Opens the editor over the paused game.</summary>
        public static void Open()
        {
            _before = ButtonLayout.Snapshot();
            _selected = -1;
            _dragging = false;
            _openedFrame = Time.frameCount; // the tap that opened it is not a tap in it
            Active = true;
        }

        static void Close(bool keep)
        {
            if (keep) ButtonLayout.Save();
            else ButtonLayout.Restore(_before);
            Active = false;
            _dragging = false;
            ClosedFrame = Time.frameCount;
        }

        // The bar of editor buttons in the middle of the screen; the selected button's − and +.
        static Rect Bar(int i)
        {
            float u = U, bw = 175f * u, bh = 70f * u, gap = 10f * u, total = 4 * bw + 3 * gap;
            return new Rect((Screen.width - total) / 2f + i * (bw + gap), Screen.height * 0.42f, bw, bh);
        }

        static string BarCaption(int i)
        {
            switch (i)
            {
                case 0: return "Готово";
                case 1: return "Скасувати";
                case 2: return "Стандартно";
                default: return ButtonLayout.StickOnRight ? "Джойстик: справа" : "Джойстик: зліва";
            }
        }

        static Rect SizeButton(Rect button, int dir)
        {
            float u = U, s = 70f * u;
            float y = button.yMax + 10f * u + s <= Screen.height ? button.yMax + 10f * u : button.y - 10f * u - s;
            float x = button.center.x + (dir < 0 ? -s - 5f * u : 5f * u);
            x = Mathf.Clamp(x, 0f, Screen.width - s);
            return new Rect(x, y, s, s);
        }

        void Update()
        {
            if (!Active || Time.frameCount == _openedFrame) return;
            Vector2 p = TouchControls.MenuPointer;

            if (TouchControls.MenuPointerBegan)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!Bar(i).Contains(p)) continue;
                    if (i == 0) Close(true);
                    else if (i == 1) Close(false);
                    else if (i == 2) { ButtonLayout.ResetAll(); _selected = -1; }
                    else ButtonLayout.StickOnRight = !ButtonLayout.StickOnRight;
                    return;
                }
                if (_selected >= 0)
                {
                    var slot = (ButtonLayout.Slot)_selected;
                    Rect r = ButtonLayout.RectOf(slot);
                    if (SizeButton(r, -1).Contains(p)) { ButtonLayout.SetScale(slot, ButtonLayout.ScaleOf(slot) - 0.1f); return; }
                    if (SizeButton(r, +1).Contains(p)) { ButtonLayout.SetScale(slot, ButtonLayout.ScaleOf(slot) + 0.1f); return; }
                }
                _selected = -1;
                for (int i = ButtonLayout.SlotCount - 1; i >= 0; i--)
                {
                    Rect r = ButtonLayout.RectOf((ButtonLayout.Slot)i);
                    if (!r.Contains(p)) continue;
                    _selected = i;
                    _dragging = true;
                    _grab = r.center - p;
                    break;
                }
            }
            else if (_dragging && TouchControls.MenuPointerHeld && _selected >= 0)
            {
                ButtonLayout.MoveTo((ButtonLayout.Slot)_selected, p + _grab);
            }
            if (!TouchControls.MenuPointerHeld) _dragging = false;
        }

        void OnGUI()
        {
            if (!Active) return;
            GUI.depth = -30;
            GUI.matrix = Matrix4x4.identity;
            float u = U;
            if (_white == null)
            {
                _white = Texture2D.whiteTexture;
                _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
                _label.normal.textColor = new Color(1f, 0.92f, 0.75f);
                _hint = new GUIStyle(_label) { fontStyle = FontStyle.Normal };
            }
            _label.fontSize = Mathf.RoundToInt(24f * u);
            _hint.fontSize = Mathf.RoundToInt(26f * u);

            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _white);

            // The joystick's half of the screen
            float half = Screen.width * 0.45f;
            Rect stick = ButtonLayout.StickOnRight ? new Rect(Screen.width - half, Screen.height * 0.5f, half, Screen.height * 0.5f)
                                                   : new Rect(0f, Screen.height * 0.5f, half, Screen.height * 0.5f);
            GUI.color = new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTexture(stick, _white);
            GUI.color = Color.white;
            GUI.Label(stick, "зона джойстика", _hint);

            GUI.Label(new Rect(0, Screen.height * 0.30f, Screen.width, 50f * u), "Перетягни кнопку пальцем. Торкнись — змінити розмір", _hint);

            for (int i = 0; i < ButtonLayout.SlotCount; i++)
            {
                var slot = (ButtonLayout.Slot)i;
                Rect r = ButtonLayout.RectOf(slot);
                GUI.color = i == _selected ? new Color(1f, 0.8f, 0.4f, 0.6f) : new Color(1f, 1f, 1f, 0.22f);
                GUI.DrawTexture(r, ButtonLayout.IsRound(slot) ? TouchControls.Circle() : _white);
                GUI.color = Color.white;
                GUI.Label(r, ButtonLayout.Caption(slot), _label);
            }

            if (_selected >= 0)
            {
                Rect r = ButtonLayout.RectOf((ButtonLayout.Slot)_selected);
                DrawButton(SizeButton(r, -1), "−");
                DrawButton(SizeButton(r, +1), "+");
            }
            for (int i = 0; i < 4; i++) DrawButton(Bar(i), BarCaption(i));
        }

        void DrawButton(Rect r, string caption)
        {
            GUI.color = new Color(0.1f, 0.09f, 0.08f, 0.95f);
            GUI.DrawTexture(r, _white);
            GUI.color = Color.white;
            GUI.Label(r, caption, _label);
        }
    }
}
