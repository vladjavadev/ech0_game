// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// Player settings and their menu (the "Меню" button on a phone, F2 on a computer). The game is
    /// paused while it is open. Values are kept in PlayerPrefs, so they survive an app update.
    /// The menu draws and hit-tests its own big − / + buttons instead of IMGUI sliders, which are
    /// too small for a thumb.
    /// </summary>
    public class GameSettings : MonoBehaviour
    {
        enum Row { TouchLook, MouseLook, InvertY, ArcRadius, ButtonScale, ButtonAlpha, LeftHanded }

        /// <summary>The menu is open: the game is paused and gameplay input is ignored.</summary>
        public static bool Open { get; private set; }

        public static float TouchLook { get; private set; } = 1f;
        public static float MouseLook { get; private set; } = 1f;
        public static bool InvertY { get; private set; }
        /// <summary>The arc of phone buttons: its radius around the free corner, 720p pixels.</summary>
        public static float ArcRadius { get; private set; } = Tuning.TouchArcRadius;
        public static float ButtonScale { get; private set; } = 1f;
        /// <summary>How dark the phone buttons are (their background alpha).</summary>
        public static float ButtonAlpha { get; private set; } = Tuning.TouchButtonAlpha;
        /// <summary>Left-handed: the button arc in the bottom-left corner, the joystick on the right.</summary>
        public static bool LeftHanded { get; private set; }

        static bool _loaded;
        static readonly List<Vector2> Taps = new List<Vector2>(); // GUI space, this frame
        Texture2D _white;
        GUIStyle _text, _title;

        /// <summary>Adds the menu (once) and loads the saved settings.</summary>
        public static void Create()
        {
            Load();
            new GameObject("Settings menu").AddComponent<GameSettings>();
        }

        /// <summary>A tap or click at a GUI-space point (origin top-left) while the menu is open.</summary>
        public static void AddTap(Vector2 gui) { Taps.Add(gui); }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            TouchLook = PlayerPrefs.GetFloat("ech0.touchLook", 1f);
            MouseLook = PlayerPrefs.GetFloat("ech0.mouseLook", 1f);
            InvertY = PlayerPrefs.GetInt("ech0.invertY", 0) == 1;
            ArcRadius = Mathf.Clamp(PlayerPrefs.GetFloat("ech0.arcRadius", Tuning.TouchArcRadius), 420f, 640f); // older builds allowed less
            ButtonScale = PlayerPrefs.GetFloat("ech0.buttonScale", 1f);
            ButtonAlpha = PlayerPrefs.GetFloat("ech0.buttonAlpha", Tuning.TouchButtonAlpha);
            LeftHanded = PlayerPrefs.GetInt("ech0.leftHanded", 0) == 1;
        }

        static void Save()
        {
            PlayerPrefs.SetFloat("ech0.touchLook", TouchLook);
            PlayerPrefs.SetFloat("ech0.mouseLook", MouseLook);
            PlayerPrefs.SetInt("ech0.invertY", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat("ech0.arcRadius", ArcRadius);
            PlayerPrefs.SetFloat("ech0.buttonScale", ButtonScale);
            PlayerPrefs.SetFloat("ech0.buttonAlpha", ButtonAlpha);
            PlayerPrefs.SetInt("ech0.leftHanded", LeftHanded ? 1 : 0);
            PlayerPrefs.Save();
        }

        static void ResetAll()
        {
            TouchLook = MouseLook = 1f;
            InvertY = false;
            ArcRadius = Tuning.TouchArcRadius;
            ButtonScale = 1f;
            ButtonAlpha = Tuning.TouchButtonAlpha;
            LeftHanded = false;
            Save();
        }

        static void SetOpen(bool open)
        {
            Open = open;
            Time.timeScale = open ? 0f : 1f;
            if (!open) Save();
            if (open && !GameInput.Touch)
            {
                Cursor.lockState = CursorLockMode.None; // the mouse clicks the menu; a click in the game locks it again
                Cursor.visible = true;
            }
        }

        /// <summary>The rows shown: a phone has no mouse; a computer has no on-screen buttons.</summary>
        static IEnumerable<Row> Rows()
        {
            if (GameInput.Touch)
            {
                yield return Row.TouchLook;
                yield return Row.InvertY;
                yield return Row.ArcRadius;
                yield return Row.ButtonScale;
                yield return Row.ButtonAlpha;
                yield return Row.LeftHanded;
            }
            else
            {
                yield return Row.MouseLook;
                yield return Row.InvertY;
            }
        }

        static string Label(Row row)
        {
            switch (row)
            {
                case Row.TouchLook: return "Чутливість камери";
                case Row.MouseLook: return "Чутливість миші";
                case Row.InvertY: return "Інвертувати вертикаль";
                case Row.ArcRadius: return "Вільне коло для камери";
                case Row.ButtonScale: return "Розмір кнопок";
                case Row.ButtonAlpha: return "Темність кнопок";
                default: return "Режим для лівші";
            }
        }

        static string Value(Row row)
        {
            switch (row)
            {
                case Row.TouchLook: return $"{TouchLook:0.0}×";
                case Row.MouseLook: return $"{MouseLook:0.0}×";
                case Row.InvertY: return InvertY ? "так" : "ні";
                case Row.ArcRadius: return $"{ArcRadius:0}";
                case Row.ButtonScale: return $"{ButtonScale:0.0}×";
                case Row.ButtonAlpha: return $"{ButtonAlpha * 100f:0}%";
                default: return LeftHanded ? "так" : "ні";
            }
        }

        static void Step(Row row, int dir)
        {
            switch (row)
            {
                case Row.TouchLook: TouchLook = Mathf.Clamp(Mathf.Round((TouchLook + 0.1f * dir) * 10f) / 10f, 0.3f, 3f); break;
                case Row.MouseLook: MouseLook = Mathf.Clamp(Mathf.Round((MouseLook + 0.1f * dir) * 10f) / 10f, 0.3f, 3f); break;
                case Row.InvertY: InvertY = !InvertY; break;
                case Row.ArcRadius: ArcRadius = Mathf.Clamp(ArcRadius + 20f * dir, 420f, 640f); break;
                case Row.ButtonScale: ButtonScale = Mathf.Clamp(Mathf.Round((ButtonScale + 0.1f * dir) * 10f) / 10f, 0.7f, 1.5f); break;
                case Row.ButtonAlpha: ButtonAlpha = Mathf.Clamp(Mathf.Round((ButtonAlpha + 0.1f * dir) * 10f) / 10f, 0.1f, 0.9f); break;
                default: LeftHanded = !LeftHanded; break;
            }
        }

        static float U => Mathf.Min(Screen.width, Screen.height) / 720f;

        // Layout, GUI space (origin top-left): the panel, then one rect per row's − and + and the bottom buttons.
        static Rect Panel(int rows)
        {
            float u = U, w = 760f * u, h = (110f + rows * 76f + 115f) * u;
            return new Rect((Screen.width - w) / 2f, Mathf.Max(10f * u, (Screen.height - h) / 2f), w, h);
        }

        static Rect RowRect(Rect panel, int i) { float u = U; return new Rect(panel.x + 30f * u, panel.y + (95f + i * 76f) * u, panel.width - 60f * u, 66f * u); }
        static Rect Minus(Rect row) { float u = U; return new Rect(row.xMax - 290f * u, row.y, 90f * u, row.height); }
        static Rect Plus(Rect row) { float u = U; return new Rect(row.xMax - 90f * u, row.y, 90f * u, row.height); }
        static Rect ValueRect(Rect row) { float u = U; return new Rect(row.xMax - 200f * u, row.y, 110f * u, row.height); }
        static Rect ResetButton(Rect panel) { float u = U; return new Rect(panel.x + 30f * u, panel.yMax - 95f * u, 320f * u, 75f * u); }
        static Rect CloseButton(Rect panel) { float u = U; return new Rect(panel.xMax - 350f * u, panel.yMax - 95f * u, 320f * u, 75f * u); }

        void Update()
        {
            if (GameInput.SettingsPressed) { SetOpen(!Open); Taps.Clear(); return; }
            if (!Open) { Taps.Clear(); return; }
            if (GameInput.EscapePressed) { SetOpen(false); Taps.Clear(); return; }
            if (Time.timeScale != 0f) Time.timeScale = 0f; // nothing else may unpause it while the menu is open

            var mouse = GameInput.Touch ? null : Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 p = mouse.position.ReadValue();
                Taps.Add(new Vector2(p.x, Screen.height - p.y));
            }

            var rows = new List<Row>(Rows());
            Rect panel = Panel(rows.Count);
            foreach (var tap in Taps)
            {
                if (CloseButton(panel).Contains(tap)) { SetOpen(false); break; }
                if (ResetButton(panel).Contains(tap)) { ResetAll(); continue; }
                for (int i = 0; i < rows.Count; i++)
                {
                    Rect row = RowRect(panel, i);
                    bool toggle = rows[i] == Row.InvertY || rows[i] == Row.LeftHanded;
                    if (Minus(row).Contains(tap) || (toggle && ValueRect(row).Contains(tap))) Step(rows[i], -1);
                    else if (Plus(row).Contains(tap)) Step(rows[i], +1);
                }
            }
            Taps.Clear();
        }

        void OnGUI()
        {
            if (!Open) return;
            GUI.depth = -20; // above the HUD and the touch buttons
            GUI.matrix = Matrix4x4.identity;
            float u = U;
            if (_white == null)
            {
                _white = Texture2D.whiteTexture;
                _text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
                _text.normal.textColor = new Color(0.9f, 0.88f, 0.82f);
                _title = new GUIStyle(_text) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            _text.fontSize = Mathf.RoundToInt(28f * u);
            _title.fontSize = Mathf.RoundToInt(34f * u);

            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _white);
            var rows = new List<Row>(Rows());
            Rect panel = Panel(rows.Count);
            GUI.color = new Color(0.07f, 0.07f, 0.09f, 0.95f);
            GUI.DrawTexture(panel, _white);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x, panel.y + 20f * u, panel.width, 60f * u), "Налаштування (гра на паузі)", _title);

            for (int i = 0; i < rows.Count; i++)
            {
                Rect row = RowRect(panel, i);
                GUI.Label(new Rect(row.x, row.y, row.width - 300f * u, row.height), Label(rows[i]), _text);
                DrawButton(Minus(row), "−");
                DrawButton(Plus(row), "+");
                _title.fontSize = Mathf.RoundToInt(28f * u);
                GUI.Label(ValueRect(row), Value(rows[i]), _title);
            }
            _title.fontSize = Mathf.RoundToInt(28f * u);
            DrawButton(ResetButton(panel), "Скинути все");
            DrawButton(CloseButton(panel), "Закрити");
        }

        void DrawButton(Rect r, string caption)
        {
            GUI.color = new Color(1f, 0.8f, 0.4f, 0.25f);
            GUI.DrawTexture(r, _white);
            GUI.color = Color.white;
            GUI.Label(r, caption, _title);
        }
    }
}
