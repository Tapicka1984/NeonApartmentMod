using ANToolkit;
using ANToolkit.Controllers;
using Asuna.Dialogues;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonApartmentMod
{
    internal static class QuestArrow
    {
        private const float RadiusPx = 120f;
        private const float SizePx = 76f;
        private const float FadeSpeed = 4f;

        private static GameObject root;
        private static RectTransform arrowRt;
        private static CanvasGroup group;
        private static float alpha;

        public static void Tick()
        {
            bool show = ShouldShow(out Vector2 screenPlayer, out Vector2 dir);
            if (root == null)
            {
                if (!show) return;
                Build();
            }

            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * FadeSpeed);
            group.alpha = alpha;
            if (!show) return;

            float scale = Screen.height / 1080f;
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 8f;
            Vector2 pos = screenPlayer + dir * (RadiusPx + bob) * scale;
            arrowRt.position = pos;
            arrowRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        private static bool ShouldShow(out Vector2 screenPlayer, out Vector2 dir)
        {
            screenPlayer = Vector2.zero;
            dir = Vector2.right;

            if (!Plugin.ShowArrow.Value) return false;
            if (ModSave.Stage != QuestStage.OverheardCall) return false;
            if (SceneManager.GetActiveScene().name != Plugin.BuildingDoorScene.Value) return false;
            if (WorldSpawner.Door == null) return false;
            if (OverheardCall.IsRunning || DialogueManager.IsInDialogue || Time.timeScale <= 0.01f) return false;

            PlayerController player = Entity.GetPlayer<PlayerController>();
            Camera cam = Camera.main;
            if (player == null || cam == null) return false;
            if (!player.CanInput) return false;

            Vector3 target = WorldSpawner.Door.transform.position;
            Vector3 from = player.transform.position + Vector3.up * 0.9f;
            if (((Vector2)(target - player.transform.position)).magnitude <= Plugin.BuildingNoticeRadius.Value + 0.5f)
                return false;

            Vector3 a = cam.WorldToScreenPoint(from);
            Vector3 b = cam.WorldToScreenPoint(target);
            Vector2 d = (Vector2)(b - a);
            if (d.sqrMagnitude < 1f) return false;

            screenPlayer = a;
            dir = d.normalized;
            return true;
        }

        private static void Build()
        {
            root = new GameObject("TappyApartment_QuestArrow");
            Object.DontDestroyOnLoad(root);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(root.transform, false);
            arrowRt = arrow.AddComponent<RectTransform>();
            float scale = Screen.height / 1080f;
            arrowRt.sizeDelta = new Vector2(SizePx, SizePx) * scale;
            var img = arrow.AddComponent<Image>();
            img.sprite = ArrowSprite.Create();
            img.raycastTarget = false;
            img.preserveAspect = true;

            ModLog.Write("Quest arrow created.");
        }

        public static void OnSceneLoaded()
        {
            alpha = 0f;
            if (group != null) group.alpha = 0f;
        }
    }

    internal static class ArrowSprite
    {
        private static Sprite cached;

        public static Sprite Create()
        {
            if (cached != null) return cached;

            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.hideFlags = HideFlags.HideAndDontSave;

            Vector2[] poly =
            {
                new Vector2(0.92f, 0.50f),
                new Vector2(0.52f, 0.88f),
                new Vector2(0.52f, 0.66f),
                new Vector2(0.12f, 0.66f),
                new Vector2(0.12f, 0.34f),
                new Vector2(0.52f, 0.34f),
                new Vector2(0.52f, 0.12f),
            };

            Color fillTop = new Color(0.55f, 0.95f, 1f);
            Color fillBottom = new Color(0.16f, 0.62f, 1f);
            Color outline = new Color(0.04f, 0.08f, 0.14f);
            Color glow = new Color(0.25f, 0.75f, 1f);
            float outlinePx = 5f, glowPx = 12f;

            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / N, (y + 0.5f) / N);
                bool inside = Inside(poly, p);
                float dist = EdgeDistance(poly, p) * N;

                Color c;
                if (inside)
                {
                    if (dist < outlinePx) c = outline;
                    else
                    {
                        c = Color.Lerp(fillBottom, fillTop, p.y);
                        if (dist < outlinePx + 2f) c = Color.Lerp(c, Color.white, 0.35f);
                        float t = Mathf.Clamp01(dist - outlinePx);
                        c = Color.Lerp(outline, c, t);
                    }
                    c.a = Mathf.Clamp01(dist + 0.5f);
                    if (c.a < 1f)
                    {
                        Color g = glow; g.a = 0.55f;
                        c = Color.Lerp(g, c, c.a); c.a = Mathf.Max(c.a, 0.55f);
                    }
                }
                else if (dist < glowPx)
                {
                    c = glow;
                    float t = 1f - dist / glowPx;
                    c.a = 0.55f * t * t;
                }
                else c = new Color(0, 0, 0, 0);

                px[y * N + x] = c;
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            cached = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            cached.hideFlags = HideFlags.HideAndDontSave;
            return cached;
        }

        private static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static float EdgeDistance(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).magnitude);
            }
            return best;
        }
    }
}
