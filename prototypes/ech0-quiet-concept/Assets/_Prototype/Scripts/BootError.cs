// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Shows a startup error on screen. A player build (a phone) has no console, so without this a
    /// failed district build is just a blank screen.
    /// </summary>
    public class BootError : MonoBehaviour
    {
        string _text;
        GUIStyle _style;

        /// <summary>Creates a camera if none is left and puts the exception's text on screen.</summary>
        public static void Show(System.Exception e)
        {
            if (Camera.main == null && Object.FindAnyObjectByType<Camera>() == null)
            {
                var cam = new GameObject("Error camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            var go = new GameObject("Boot error");
            go.AddComponent<BootError>()._text = "ECH0: startup failed\n\n" + e.GetType().Name + ": " + e.Message + "\n\n" + e.StackTrace;
        }

        void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = Mathf.Max(14, Screen.height / 45) };
                _style.normal.textColor = new Color(1f, 0.45f, 0.4f);
            }
            GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), _text, _style);
        }
    }
}
