// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>Bare IMGUI HUD: health, charges, Echo, crosshair, damage flash, controls hint, finish screen.</summary>
    public class PrototypeHud : MonoBehaviour
    {
        const float HintSeconds = 12f;
        GUIStyle _style;
        GUIStyle _big;
        Texture2D _white;
        bool _showDebug;
        static float _sw, _sh; // the screen in HUD units (scaled up on a phone)
        static string _flash;
        static float _flashTime = -100f;

        /// <summary>Shows a line in the middle of the screen for a few seconds (an artifact taken).</summary>
        public static void Flash(string text)
        {
            _flash = text;
            _flashTime = Time.time;
        }

        void Update()
        {
            if (GameInput.StatsPressed) _showDebug = !_showDebug;
        }

        GUIStyle _mark;
        GUIStyle _hint;

        void DrawAlertMarks(PlayerController player, float scale)
        {
            if (player.Underground || player.Finished) return;
            var cam = player.CameraTransform.GetComponent<Camera>();
            if (cam == null) return;
            if (_mark == null) _mark = new GUIStyle(_big) { fontSize = 34, fontStyle = FontStyle.Bold };
            foreach (var c in Creature.Everyone)
            {
                if (c == null) continue;
                var state = c.AlertState;
                float aware = c.Awareness;
                if (state == Creature.Alert.Calm && aware < 0.1f) continue;
                if ((c.transform.position - player.transform.position).sqrMagnitude > Tuning.AlertMarkRange * Tuning.AlertMarkRange) continue;
                Vector3 sp = cam.WorldToScreenPoint(c.HeadPosition);
                if (sp.z <= 0f) continue;
                float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
                string glyph = state == Creature.Alert.Hunting ? "!" : "?";
                Color col = state == Creature.Alert.Hunting ? new Color(1f, 0.2f, 0.15f)
                          : state == Creature.Alert.Searching ? new Color(1f, 0.55f, 0.15f)
                          : new Color(1f, 0.9f, 0.3f, Mathf.Lerp(0.35f, 1f, aware / Tuning.SuspicionLevel));
                GUI.color = col;
                GUI.Label(new Rect(x - 30f, y - 44f, 60f, 44f), glyph, _mark);
                if (state != Creature.Alert.Hunting)
                {
                    GUI.color = new Color(0f, 0f, 0f, 0.5f);
                    GUI.DrawTexture(new Rect(x - 16f, y, 32f, 4f), _white);
                    GUI.color = col;
                    GUI.DrawTexture(new Rect(x - 16f, y, 32f * Mathf.Clamp01(aware), 4f), _white);
                }
            }
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            float scale = GameInput.Touch ? Mathf.Min(Screen.width, Screen.height) / Tuning.TouchHudScaleBase : 1f;
            _sw = Screen.width / scale;
            _sh = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                _style.normal.textColor = new Color(0.85f, 0.85f, 0.9f);
                _big = new GUIStyle(_style) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                _white = Texture2D.whiteTexture;
            }

            // Damage flash
            float hurt = Mathf.Clamp01(1f - (Time.time - player.LastDamageTime) / 0.6f);
            if (hurt > 0f)
            {
                GUI.color = new Color(0.8f, 0f, 0f, 0.35f * hurt);
                GUI.DrawTexture(new Rect(0, 0, _sw, _sh), _white);
                GUI.color = Color.white;
            }

            var weapon = player.GetComponent<SphereWeapon>();
            GUI.Label(new Rect(16, 12, 900, 30),
                $"Здоров'я {player.Health:0}/{Upgrades.MaxHealth:0}    Заряди {Mathf.FloorToInt(weapon.Charges)}/{weapon.MaxCharges}    Ехо {Upgrades.Echo}    Записки {Stats.NotesRead}/{Note.Total}    Ключі {Stats.ArtifactsFound}/{HiddenArtifact.Total}" +
                (player.InvisibilitySeconds > 0f ? $"    Q — невидимість ({player.InvisibilitySeconds:0} с)" : ""),
                _style);

            // Stamina bar: amber, red while out of breath
            float stamina = player.Stamina / Upgrades.StaminaMax;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(new Rect(16, 42, 200, 8), _white);
            GUI.color = player.Exhausted ? new Color(0.9f, 0.2f, 0.15f) : new Color(1f, 0.75f, 0.3f);
            GUI.DrawTexture(new Rect(16, 42, 200 * stamina, 8), _white);
            GUI.color = Color.white;
            if (player.Exhausted) GUI.Label(new Rect(224, 33, 200, 30), "задишка", _style);

            // Stress bar: dark red; the zone it makes is the ring on the ground
            var stress = PlayerStress.Instance;
            if (stress != null && stress.Level > 0.01f)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(16, 54, 200, 6), _white);
                GUI.color = new Color(0.75f, 0.12f, 0.12f, 0.9f);
                GUI.DrawTexture(new Rect(16, 54, 200 * stress.Level, 6), _white);
                GUI.color = Color.white;
                GUI.Label(new Rect(224, 44, 200, 30), $"стрес {stress.Level * 100f:0}%", _style);
            }

            // Silent takedown prompt
            if (!player.Finished && Creature.TakedownTarget(player) != null)
                GUI.Label(new Rect(0, _sh * 0.56f, _sw, 30), "E — тихо вбити (ззаду, поки не помітила)", _big);

            // Where the goal and the base are
            if (!player.Finished && !player.Underground)
            {
                if (MetroGoal.Goal != null)
                    GUI.Label(new Rect(_sw - 440, 12, 420, 30), "Мета: " + Direction(player, MetroGoal.Goal), _style);
                if (MetroGoal.Base != null)
                    GUI.Label(new Rect(_sw - 440, 38, 420, 30), "База: " + Direction(player, MetroGoal.Base), _style);
            }

            // Stairs prompts, and the upgrade menu at the Echo hearth down in the hall
            var hall = MetroHall.Instance;
            var prompt = new Rect(0, _sh * 0.62f, _sw, 30);
            if (MetroGoal.Base != null && MetroGoal.Base.PlayerInside)
                GUI.Label(prompt, "E — спуститися в метро", _big);
            if (hall != null && player.Underground && !player.Finished)
            {
                if (hall.PlayerNearHearth) DrawUpgradeMenu();
                else if (hall.PlayerNearExit) GUI.Label(prompt, "E — піднятися на вулицю", _big);
                else if (hall.PlayerNearBench && DayNight.Instance != null)
                    GUI.Label(prompt, DayNight.Instance.CanSleep ? "E — спати до ранку" : "Спати можна з 19:00, коли сутеніє", _big);
                GUI.Label(new Rect(16, 60, 700, 30), $"Метро «{MetroGoal.Base?.StationName}»: тут безпечно. Ехо: {Upgrades.Echo}. Прокачка — біля вогнища Ехо.", _style);
            }

            // A short black fade on every stairs trip or respawn
            float fade = Mathf.Clamp01(1f - (Time.time - player.LastTeleportTime) / 0.6f);
            if (fade > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0, 0, _sw, _sh), _white);
                GUI.color = Color.white;
            }

            // Clock and phase, top centre
            var clock = DayNight.Instance;
            if (clock != null && !player.Finished)
            {
                string extra = clock.Night >= 0.5f ? "   кошмари сильніші, Ехо x2" : "";
                GUI.Label(new Rect(0, 8, _sw, 30), $"{clock.ClockText}  ·  {clock.PhaseName}{extra}", _big);
            }

            // Prototype 2: invisibility tint and timer, note text, prompts, the artifact line
            if (player.Invisible)
            {
                GUI.color = new Color(0.35f, 0.3f, 0.8f, 0.18f);
                GUI.DrawTexture(new Rect(0, 0, _sw, _sh), _white);
                GUI.color = Color.white;
            }
            // The invisibility pool: a violet bar at the bottom, bright while on, blinking near the end.
            if ((player.InvisibilitySeconds > 0f || player.Invisible) && !player.Finished)
            {
                float bw = 360f, bx = (_sw - bw) / 2f, by = _sh - 46f;
                float fill = Mathf.Clamp01(player.InvisibilitySeconds / Tuning.InvisibilityBarSeconds);
                bool warn = player.Invisible && player.InvisibilitySeconds < Tuning.InvisibilityWarnTime;
                float a = !player.Invisible ? 0.45f : warn ? (Mathf.Sin(Time.time * 18f) > 0f ? 1f : 0.25f) : 1f;
                GUI.color = new Color(0f, 0f, 0f, 0.55f * Mathf.Max(a, 0.6f));
                GUI.DrawTexture(new Rect(bx, by, bw, 12), _white);
                GUI.color = new Color(0.7f, 0.45f, 1f, a);
                GUI.DrawTexture(new Rect(bx, by, bw * fill, 12), _white);
                GUI.color = new Color(1f, 1f, 1f, Mathf.Max(a, 0.6f));
                GUI.Label(new Rect(0, by - 30f, _sw, 28),
                    player.Invisible ? $"невидимий: {player.InvisibilitySeconds:0.0} с   (Q — вимкнути)" : $"невидимість: {player.InvisibilitySeconds:0.0} с   (Q)", _big);
                GUI.color = Color.white;
            }
            if (Note.Reading != null)
            {
                float nw = 640f, nh = 200f;
                var r = new Rect((_sw - nw) / 2f, _sh * 0.2f, nw, nh);
                GUI.color = new Color(0.08f, 0.07f, 0.05f, 0.85f);
                GUI.DrawTexture(r, _white);
                GUI.color = new Color(1f, 0.95f, 0.8f);
                GUI.Label(new Rect(r.x + 20, r.y + 14, nw - 40, nh - 28),
                    $"{Note.Reading.Title}{(Note.Reading.Key ? "" : "   (тиха знахідка)")}\n\n{Note.Reading.Text}\n\nE — закрити", _style);
                GUI.color = Color.white;
            }
            else if (HiddenArtifact.Near != null)
                GUI.Label(new Rect(0, _sh * 0.62f, _sw, 30), "E — взяти прихований артефакт", _big);
            else if (Note.Near != null)
                GUI.Label(new Rect(0, _sh * 0.62f, _sw, 30), "E — прочитати записку", _big);
            else if (Hatch.Near != null)
                GUI.Label(new Rect(0, _sh * 0.62f, _sw, 30), "E — " + Hatch.Near.Label, _big);
            if (Time.time - _flashTime < 5f && _flash != null)
            {
                GUI.color = new Color(0.8f, 0.65f, 1f, Mathf.Clamp01(5f - (Time.time - _flashTime)));
                GUI.Label(new Rect(0, _sh * 0.3f, _sw, 40), _flash, _big);
                GUI.color = Color.white;
            }

            // Glass caches: the prompt, and the "don't crack the glass" timing bar
            var cache = GlassCache.Active;
            if (cache != null)
            {
                float w = 420f, x = (_sw - w) / 2f, y = _sh * 0.66f;
                bool missed = Time.time - cache.LastMissTime < 0.3f;
                GUI.color = missed ? new Color(0.6f, 0.05f, 0.05f, 0.8f) : new Color(0f, 0f, 0f, 0.65f);
                GUI.DrawTexture(new Rect(x, y, w, 22), _white);
                GUI.color = new Color(1f, 0.75f, 0.3f, 0.55f);
                GUI.DrawTexture(new Rect(x + w * (cache.ZoneCenter - cache.ZoneWidth / 2f), y, w * cache.ZoneWidth, 22), _white);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x + w * cache.Marker - 3f, y - 6, 6, 34), _white);
                GUI.Label(new Rect(0, y - 40, _sw, 30),
                    $"E — коли риска в світлій зоні   влучань {cache.Hits}/{Tuning.CacheHitsNeeded}   тріщин {cache.Cracks}/{Tuning.CacheCracksToBreak}", _big);
                GUI.Label(new Rect(0, y + 30, _sw, 30), "відійди — щоб покинути", _style);
            }
            else if (GlassCache.Near != null)
                GUI.Label(new Rect(0, _sh * 0.62f, _sw, 30),
                    $"E — розбити скло (+{Tuning.CacheSmashCharges}, гучно)    утримуй E — відкрити обережно (+{Tuning.CacheQuietCharges})", _big);

            // Yellow cracks: the prompt, the hold bars, and the message line just revealed
            var crack = YellowCrack.Active;
            if (crack != null)
            {
                // The field: a faint circle; the ring you steer; the light that runs away from it.
                float field = Tuning.CrackFieldPixels;
                Vector2 c = new Vector2(_sw / 2f, _sh / 2f);
                GUI.color = new Color(1f, 0.85f, 0.3f, 0.15f);
                DrawRing(c, field, 2f, 48);
                Vector2 ring = c + new Vector2(crack.Ring.x, -crack.Ring.y) * field;
                Vector2 dot = c + new Vector2(crack.Dot.x, -crack.Dot.y) * field;
                float strainTint = Mathf.Clamp01(crack.Strain);
                GUI.color = crack.OnTarget ? new Color(1f, 0.9f, 0.4f, 0.95f) : Color.Lerp(new Color(1f, 0.85f, 0.3f, 0.7f), new Color(1f, 0.2f, 0.1f, 0.95f), strainTint);
                DrawRing(ring, Tuning.CrackRingRadius * field, 3f, 32);
                // Progress: an arc of dots creeping round the ring
                int filled = Mathf.FloorToInt(Mathf.Clamp01(crack.Progress) * 32);
                GUI.color = new Color(1f, 0.95f, 0.6f, 1f);
                for (int i = 0; i < filled; i++)
                {
                    float a = i / 32f * Mathf.PI * 2f - Mathf.PI / 2f;
                    Vector2 p = ring + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Tuning.CrackRingRadius * field + 7f);
                    GUI.DrawTexture(new Rect(p.x - 2, p.y - 2, 4, 4), _white);
                }
                GUI.color = new Color(1f, 1f, 0.85f, 1f);
                GUI.DrawTexture(new Rect(dot.x - 6, dot.y - 6, 12, 12), _white);

                float w = 300f, x = (_sw - w) / 2f, y = c.y + field + 20f;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x, y, w, 8), _white);
                GUI.DrawTexture(new Rect(x, y + 14, w, 6), _white);
                GUI.color = new Color(1f, 0.85f, 0.3f);
                GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(crack.Progress), 8), _white);
                GUI.color = new Color(0.9f, 0.2f, 0.1f);
                GUI.DrawTexture(new Rect(x, y + 14, w * Mathf.Clamp01(crack.Strain), 6), _white);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, y + 24, _sw, 30),
                    crack.OnTarget ? "тримай світло в кільці… не рухайся, не шуми" : (GameInput.Touch ? "правим пальцем наведи кільце на світло" : "мишею наведи кільце на світло"), _big);
            }
            else if (YellowCrack.Near != null)
            {
                GUI.Label(new Rect(0, _sh * 0.62f, _sw, 30), "Утримуй E — закрий розкол у тиші", _big);
            }
            if (Time.time - YellowCrack.LastMessageTime < 8f && YellowCrack.LastMessage != null)
            {
                GUI.color = new Color(1f, 0.85f, 0.35f, Mathf.Clamp01(8f - (Time.time - YellowCrack.LastMessageTime)));
                GUI.Label(new Rect(0, _sh * 0.25f, _sw, 40), YellowCrack.LastMessage, _big);
                GUI.color = Color.white;
            }

            // The miniboss's health bar, under the clock
            var boss = Creature.ActiveBoss;
            if (boss != null && !player.Finished && !player.Underground)
            {
                float w = 420f, x = (_sw - w) / 2f;
                GUI.Label(new Rect(0, 38, _sw, 28), "Вартовий вихору", _big);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x, 68, w, 10), _white);
                GUI.color = new Color(1f, 0.4f, 0.1f);
                GUI.DrawTexture(new Rect(x, 68, w * boss.HealthFraction, 10), _white);
                GUI.color = Color.white;
            }

            // Creatures' awareness over their heads: ? filling up (yellow: went to look; orange: searching), ! hunting.
            DrawAlertMarks(player, scale);

            // Crosshair (hidden while the crack's ring takes its place)
            GUI.color = new Color(1f, 0.8f, 0.4f, crack != null ? 0f : 0.8f);
            GUI.DrawTexture(new Rect(_sw / 2f - 2, _sh / 2f - 2, 4, 4), _white);
            GUI.color = Color.white;

            // Weak-spot hit marker: four white ticks around the crosshair for a moment
            float crit = 1f - (Time.time - Creature.LastCritTime) / 0.35f;
            if (crit > 0f)
            {
                float cx = _sw / 2f, cy = _sh / 2f, gap = 10f, len = 10f;
                GUI.color = new Color(1f, 1f, 1f, crit);
                GUI.DrawTexture(new Rect(cx - gap - len, cy - 1, len, 3), _white);
                GUI.DrawTexture(new Rect(cx + gap, cy - 1, len, 3), _white);
                GUI.DrawTexture(new Rect(cx - 1, cy - gap - len, 3, len), _white);
                GUI.DrawTexture(new Rect(cx - 1, cy + gap, 3, len), _white);
                GUI.Label(new Rect(cx + 24, cy - 30, 200, 30), "КРИТ", _style);
                GUI.color = Color.white;
            }

            if (Stats.Elapsed < HintSeconds && !player.Finished)
            {
                // Wrapped to the screen width and lifted by its real height, so no line runs off or overlaps.
                string hint = GameInput.Touch
                    ? "Ліворуч — джойстик (тихо), праворуч — огляд.\n«біг» і «Сфера» — гучно, кличуть блукачів. E — записки, люки, артефакти.\nДійди до станції «Кінцева». Біля розколу утримуй E і наводь кільце правим пальцем."
                    : "WASD — рух (тихо)   Пробіл — стрибок   Shift — біг (гучно)   ЛКМ — Сфера (гучно, кличе блукачів)\nE — записки, люки, артефакти   F2 — налаштування   Esc — звільнити мишу\nДійди до станції «Кінцева». Ехо з істот неси в метро (E на сходах) і прокачуйся біля вогнища.";
                if (_hint == null) _hint = new GUIStyle(_style) { wordWrap = true };
                float width = _sw - 32f;
                float height = _hint.CalcHeight(new GUIContent(hint), width);
                var box = new Rect(16, _sh - height - 14f, width, height);
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(new Rect(box.x - 8f, box.y - 4f, box.width + 16f, box.height + 8f), _white);
                GUI.color = Color.white;
                GUI.Label(box, hint, _hint);
            }

            if (_showDebug && !player.Finished) // the finish screen shows the same summary
                GUI.Label(new Rect(16, 60, 900, 360), Stats.Summary(), _style);

            if (player.Finished)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.75f);
                GUI.DrawTexture(new Rect(0, 0, _sw, _sh), _white);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 0, _sw, _sh),
                    "Ти дійшов до станції «Кінцева».\n\n" + Stats.Summary() + (GameInput.Touch ? "" : "\n\nR — ще раз"), _big);
            }
        }

        /// <summary>A circle of small squares (IMGUI has no line drawing).</summary>
        void DrawRing(Vector2 centre, float radius, float thickness, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 2f;
                Vector2 p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                GUI.DrawTexture(new Rect(p.x - thickness, p.y - thickness, thickness * 2f, thickness * 2f), _white);
            }
        }

        static string Direction(PlayerController player, MetroGoal station)
        {
            Vector3 to = station.transform.position - player.transform.position;
            to.y = 0f;
            float angle = Vector3.SignedAngle(player.transform.forward, to, Vector3.up);
            string side = Mathf.Abs(angle) < 30f ? "попереду" : Mathf.Abs(angle) > 150f ? "позаду"
                : angle > 0f ? "праворуч" : "ліворуч";
            return $"«{station.StationName}» {to.magnitude:0} м, {side}";
        }

        void DrawUpgradeMenu()
        {
            float w = 700f, h = 190f;
            var rect = new Rect((_sw - w) / 2f, _sh * 0.58f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(rect, _white);
            GUI.color = Color.white;
            string text = $"Вогнище Ехо. Ехо: {Upgrades.Echo}. {(GameInput.Touch ? "Кнопки" : "Клавіші")} 1-4 — прокачати:\n";
            for (int i = 0; i < 4; i++)
            {
                var kind = (UpgradeKind)i;
                string price = Upgrades.IsMaxed(kind) ? "макс." : $"{Upgrades.Cost(kind)} Ехо";
                text += $"\n{i + 1}  {Upgrades.Name(kind)}  {Upgrades.Level(kind)}/{Tuning.UpgradeMaxLevel}  ({Upgrades.Effect(kind)}): {price}";
            }
            GUI.Label(new Rect(rect.x + 16, rect.y + 10, w - 32, h - 20), text, _style);
        }
    }
}
