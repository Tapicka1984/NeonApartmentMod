using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ANToolkit;
using ANToolkit.Controllers;
using UnityEngine;

#pragma warning disable 0649
namespace NeonApartmentMod
{
    internal static class ApartmentLayout
    {
        [Serializable] public class LObject
        {
            public string sprite; public float rx, ry, rw, rh; public float pivotX, pivotY, ppu;
            public float x, y, z, rot, sx, sy; public bool flipX, flipY;
            public float r, g, b, a;
            public string kind; public int order; public float sortY; public int sortOffset;
            public string name;
        }
        [Serializable] public class LCollider { public float x, y, w, h, rot; public string name; }
        [Serializable] public class LMarker { public string kind; public float x, y, w, h; }
        [Serializable] public class LLight { public string name; public float x, y, radius, inner, intensity, falloff, r, g, b; }
        [Serializable] public class Layout
        {
            public int version; public string name; public string exported;
            public float ambientR = 1, ambientG = 1, ambientB = 1, ambientIntensity = 1;
            public List<LObject> objects = new List<LObject>();
            public List<LCollider> colliders = new List<LCollider>();
            public List<LMarker> markers = new List<LMarker>();
            public List<LLight> lights = new List<LLight>();
        }

        public static string Folder => Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "apartment");
        public static string LayoutPath => Path.Combine(Folder, "layout.json");
        public static bool Exists => File.Exists(LayoutPath) && File.Exists(Path.Combine(Folder, "GameSprites", "Basic", "White.png"));

        private static readonly Dictionary<string, (DateTime stamp, Texture2D tex)> textures = new Dictionary<string, (DateTime, Texture2D)>();

        public static Layout Load()
        {
            try
            {
                Layout l = FromJson(File.ReadAllText(LayoutPath));
                ModLog.Write($"Apartment '{l.name}': {l.objects.Count} sprites, {l.colliders.Count} walls, {l.markers.Count} markers, {l.lights.Count} lights.");
                return l;
            }
            catch (Exception e)
            {
                ModLog.Write("Could not load layout.json: " + e.Message);
                return null;
            }
        }

        private static Layout FromJson(string text)
        {
            if (!(MiniJson.Parse(text) is Dictionary<string, object> d)) throw new FormatException("layout.json is not an object");
            var l = new Layout
            {
                version = MiniJson.I(d, "version"), name = MiniJson.S(d, "name"), exported = MiniJson.S(d, "exported"),
                ambientR = MiniJson.F(d, "ambientR", 1), ambientG = MiniJson.F(d, "ambientG", 1), ambientB = MiniJson.F(d, "ambientB", 1),
                ambientIntensity = MiniJson.F(d, "ambientIntensity", 1),
            };
            foreach (var o in MiniJson.L(d, "objects"))
                l.objects.Add(new LObject
                {
                    sprite = MiniJson.S(o, "sprite"), name = MiniJson.S(o, "name"), kind = MiniJson.S(o, "kind"),
                    rx = MiniJson.F(o, "rx"), ry = MiniJson.F(o, "ry"), rw = MiniJson.F(o, "rw"), rh = MiniJson.F(o, "rh"),
                    pivotX = MiniJson.F(o, "pivotX", 0.5f), pivotY = MiniJson.F(o, "pivotY", 0.5f), ppu = MiniJson.F(o, "ppu", 100f),
                    x = MiniJson.F(o, "x"), y = MiniJson.F(o, "y"), z = MiniJson.F(o, "z"), rot = MiniJson.F(o, "rot"),
                    sx = MiniJson.F(o, "sx", 1), sy = MiniJson.F(o, "sy", 1), flipX = MiniJson.B(o, "flipX"), flipY = MiniJson.B(o, "flipY"),
                    r = MiniJson.F(o, "r", 1), g = MiniJson.F(o, "g", 1), b = MiniJson.F(o, "b", 1), a = MiniJson.F(o, "a", 1),
                    order = MiniJson.I(o, "order"), sortY = MiniJson.F(o, "sortY"), sortOffset = MiniJson.I(o, "sortOffset"),
                });
            foreach (var c in MiniJson.L(d, "colliders"))
                l.colliders.Add(new LCollider
                {
                    name = MiniJson.S(c, "name"), x = MiniJson.F(c, "x"), y = MiniJson.F(c, "y"),
                    w = MiniJson.F(c, "w"), h = MiniJson.F(c, "h"), rot = MiniJson.F(c, "rot"),
                });
            foreach (var li in MiniJson.L(d, "lights"))
                l.lights.Add(new LLight
                {
                    name = MiniJson.S(li, "name"), x = MiniJson.F(li, "x"), y = MiniJson.F(li, "y"),
                    radius = MiniJson.F(li, "radius", 6), inner = MiniJson.F(li, "inner", 1.5f), intensity = MiniJson.F(li, "intensity", 0.9f),
                    falloff = MiniJson.F(li, "falloff", 0.6f), r = MiniJson.F(li, "r", 1), g = MiniJson.F(li, "g", 0.88f), b = MiniJson.F(li, "b", 0.72f),
                });
            foreach (var m in MiniJson.L(d, "markers"))
                l.markers.Add(new LMarker
                {
                    kind = MiniJson.S(m, "kind"), x = MiniJson.F(m, "x"), y = MiniJson.F(m, "y"), w = MiniJson.F(m, "w"), h = MiniJson.F(m, "h"),
                });
            return l;
        }

        public static List<LMarker> Build(Layout l, GameObject root, Material spriteMaterial)
        {
            int defaultLayer = SortingLayer.NameToID("Default");
            int floorLayer = LayerOr("AboveBackground", defaultLayer);
            int overlayLayer = LayerOr("OverDefault", defaultLayer);
            PlayerController player = Entity.GetPlayer<PlayerController>();
            Renderer pr = player != null ? player.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r is MeshRenderer) : null;
            int objectLayer = pr != null ? pr.sortingLayerID : defaultLayer;

            var sprites = new Dictionary<string, Sprite>();
            int made = 0, failed = 0;
            AutoDoors.Clear();
            foreach (LObject o in l.objects)
            {
                Sprite sp = GetSprite(o, sprites);
                if (sp == null) { failed++; continue; }

                var go = new GameObject(string.IsNullOrEmpty(o.name) ? "Sprite" : o.name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(o.x, o.y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, o.rot);
                go.transform.localScale = new Vector3(o.sx, o.sy, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
                sr.flipX = o.flipX; sr.flipY = o.flipY;
                sr.color = new Color(o.r, o.g, o.b, o.a);
                switch (o.kind)
                {
                    case "floor": sr.sortingLayerID = floorLayer; sr.sortingOrder = o.order; break;
                    case "overlay": sr.sortingLayerID = overlayLayer; sr.sortingOrder = o.order; break;
                    default:
                        sr.sortingLayerID = objectLayer;
                        sr.sortingOrder = -(int)(o.sortY * 100f - o.sortOffset);
                        break;
                }
                if (o.name != null && o.name.Contains("AutoDoor")) AutoDoors.Add(sr);
                made++;
            }

            foreach (LCollider c in l.colliders)
            {
                var go = new GameObject("Wall_" + c.name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(c.x, c.y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, c.rot);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(c.w, c.h, 4f);
            }

            ModLog.Write($"Apartment built: {made} sprites ({failed} missing), {l.colliders.Count} walls, {AutoDoors.Count} door parts. Material: {(spriteMaterial != null ? spriteMaterial.shader.name : "default")}.");
            return l.markers;
        }

        private static int LayerOr(string name, int fallback)
        {
            int id = SortingLayer.NameToID(name);
            return SortingLayer.IsValid(id) ? id : fallback;
        }

        private static Sprite GetSprite(LObject o, Dictionary<string, Sprite> cache)
        {
            string key = $"{o.sprite}|{o.rx},{o.ry},{o.rw},{o.rh}|{o.pivotX},{o.pivotY}|{o.ppu}";
            if (cache.TryGetValue(key, out Sprite s)) return s;

            Texture2D tex = GetTexture(o.sprite);
            if (tex == null) return null;
            var rect = new Rect(o.rx, o.ry, o.rw, o.rh);
            if (rect.width <= 0 || rect.xMax > tex.width + 0.5f || rect.yMax > tex.height + 0.5f) rect = new Rect(0, 0, tex.width, tex.height);
            s = Sprite.Create(tex, rect, new Vector2(o.pivotX, o.pivotY), o.ppu > 0 ? o.ppu : 100f, 0, SpriteMeshType.FullRect);
            s.name = Path.GetFileNameWithoutExtension(o.sprite);
            cache[key] = s;
            return s;
        }

        private static Texture2D GetTexture(string rel)
        {
            string path = Path.Combine(Folder, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) { ModLog.Write("Missing image: " + rel); return null; }
            DateTime stamp = File.GetLastWriteTimeUtc(path);
            if (textures.TryGetValue(path, out var cached) && cached.stamp == stamp && cached.tex != null) return cached.tex;

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path)))
            {
                ModLog.Write("Could not load image: " + rel);
                return null;
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = Path.GetFileNameWithoutExtension(rel);
            if (cached.tex != null) UnityEngine.Object.Destroy(cached.tex);
            textures[path] = (stamp, tex);
            return tex;
        }

        public static Component CurrentLight;

        public static float Brightness(Layout l) => Plugin.ApartmentBrightness.Value > 0f ? Plugin.ApartmentBrightness.Value : l.ambientIntensity;

        public static bool SetBrightness(float value)
        {
            if (CurrentLight == null) return false;
            SetMember(CurrentLight, "m_Intensity", "intensity", value);
            return true;
        }

        public static void SetupLight(Layout l, GameObject root, IEnumerable<Component> hostGlobalLights)
        {
            Color col = new Color(l.ambientR, l.ambientG, l.ambientB);
            float intensity = Brightness(l);
            CurrentLight = null;
            Component light = hostGlobalLights.FirstOrDefault();
            try
            {
                if (light != null)
                {
                    light.transform.SetParent(root.transform, true);
                    light.gameObject.SetActive(true);
                    SetMember(light, "m_Color", "color", col);
                    SetMember(light, "m_Intensity", "intensity", intensity);
                    CurrentLight = light;
                    ModLog.Write($"Light: host scene global light ({col}, {intensity}).");
                    return;
                }

                Type t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
                if (t == null) { ModLog.Write("Light: Light2D not found."); UseUnlit(root); return; }
                var go = new GameObject("TappyApartment_GlobalLight");
                go.SetActive(false);
                go.transform.SetParent(root.transform, false);
                Component c = go.AddComponent(t);
                FieldInfo typeField = t.GetField("m_LightType", BindingFlags.Instance | BindingFlags.NonPublic);
                if (typeField != null) typeField.SetValue(c, Enum.Parse(typeField.FieldType, "Global"));
                FieldInfo layers = t.GetField("m_ApplyToSortingLayers", BindingFlags.Instance | BindingFlags.NonPublic);
                if (layers != null) layers.SetValue(c, SortingLayer.layers.Select(sl => sl.id).ToArray());
                SetMember(c, "m_Color", "color", col);
                SetMember(c, "m_Intensity", "intensity", intensity);
                go.SetActive(true);
                CurrentLight = c;
                ModLog.Write($"Light: own global light ({col}, {intensity}; type {(typeField != null ? "set" : "not found")}, layers {(layers != null ? SortingLayer.layers.Length.ToString() : "not found")}).");
            }
            catch (Exception e)
            {
                ModLog.Write("Could not set up the light: " + (e.InnerException ?? e));
                UseUnlit(root);
            }
        }

        private struct Lamp { public Component c; public float baseIntensity; }
        private static readonly List<Lamp> lamps = new List<Lamp>();

        public static int LampCount => lamps.Count;

        public static void SetupLamps(Layout l, GameObject root)
        {
            lamps.Clear();
            if (l.lights.Count == 0) return;
            Type t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (t == null) { ModLog.Write("Lamps: Light2D not found."); return; }
            BindingFlags bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo fType = t.GetField("m_LightType", bf), fOuter = t.GetField("m_PointLightOuterRadius", bf), fInner = t.GetField("m_PointLightInnerRadius", bf);
            FieldInfo fFall = t.GetField("m_FalloffIntensity", bf), fLayers = t.GetField("m_ApplyToSortingLayers", bf);
            int[] layerIds = SortingLayer.layers.Select(sl => sl.id).ToArray();
            float mult = Mathf.Max(0f, Plugin.LampBrightness.Value);
            int made = 0;
            foreach (LLight li in l.lights)
            {
                try
                {
                    var go = new GameObject("TappyApartment_Lamp_" + li.name);
                    go.SetActive(false);
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = new Vector3(li.x, li.y, 0f);
                    Component c = go.AddComponent(t);
                    if (fType != null) fType.SetValue(c, Enum.Parse(fType.FieldType, "Point"));
                    if (fOuter != null) fOuter.SetValue(c, Mathf.Max(0.1f, li.radius));
                    if (fInner != null) fInner.SetValue(c, Mathf.Clamp(li.inner, 0f, li.radius));
                    if (fFall != null) fFall.SetValue(c, Mathf.Clamp01(li.falloff));
                    if (fLayers != null) fLayers.SetValue(c, layerIds);
                    SetMember(c, "m_Color", "color", new Color(li.r, li.g, li.b));
                    SetMember(c, "m_Intensity", "intensity", li.intensity * mult);
                    go.SetActive(true);
                    lamps.Add(new Lamp { c = c, baseIntensity = li.intensity });
                    made++;
                }
                catch (Exception e)
                {
                    ModLog.Write($"Lamp {li.name}: {(e.InnerException ?? e).Message}");
                }
            }
            ModLog.Write($"Lamps: {made} of {l.lights.Count} (x{mult:0.00}).");
        }

        public static void SetLampBrightness(float mult)
        {
            foreach (Lamp lp in lamps)
                if (lp.c != null) SetMember(lp.c, "m_Intensity", "intensity", lp.baseIntensity * mult);
        }

        private static void UseUnlit(GameObject root)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (sh == null) { ModLog.Write("Unlit shader not found, the apartment may be dark."); return; }
            var mat = new Material(sh);
            foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true)) r.sharedMaterial = mat;
            ModLog.Write("Apartment switched to unlit material: " + sh.name);
        }

        private static void SetMember(Component c, string field, string prop, object value)
        {
            FieldInfo f = c.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null && f.FieldType.IsInstanceOfType(value)) { f.SetValue(c, value); return; }
            PropertyInfo p = c.GetType().GetProperty(prop);
            if (p != null && p.CanWrite) p.SetValue(c, value);
        }

        public static List<Component> FindGlobalLights(IEnumerable<GameObject> roots)
        {
            var list = new List<Component>();
            Type t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (t == null) return list;
            PropertyInfo lt = t.GetProperty("lightType");
            foreach (GameObject r in roots)
                foreach (Component c in r.GetComponentsInChildren(t, true))
                    if (lt != null && lt.GetValue(c)?.ToString() == "Global") list.Add(c);
            return list;
        }
    }
}
