using System;
using System.Collections.Generic;
using ANToolkit;
using ANToolkit.Cam;
using ANToolkit.Controllers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonApartmentMod
{
    internal static class ApartmentControls
    {
        private const float Step = 0.05f, MinB = 0.1f, MaxB = 1.5f;

        public static void Tick()
        {
            if (!ApartmentScene.IsInApartment) return;
            AutoDoors.Tick();
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.ctrlKey.isPressed) return;

            int dir = 0;
            if (kb.numpadPlusKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) dir = 1;
            if (kb.numpadMinusKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) dir = -1;
            if (dir == 0) return;

            if (kb.shiftKey.isPressed)
            {
                float lamp = Mathf.Clamp(Mathf.Round((Plugin.LampBrightness.Value + dir * 0.1f) * 100f) / 100f, 0f, 3f);
                Plugin.LampBrightness.Value = lamp;
                ApartmentLayout.SetLampBrightness(lamp);
                Toast.Show(ApartmentLayout.LampCount > 0 ? $"Lamps: {lamp:0.00}" : "There are no lamps in the apartment.");
                ModLog.Write($"Lamp brightness: {lamp:0.00}");
                return;
            }

            float cur = Plugin.ApartmentBrightness.Value > 0f ? Plugin.ApartmentBrightness.Value : 0.6f;
            float next = Mathf.Clamp(Mathf.Round((cur + dir * Step) * 100f) / 100f, MinB, MaxB);
            Plugin.ApartmentBrightness.Value = next;
            bool ok = ApartmentLayout.SetBrightness(next);
            Toast.Show(ok ? $"Brightness: {next:0.00}" : "Brightness cannot be changed here.");
            ModLog.Write($"Apartment brightness: {next:0.00}");
        }
    }

    internal static class ApartmentCamera
    {
        private static CameraScrollZoom zoom;
        private static float origMin, origMax;

        public static void Apply()
        {
            try
            {
                CameraScrollZoom z = UnityEngine.Object.FindObjectOfType<CameraScrollZoom>();
                if (z == null) { ModLog.Write("Camera: CameraScrollZoom not found, zoom unchanged."); return; }
                if (zoom != z) { zoom = z; origMin = z.minSize; origMax = z.maxSize; }
                float min = Mathf.Max(0.5f, Plugin.ApartmentZoomMin.Value), max = Mathf.Max(min, Plugin.ApartmentZoomMax.Value);
                z.minSize = min;
                z.maxSize = max;
                ModLog.Write($"Camera: zoom {min} to {max} (game default {origMin} to {origMax}).");
            }
            catch (Exception e) { ModLog.Write("Camera: " + e.Message); }
        }

        public static void Restore()
        {
            try
            {
                if (zoom == null) return;
                zoom.minSize = origMin;
                zoom.maxSize = origMax;
                ModLog.Write($"Camera: zoom restored to {origMin} to {origMax}.");
            }
            catch { }
            finally { zoom = null; }
        }
    }

    internal static class Toast
    {
        private static string text;
        private static float until;
        private static GUIStyle style;

        public static void Show(string t)
        {
            text = t;
            until = Time.unscaledTime + 2f;
        }

        public static void Draw()
        {
            if (text == null || Time.unscaledTime > until) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(Screen.height / 40f), alignment = TextAnchor.MiddleCenter };
                style.normal.textColor = Color.white;
            }
            float w = Screen.height * 0.45f, h = Screen.height / 18f;
            GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.08f, w, h), text, style);
        }
    }
}

namespace NeonApartmentMod
{
    internal static class AutoDoors
    {
        private class Part { public SpriteRenderer sr; public Vector3 pos, scale; public float alpha; public char dir; public string leaf; }
        private class Door { public readonly List<Part> parts = new List<Part>(); public readonly Dictionary<string, float> edge = new Dictionary<string, float>(); public Bounds zone; public bool ready; public float open; }

        private static readonly Dictionary<string, Door> doors = new Dictionary<string, Door>();
        private const float Reach = 1.5f;
        private const float Speed = 2.8f;

        public static int Count { get { int n = 0; foreach (Door d in doors.Values) n += d.parts.Count; return n; } }
        public static void Clear() => doors.Clear();

        public static void Add(SpriteRenderer sr)
        {
            string name = sr.gameObject.name;
            int i = name.IndexOf("AutoDoor", StringComparison.Ordinal);
            string rest = i >= 0 ? name.Substring(i + 8) : "";
            char dir = rest.Length > 0 && "LRUD".IndexOf(rest[0]) >= 0 && rest.Length > 1 && rest[1] == '#' ? rest[0] : 'F';
            string id, leaf;
            if (dir == 'F') { id = name; leaf = name; }
            else
            {
                string[] seg = rest.Split('#');
                id = seg.Length > 1 ? seg[1] : name;
                leaf = seg[0] + "#" + id;
            }
            if (!doors.TryGetValue(id, out Door d)) doors[id] = d = new Door();
            Transform t = sr.transform;
            d.parts.Add(new Part { sr = sr, pos = t.position, scale = t.localScale, alpha = sr.color.a, dir = dir, leaf = leaf });
        }

        private static void Init(Door d)
        {
            bool first = true;
            var leafBounds = new Dictionary<string, Bounds>();
            foreach (Part p in d.parts)
            {
                if (p.sr == null) continue;
                Bounds b = p.sr.bounds;
                if (first) { d.zone = b; first = false; } else d.zone.Encapsulate(b);
                if (leafBounds.TryGetValue(p.leaf, out Bounds lb)) { lb.Encapsulate(b); leafBounds[p.leaf] = lb; } else leafBounds[p.leaf] = b;
            }
            d.zone.Expand(new Vector3(Reach * 2f, Reach * 2f, 1000f));
            foreach (Part p in d.parts)
            {
                if (p.dir == 'F' || d.edge.ContainsKey(p.leaf)) continue;
                Bounds lb = leafBounds[p.leaf];
                d.edge[p.leaf] = p.dir == 'L' ? lb.min.x : p.dir == 'R' ? lb.max.x : p.dir == 'D' ? lb.min.y : lb.max.y;
            }
            d.ready = true;
        }

        public static void Tick()
        {
            if (doors.Count == 0) return;
            PlayerController pl = Entity.GetPlayer<PlayerController>();
            if (pl == null) return;
            Vector3 pos = pl.transform.position;
            foreach (Door d in doors.Values)
            {
                if (!d.ready)
                {
                    if (d.parts.Count == 0 || d.parts[0].sr == null || !d.parts[0].sr.gameObject.activeInHierarchy) continue;
                    Init(d);
                }
                bool near = d.zone.Contains(new Vector3(pos.x, pos.y, d.zone.center.z));
                float target = near ? 1f : 0f;
                if (Mathf.Approximately(d.open, target)) continue;
                d.open = Mathf.MoveTowards(d.open, target, Time.deltaTime * Speed);
                float f = 1f - d.open * 0.98f;
                foreach (Part p in d.parts)
                {
                    if (p.sr == null) continue;
                    if (p.dir == 'F')
                    {
                        Color c = p.sr.color; c.a = p.alpha * (1f - d.open); p.sr.color = c;
                        continue;
                    }
                    float e = d.edge[p.leaf];
                    Transform t = p.sr.transform;
                    if (p.dir == 'L' || p.dir == 'R')
                    {
                        t.position = new Vector3(e + (p.pos.x - e) * f, p.pos.y, p.pos.z);
                        t.localScale = new Vector3(p.scale.x * f, p.scale.y, p.scale.z);
                    }
                    else
                    {
                        t.position = new Vector3(p.pos.x, e + (p.pos.y - e) * f, p.pos.z);
                        t.localScale = new Vector3(p.scale.x, p.scale.y * f, p.scale.z);
                    }
                    p.sr.enabled = d.open < 0.97f;
                }
            }
        }
    }
}
