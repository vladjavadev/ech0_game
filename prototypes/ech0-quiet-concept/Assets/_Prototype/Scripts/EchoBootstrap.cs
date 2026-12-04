// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ech0Prototype
{
    /// <summary>
    /// Builds the whole test district from primitives when Play is pressed, in any scene: night
    /// atmosphere, a grid of blocks with a square and rubble across some streets, the player, the
    /// shadows, the base and goal metro stations, the underground hall and the HUD. The layout is in CityLayout.
    /// </summary>
    public static class EchoBootstrap
    {
        static readonly System.Collections.Generic.List<Light> Lamps = new System.Collections.Generic.List<Light>();
        static Light _moon;
        static readonly System.Collections.Generic.List<GameObject> Rubble = new System.Collections.Generic.List<GameObject>();
        static NavMeshSurface _surface;
        static readonly Color FogColor = new Color(0.03f, 0.035f, 0.05f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            try
            {
                Build();
            }
            catch (System.Exception e)
            {
                // On a phone a failed build otherwise leaves a blank screen: show the error instead.
                Debug.LogException(e);
                BootError.Show(e);
            }
        }

        static void Build()
        {
            // The template scene's camera and lights are replaced by ours.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) Object.Destroy(cam.gameObject);
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.Destroy(light.gameObject);
            // The template's post-processing volume too: our own one (bloom only) replaces it.
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) Object.Destroy(volume.gameObject);

            Stats.Reset();
            Lamps.Clear();
            Rubble.Clear();
            var root = new GameObject("ECH0 Prototype").transform;
            BuildAtmosphere(root);
            BuildCity(root);
            QuietWorld.BuildExtras(root); // prototype 2: roof route, tunnel, notes, hidden artifacts
            BuildStations(root);
            BakeNavMesh(root);
            BuildPlayer();
            BuildShadows(root);
            new GameObject("Day and night").AddComponent<DayNight>().Init(_moon, Lamps);
            BuildCracks();
            GlassCache.BuildAll(root);
            new GameObject("Roamers").AddComponent<RoamerSpawner>();
            new GameObject("HUD").AddComponent<PrototypeHud>();
            TouchControls.CreateIfTouch(); // a phone: on-screen joystick and buttons
            GameSettings.Create();         // the settings menu (Меню / F2), saved settings
        }

        /// <summary>
        /// Removes the rubble pile nearest a point (a sealed yellow crack cleared it in the real world)
        /// and re-bakes the NavMesh so creatures and shadows can use the opened street. Returns whether
        /// one was left to remove.
        /// </summary>
        public static bool RemoveNearestRubble(Vector3 point)
        {
            GameObject nearest = null;
            float best = float.MaxValue;
            foreach (var r in Rubble)
            {
                if (r == null) continue;
                float d = Vector3.Distance(r.transform.position, point);
                if (d < best) { best = d; nearest = r; }
            }
            if (nearest == null) return false;
            Rubble.Remove(nearest);
            Vfx.SealBurst(nearest.transform.position, new Color(1f, 0.85f, 0.3f));
            Object.DestroyImmediate(nearest);
            if (_surface != null) _surface.BuildNavMesh();
            return true;
        }

        /// <summary>A few yellow cracks over the streets, spread apart and away from the start and the goal.</summary>
        static void BuildCracks()
        {
            YellowCrack.ResetAll();
            var placed = new System.Collections.Generic.List<Vector3>();
            Vector3 goal = new Vector3(CityLayout.Stations[1].x, 0f, CityLayout.Stations[1].y);
            for (int attempt = 0; attempt < 400 && placed.Count < Tuning.CrackCount; attempt++)
            {
                Vector3 p = CityLayout.RandomStreetPoint();
                if (Vector3.Distance(p, CityLayout.Start) < 25f || Vector3.Distance(p, goal) < 15f) continue;
                bool tooClose = false;
                foreach (var q in placed) if (Vector3.Distance(p, q) < Tuning.CrackMinSpacing) { tooClose = true; break; }
                if (tooClose) continue;
                placed.Add(p);
                YellowCrack.Build(p);
            }
        }

        /// <summary>Bakes the creatures' NavMesh from the district's colliders, before any player or creature exists.</summary>
        static void BakeNavMesh(Transform root)
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            _surface = surface;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }

        static void BuildAtmosphere(Transform root)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.fogColor = FogColor;

            var moon = new GameObject("Sun and moon").AddComponent<Light>();
            _moon = moon;
            moon.transform.SetParent(root, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.6f, 0.7f, 1f);
            moon.intensity = 0.15f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

            // Post-processing: bloom only, so bright things (rifts, sparks, the Sphere, lamps, windows)
            // glow into the dark around them. Nothing else in the picture changes.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(Tuning.BloomThreshold);
            bloom.intensity.Override(Tuning.BloomIntensity);
            bloom.scatter.Override(Tuning.BloomScatter);
            var volumeGo = new GameObject("Post-processing (bloom)");
            volumeGo.transform.SetParent(root, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        static void BuildCity(Transform root)
        {
            var rng = new System.Random(7);
            var asphalt = Mats.Lit(new Color(0.08f, 0.08f, 0.09f));
            var wall = Mats.Lit(new Color(0.14f, 0.14f, 0.15f));
            var window = Mats.Lit(new Color(0.2f, 0.15f, 0.05f), new Color(1f, 0.7f, 0.35f));
            var car = Mats.Lit(new Color(0.1f, 0.12f, 0.14f));
            var rubble = Mats.Lit(new Color(0.2f, 0.18f, 0.16f));
            var pole = Mats.Lit(new Color(0.1f, 0.1f, 0.1f));
            var lampGlow = Mats.Unlit(new Color(1f, 0.85f, 0.6f));
            float e = CityLayout.Extent;

            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, -0.1f, 0f), new Vector3(e * 2f + 4f, 0.2f, e * 2f + 4f), asphalt, true, root, "Ground");

            // Outer walls
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 5f, e + 1f), new Vector3(e * 2f + 4f, 10f, 1f), wall, true, root, "Wall N");
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 5f, -e - 1f), new Vector3(e * 2f + 4f, 10f, 1f), wall, true, root, "Wall S");
            Mats.Prim(PrimitiveType.Cube, new Vector3(e + 1f, 5f, 0f), new Vector3(1f, 10f, e * 2f + 4f), wall, true, root, "Wall E");
            Mats.Prim(PrimitiveType.Cube, new Vector3(-e - 1f, 5f, 0f), new Vector3(1f, 10f, e * 2f + 4f), wall, true, root, "Wall W");

            // Blocks: each is four 10 x 10 buildings of different heights, except the plazas.
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                if (IsPlaza(i, j)) continue;
                Vector2 c = CityLayout.BlockCenter(i, j);
                for (int q = 0; q < 4; q++)
                {
                    float bx = c.x + ((q & 1) == 0 ? -5f : 5f);
                    float bz = c.y + ((q & 2) == 0 ? -5f : 5f);
                    if (!QuietWorld.TryBuildSpecial(root, i, j, q, new Vector3(bx, 0f, bz)))
                        Building(root, new Vector3(bx, 0f, bz), rng, window);
                }
            }

            // The square: a few cars as cover
            Vector2 plaza = CityLayout.BlockCenter(CityLayout.Plazas[0].x, CityLayout.Plazas[0].y);
            Mats.Prim(PrimitiveType.Cube, new Vector3(plaza.x - 4f, 0.7f, plaza.y + 3f), new Vector3(2f, 1.4f, 4.2f), car, true, root, "Car");
            Mats.Prim(PrimitiveType.Cube, new Vector3(plaza.x + 5f, 0.7f, plaza.y - 2f), new Vector3(4.2f, 1.4f, 2f), car, true, root, "Car");
            Mats.Prim(PrimitiveType.Cube, new Vector3(plaza.x, 1f, plaza.y), new Vector3(3f, 2f, 3f), wall, true, root, "Monument");

            // Rubble across some street segments: no straight run across the district.
            foreach (var b in CityLayout.Barricades)
            {
                Vector3 pos = b.AlongZ ? new Vector3(b.Line, 1.3f, b.Mid) : new Vector3(b.Mid, 1.3f, b.Line);
                Vector3 size = b.AlongZ ? new Vector3(CityLayout.StreetHalfWidth * 2f + 0.5f, 2.6f, 2f)
                                        : new Vector3(2f, 2.6f, CityLayout.StreetHalfWidth * 2f + 0.5f);
                var pile = Mats.Prim(PrimitiveType.Cube, pos, size, rubble, true, root, "Rubble");
                Rubble.Add(pile);
                pile.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 6f - 3f, (float)rng.NextDouble() * 4f - 2f);
            }

            // Parked cars along the streets
            for (int k = 0; k < 14; k++)
            {
                float line = CityLayout.Lines[rng.Next(CityLayout.Lines.Length)];
                float along = -50f + (float)rng.NextDouble() * 100f;
                float side = rng.Next(2) == 0 ? -2.6f : 2.6f;
                bool alongZ = rng.Next(2) == 0;
                Vector3 pos = alongZ ? new Vector3(line + side, 0.7f, along) : new Vector3(along, 0.7f, line + side);
                if (Vector3.Distance(pos, CityLayout.Start) < 8f) continue;
                Mats.Prim(PrimitiveType.Cube, pos, alongZ ? new Vector3(2f, 1.4f, 4.2f) : new Vector3(4.2f, 1.4f, 2f), car, true, root, "Car");
            }

            // A street lamp on a corner of every second crossing
            int n = 0;
            foreach (float x in CityLayout.Lines)
            foreach (float z in CityLayout.Lines)
            {
                if (n++ % 2 == 1) continue;
                var lamp = new GameObject("Lamp").transform;
                lamp.SetParent(root, false);
                lamp.localPosition = new Vector3(x + 3.3f, 0f, z + 3.3f);
                Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 2.5f, 0f), new Vector3(0.15f, 5f, 0.15f), pole, true, lamp);
                Mats.Prim(PrimitiveType.Sphere, new Vector3(0f, 5f, 0f), Vector3.one * 0.35f, lampGlow, false, lamp);
                Lamps.Add(Mats.PointLight(lamp, new Vector3(0f, 4.8f, 0f), new Color(1f, 0.75f, 0.45f), 13f, 3f));
            }
        }

        static bool IsPlaza(int i, int j)
        {
            foreach (var p in CityLayout.Plazas) if (p.x == i && p.y == j) return true;
            return false;
        }

        static void Building(Transform root, Vector3 center, System.Random rng, Material window)
        {
            float height = 8f + (float)rng.NextDouble() * 12f;
            float shade = 0.16f + (float)rng.NextDouble() * 0.08f;
            Mats.Prim(PrimitiveType.Cube, new Vector3(center.x, height / 2f, center.z), new Vector3(10f, height, 10f),
                Mats.Lit(new Color(shade, shade, shade * 1.05f)), true, root, "Building");

            // A few lit windows: someone is home, someone might be looking.
            int windows = rng.Next(0, 3);
            for (int w = 0; w < windows; w++)
            {
                float wy = 3f + (float)rng.NextDouble() * (height - 4f);
                float along = -3.5f + (float)rng.NextDouble() * 7f;
                int face = rng.Next(4);
                Vector3 pos, size;
                switch (face)
                {
                    case 0: pos = new Vector3(center.x + 5.05f, wy, center.z + along); size = new Vector3(0.05f, 1.2f, 0.8f); break;
                    case 1: pos = new Vector3(center.x - 5.05f, wy, center.z + along); size = new Vector3(0.05f, 1.2f, 0.8f); break;
                    case 2: pos = new Vector3(center.x + along, wy, center.z + 5.05f); size = new Vector3(0.8f, 1.2f, 0.05f); break;
                    default: pos = new Vector3(center.x + along, wy, center.z - 5.05f); size = new Vector3(0.8f, 1.2f, 0.05f); break;
                }
                Mats.Prim(PrimitiveType.Cube, pos, size, window, false, root, "Window");
            }
        }

        static void BuildPlayer()
        {
            var playerGo = new GameObject("Player");
            // The run starts down in the metro hall under the base station.
            playerGo.transform.SetPositionAndRotation(MetroHall.Instance.ArrivePoint, MetroHall.Instance.ArriveRotation);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; // needed for the bloom
            camGo.AddComponent<AudioListener>();

            // The Sphere of Dispersion, held in the hands: also the player's only personal light.
            var hand = Mats.Prim(PrimitiveType.Sphere, new Vector3(0.28f, -0.28f, 0.6f), Vector3.one * 0.16f,
                Mats.Unlit(new Color(1f, 0.75f, 0.3f)), false, camGo.transform, "Sphere");
            Mats.PointLight(hand.transform, Vector3.zero, new Color(1f, 0.7f, 0.35f), 4f, 1.2f);

            var player = playerGo.AddComponent<PlayerController>();
            playerGo.AddComponent<PlayerStress>();
            player.Init(camGo.transform);
            player.Underground = true;
            playerGo.AddComponent<SphereWeapon>().Init(player, hand.transform);
        }

        static void BuildShadows(Transform root)
        {
            // Shadows walk in small groups (ShadowGroup): fear spreads inside a group.
            var material = Mats.Unlit(new Color(0.02f, 0.02f, 0.03f));
            int placed = 0;
            for (int attempt = 0; attempt < 200 && placed < Tuning.ShadowCount; attempt++)
            {
                Vector3 anchor = CityLayout.RandomStreetPoint();
                if (Vector3.Distance(anchor, CityLayout.Start) < 18f) continue; // a calm first few steps
                var group = new ShadowGroup(anchor);
                int size = Mathf.Min(Random.Range(Tuning.ShadowGroupMin, Tuning.ShadowGroupMax + 1), Tuning.ShadowCount - placed);
                for (int k = 0; k < size; k++)
                {
                    var go = new GameObject("Shadow");
                    go.transform.SetParent(root, false);
                    go.transform.position = group.PointNearAnchor();
                    var body = Mats.Prim(PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.9f, 0.06f),
                        material, false, go.transform, "Silhouette");
                    go.AddComponent<ShadowFigure>().Init(body.GetComponent<Renderer>(), group);
                    placed++;
                }
            }
        }

        static void BuildStations(Transform root)
        {
            var stone = Mats.Lit(new Color(0.2f, 0.2f, 0.22f));
            for (int s = 0; s < CityLayout.Stations.Length; s++)
            {
                Vector2 at = CityLayout.Stations[s];
                var station = new GameObject("Metro " + CityLayout.StationNames[s]).transform;
                station.SetParent(root, false);
                station.localPosition = new Vector3(at.x, 0f, at.y);

                // Stairs going down (a black hole in the street), railings, and a tall "M" sign post.
                Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), new Vector3(3f, 0.02f, 4f), Mats.Unlit(Color.black), false, station, "Stairs down");
                Mats.Prim(PrimitiveType.Cube, new Vector3(-1.6f, 0.5f, 0f), new Vector3(0.1f, 1f, 4f), stone, false, station, "Railing");
                Mats.Prim(PrimitiveType.Cube, new Vector3(1.6f, 0.5f, 0f), new Vector3(0.1f, 1f, 4f), stone, false, station, "Railing");
                Mats.Prim(PrimitiveType.Cube, new Vector3(2.4f, 2.5f, -2.2f), new Vector3(0.2f, 5f, 0.2f), stone, true, station, "Sign post");
                var sign = Mats.Prim(PrimitiveType.Cube, new Vector3(2.4f, 5.3f, -2.2f), new Vector3(1.2f, 1.2f, 0.2f),
                    Mats.Lit(new Color(0.1f, 0.25f, 0.3f), new Color(0.4f, 0.85f, 1f)), false, station, "Sign M");
                var light = Mats.PointLight(station, new Vector3(0f, 3.5f, 0f), Color.white, 11f, 3.5f);

                station.gameObject.AddComponent<MetroGoal>().Init(CityLayout.StationNames[s], s == 0, light, sign.GetComponent<Renderer>());
            }

            // The hall under the base: not under root, so it stays out of the creatures' NavMesh.
            MetroHall.Build(CityLayout.HallOrigin, CityLayout.StationNames[0]);
        }
    }
}
