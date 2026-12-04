// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// A note lying in the world: a pale sheet with a faint glow. E reads it (the HUD shows the text);
    /// walking away or E again closes it. Key notes lie on every route; quiet notes on the secret ones.
    /// </summary>
    public class Note : MonoBehaviour
    {
        static readonly List<Note> All = new List<Note>();

        /// <summary>The note the player stands at, for the HUD prompt.</summary>
        public static Note Near { get; private set; }
        /// <summary>The note open on screen, or null.</summary>
        public static Note Reading { get; private set; }
        public static int Total => All.Count;

        public string Title { get; private set; }
        public string Text { get; private set; }
        public bool Key { get; private set; }
        bool _read;

        /// <summary>Places a note at a point (on the floor, a roof, a ledge).</summary>
        public static Note Build(Transform parent, Vector3 position, string title, string text, bool key)
        {
            var go = new GameObject("Note: " + title);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sheet = Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.02f, 0.4f),
                Mats.Unlit(new Color(0.85f, 0.82f, 0.7f)), false, go.transform, "Sheet");
            sheet.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Mats.PointLight(go.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.9f, 0.7f), 2.5f, 0.8f);
            var note = go.AddComponent<Note>();
            note.Title = title;
            note.Text = text;
            note.Key = key;
            All.Add(note);
            return note;
        }

        /// <summary>Forgets notes from an earlier play session (statics survive without a domain reload).</summary>
        public static void ResetAll()
        {
            All.Clear();
            Near = Reading = null;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            bool near = Vector3.Distance(player.transform.position, transform.position) < Tuning.UseRadius;
            if (near) Near = this;
            else
            {
                if (Near == this) Near = null;
                if (Reading == this) Reading = null;
                return;
            }

            var kb = Keyboard.current;
            if (kb == null || !kb.eKey.wasPressedThisFrame) return;
            if (Reading == this) { Reading = null; return; }
            Reading = this;
            if (!_read)
            {
                _read = true;
                Stats.NotesRead++;
                Stats.Log($"Записка прочитана ({(Key ? "ключова" : "тиха")}): {Title} — {Stats.NotesRead}/{Total}");
            }
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Near == this) Near = null;
            if (Reading == this) Reading = null;
        }
    }
}
