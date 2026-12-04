// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// One place every script reads the player's input from: the keyboard and mouse on a computer,
    /// the on-screen controls (<see cref="TouchControls"/>) on a phone. In touch mode the mouse and
    /// keyboard are ignored. While the settings menu is open every gameplay input reads as idle.
    /// </summary>
    public static class GameInput
    {
        /// <summary>The game runs on a phone: on-screen controls, a bigger HUD, no cursor lock.</summary>
        public static bool Touch => Application.isMobilePlatform;

        static Keyboard Kb => Touch ? null : Keyboard.current;
        static Mouse Ms => Touch ? null : Mouse.current;

        /// <summary>Looking around is on: always on a phone, with a locked cursor on a computer.</summary>
        public static bool Looking => !GameSettings.Open && (Touch || Cursor.lockState == CursorLockMode.Locked);

        static bool Menu => GameSettings.Open;

        /// <summary>Walk direction, x right and y forward, each -1..1.</summary>
        public static Vector2 Move
        {
            get
            {
                if (Menu) return Vector2.zero;
                if (Touch) return TouchControls.Move;
                var kb = Kb;
                if (kb == null) return Vector2.zero;
                Vector2 v = Vector2.zero;
                if (kb.wKey.isPressed) v.y += 1f;
                if (kb.sKey.isPressed) v.y -= 1f;
                if (kb.dKey.isPressed) v.x += 1f;
                if (kb.aKey.isPressed) v.x -= 1f;
                return v;
            }
        }

        /// <summary>This frame's turn in degrees: x yaw, y pitch up.</summary>
        public static Vector2 LookDegrees
        {
            get
            {
                if (Menu) return Vector2.zero;
                Vector2 d;
                if (Touch) d = TouchControls.LookPixels / Screen.height * Tuning.TouchLookDegreesPerScreen * GameSettings.TouchLook;
                else
                {
                    var ms = Ms;
                    d = ms == null ? Vector2.zero : ms.delta.ReadValue() * Tuning.MouseSensitivity * GameSettings.MouseLook;
                }
                if (GameSettings.InvertY) d.y = -d.y;
                return d;
            }
        }

        /// <summary>How far the crack's ring moves this frame, in field units.</summary>
        public static Vector2 CrackRingDelta
        {
            get
            {
                if (Menu) return Vector2.zero;
                if (Touch) return TouchControls.LookPixels / Screen.height * Tuning.CrackRingTouchSpeed;
                var ms = Ms;
                return ms == null ? Vector2.zero : ms.delta.ReadValue() * Tuning.CrackRingMouseSpeed;
            }
        }

        public static bool SprintHeld => !Menu && (Touch ? TouchControls.SprintOn : Kb != null && Kb.leftShiftKey.isPressed);
        public static bool JumpPressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Jump) : Kb != null && Kb.spaceKey.wasPressedThisFrame);
        public static bool FirePressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Fire) : Ms != null && Ms.leftButton.wasPressedThisFrame);
        public static bool UsePressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Use) : Kb != null && Kb.eKey.wasPressedThisFrame);
        public static bool UseHeld => !Menu && (Touch ? TouchControls.Held(TouchControls.Button.Use) : Kb != null && Kb.eKey.isPressed);
        public static bool InvisibilityPressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Invisibility) : Kb != null && Kb.qKey.wasPressedThisFrame);
        public static bool StatsPressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Stats) : Kb != null && Kb.f1Key.wasPressedThisFrame);
        public static bool RestartPressed => !Menu && (Touch ? TouchControls.Pressed(TouchControls.Button.Restart) : Kb != null && Kb.rKey.wasPressedThisFrame);
        /// <summary>Opens or closes the settings menu: its on-screen button, or F2. Works while it is open.</summary>
        public static bool SettingsPressed => Touch ? TouchControls.Pressed(TouchControls.Button.Settings) : Kb != null && Kb.f2Key.wasPressedThisFrame;

        /// <summary>Upgrade i (0-3) chosen at the Echo hearth: keys 1-4, or its on-screen button.</summary>
        public static bool BuyPressed(int i)
        {
            if (Menu) return false;
            if (Touch) return TouchControls.Pressed(TouchControls.Button.Buy1 + i);
            var kb = Kb;
            if (kb == null) return false;
            Key key = i == 0 ? Key.Digit1 : i == 1 ? Key.Digit2 : i == 2 ? Key.Digit3 : Key.Digit4;
            return kb[key].wasPressedThisFrame;
        }

        /// <summary>Esc frees the mouse (computer only).</summary>
        public static bool EscapePressed => Kb != null && Kb.escapeKey.wasPressedThisFrame;

        /// <summary>A click that locks the mouse back (computer only).</summary>
        public static bool ClickPressed => !Menu && Ms != null && Ms.leftButton.wasPressedThisFrame;
    }
}
