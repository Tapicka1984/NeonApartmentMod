using System.Linq;
using ANToolkit;
using ANToolkit.Controllers;
using Asuna.CharManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    internal static class HalcyonDoorVisual
    {
        private const string TemplateName = "Automatic Door";

        private static GameObject visual;
        private static GameObject lockedVis, unlockedVis;

        public static GameObject Create(Vector3 doorPosition)
        {
            Destroy();
            if (!Plugin.DoorVisual.Value) return null;

            Transform template = FindTemplate(doorPosition);
            if (template == null)
            {
                ModLog.Write("Door: no 'Automatic Door' in the scene to copy.");
                return null;
            }

            var holder = new GameObject("TappyApartment_DoorHolder");
            holder.SetActive(false);
            GameObject go = Object.Instantiate(template.gameObject, holder.transform);
            go.name = "TappyApartment_HalcyonDoorVisual";
            go.transform.localScale = template.lossyScale;
            go.transform.rotation = template.rotation;
            go.transform.position = template.position;
            Strip(go);

            go.transform.SetParent(null, true);
            Object.Destroy(holder);
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            float templateY = template.position.y;

            int rendCount = 0, wasOff = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                rendCount++;
                if (!r.enabled) wasOff++;
                r.forceRenderingOff = false;
            }
            go.SetActive(true);

            Vector3 size = Plugin.DoorVisualSize.Value;
            Bounds b = DoorBounds(go);
            if (b.size.x > 0.01f && b.size.y > 0.01f && size.x > 0f && size.y > 0f)
            {
                Vector3 s = go.transform.localScale;
                go.transform.localScale = new Vector3(s.x * size.x / b.size.x, s.y * size.y / b.size.y, s.z);
                b = DoorBounds(go);
            }
            Vector3 bottomCenter = doorPosition + Plugin.DoorVisualOffset.Value;
            go.transform.position += new Vector3(bottomCenter.x - b.center.x, bottomCenter.y - b.min.y, 0f);

            PlayerController player = Entity.GetPlayer<PlayerController>();
            Renderer playerR = player != null ? player.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r is MeshRenderer) ?? player.GetComponentInChildren<Renderer>() : null;
            int layerId = playerR != null ? playerR.sortingLayerID : SortingLayer.NameToID("Default");
            Bounds db = DoorBounds(go);
            Vector3 probe = new Vector3(db.center.x, db.min.y + db.size.y * 0.5f, 0f);
            GameObject lvGo0 = Find(go.transform, "Locked State Visuals");
            int partCount = go.GetComponentsInChildren<Renderer>(true).Count(r => lvGo0 == null || !r.transform.IsChildOf(lvGo0.transform));
            int ceiling = -Mathf.RoundToInt((db.min.y - 0.4f) * 100f) - partCount - 1;
            int wallMax = int.MinValue;
            string wallName = "-";
            foreach (SpriteRenderer r in Object.FindObjectsOfType<SpriteRenderer>())
            {
                if (r == null || !r.enabled || r.sprite == null || r.sortingLayerID != layerId) continue;
                if (r.transform.IsChildOf(go.transform) || r.GetComponentInParent<CharacterHandler>() != null) continue;
                if (r.sortingOrder >= ceiling) continue;
                Bounds rb = r.bounds;
                if (probe.x < rb.min.x || probe.x > rb.max.x || probe.y < rb.min.y || probe.y > rb.max.y) continue;
                if (r.sortingOrder > wallMax) { wallMax = r.sortingOrder; wallName = r.name; }
            }
            int baseOrder = wallMax == int.MinValue ? -Mathf.RoundToInt(db.min.y * 100f) : wallMax + 1;
            baseOrder = Mathf.Min(baseOrder, ceiling);

            GameObject lvGo = Find(go.transform, "Locked State Visuals");
            var doorRends = go.GetComponentsInChildren<Renderer>(true)
                .Where(r => lvGo == null || !r.transform.IsChildOf(lvGo.transform))
                .OrderBy(r => r.sortingLayerID == layerId ? 0 : 1).ThenBy(r => r.sortingOrder).ToList();
            for (int i = 0; i < doorRends.Count; i++)
            {
                doorRends[i].sortingLayerID = layerId;
                doorRends[i].sortingOrder = baseOrder + i;
            }
            if (lvGo != null)
                foreach (Renderer r in lvGo.GetComponentsInChildren<Renderer>(true)) r.sortingOrder = 30000 + (r.name.Contains("Highlight") ? 0 : 1);
            foreach (SpriteMask m in go.GetComponentsInChildren<SpriteMask>(true))
            {
                if (!m.isCustomRangeActive) continue;
                m.frontSortingLayerID = layerId; m.backSortingLayerID = layerId;
                m.backSortingOrder = baseOrder - 1;
                m.frontSortingOrder = baseOrder + doorRends.Count + 1;
            }
            int playerOrder = playerR != null ? playerR.sortingOrder : 0;
            ModLog.Write($"Door: {rendCount} renderers ({wasOff} disabled), wall '{wallName}' order {wallMax}, " +
                         $"door {baseOrder} to {baseOrder + doorRends.Count - 1} in layer {SortingLayer.IDToName(layerId)}, player {playerOrder}.");

            lockedVis = Find(go.transform, "Locked Door Visual");
            unlockedVis = Find(go.transform, "Unlocked Door Visual");
            foreach (GameObject v in new[] { lockedVis, unlockedVis })
                if (v != null)
                    foreach (SpriteRenderer r in v.GetComponentsInChildren<SpriteRenderer>(true))
                    { Color c = r.color; c.a = 1f; r.color = c; }

            if (Plugin.HideMural.Value) HideMural(DoorBounds(go));
            visual = go;
            Refresh();

            ModLog.Write($"Door: copied '{template.name}' from {template.position} to {go.transform.position} (size {DoorBounds(go).size}).");
            return go;
        }

        private static void HideMural(Bounds door)
        {
            int hidden = 0;
            foreach (SpriteRenderer r in Object.FindObjectsOfType<SpriteRenderer>())
            {
                if (r == null || !r.enabled || !r.name.StartsWith("Decal_")) continue;
                Bounds rb = r.bounds;
                bool overlaps = rb.max.x > door.min.x && rb.min.x < door.max.x && rb.max.y > door.min.y && rb.min.y < door.max.y;
                if (!overlaps) continue;
                r.enabled = false;
                hidden++;
                ModLog.Write($"Door: hid decal '{r.name}' at {rb.center}.");
            }
            if (hidden == 0) ModLog.Write("Door: no decals behind the door.");
        }

        public static void Refresh()
        {
            if (visual == null) return;
            bool owns = ModSave.Stage == QuestStage.OwnsApartment;
            if (lockedVis != null) lockedVis.SetActive(!owns);
            if (unlockedVis != null) unlockedVis.SetActive(owns);
        }

        public static void Destroy()
        {
            if (visual != null) Object.Destroy(visual);
            visual = null; lockedVis = null; unlockedVis = null;
        }

        private static Transform FindTemplate(Vector3 near)
        {
            Scene scene = SceneManager.GetActiveScene();
            var all = Resources.FindObjectsOfTypeAll<Transform>()
                .Where(t => t != null && t.name == TemplateName && t.gameObject.scene == scene && t.gameObject.activeInHierarchy)
                .Where(t => Find(t, "DoorFrame_Top") != null && Find(t, "Locked Door Visual") != null)
                .ToList();
            ModLog.Write($"Door: {all.Count} '{TemplateName}' candidates.");
            return all.OrderBy(t => ((Vector2)(t.position - near)).sqrMagnitude).FirstOrDefault();
        }

        private static void Strip(GameObject go)
        {
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                Object.DestroyImmediate(mb);
            }
            foreach (Animator a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (Behaviour a in go.GetComponentsInChildren<Behaviour>(true))
                if (a != null && a.GetType().Name == "AudioSource") Object.DestroyImmediate(a);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        private static Bounds DoorBounds(GameObject go)
        {
            GameObject lv = Find(go.transform, "Locked State Visuals");
            Transform lockVis = lv != null ? lv.transform : null;
            Bounds b = default;
            bool any = false;
            foreach (SpriteRenderer r in go.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.sprite == null) continue;
                if (lockVis != null && r.transform.IsChildOf(lockVis)) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static GameObject Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
            return null;
        }
    }
}
