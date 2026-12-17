using System.Linq;
using ANToolkit;
using ANToolkit.Controllers;
using TMPro;
using UnityEngine;

namespace NeonApartmentMod
{
    internal class HalcyonSign : MonoBehaviour
    {
        private const string Lit = "#5CC8FF";
        private const string Dead = "#16324A";

        private TextMeshPro tmp;
        private TextMeshPro glow;
        private float nextChange;
        private bool oLit;
        private float dropoutUntil;

        public static GameObject Create(Vector3 doorPosition)
        {
            var go = new GameObject("TappyApartment_HalcyonSign");
            go.transform.position = doorPosition + Plugin.SignOffset.Value;

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();

            PlayerController player = Entity.GetPlayer<PlayerController>();
            Renderer pr = player != null ? player.GetComponentInChildren<Renderer>() : null;

            var tmp = MakeText(go, font, pr, 32000);
            Material m = tmp.fontMaterial;
            m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
            m.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.03f, 0.10f, 0.20f, 1f));

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            var glowTmp = MakeText(glowGo, font, pr, 31999);
            Material gm = glowTmp.fontMaterial;
            gm.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            gm.SetFloat(ShaderUtilities.ID_FaceDilate, 0.75f);
            gm.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.85f);

            var sign = go.AddComponent<HalcyonSign>();
            sign.tmp = tmp;
            sign.glow = glowTmp;
            sign.Apply();
            ModLog.Write($"Sign at {go.transform.position} (font: {(font != null ? font.name : "none")}).");
            return go;
        }

        private static TextMeshPro MakeText(GameObject go, TMP_FontAsset font, Renderer sortLike, int order)
        {
            var t = go.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.fontSize = Plugin.SignSize.Value;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            t.characterSpacing = 8f;
            t.rectTransform.sizeDelta = new Vector2(10f, 2f);
            t.color = Color.white;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (sortLike != null) mr.sortingLayerID = sortLike.sortingLayerID;
                mr.sortingOrder = order;
            }
            return t;
        }

        private void Update()
        {
            if (Time.time >= nextChange)
            {
                oLit = !oLit && Random.value < 0.7f;
                nextChange = Time.time + (oLit ? Random.Range(0.05f, 0.35f) : Random.Range(0.6f, 3.5f));
                if (Random.value < 0.08f) dropoutUntil = Time.time + Random.Range(0.05f, 0.15f);
                Apply();
            }
            else if (dropoutUntil > 0f && Time.time >= dropoutUntil)
            {
                dropoutUntil = 0f;
                Apply();
            }
        }

        private void Apply()
        {
            if (tmp == null) return;
            bool dropout = dropoutUntil > Time.time;
            string on = dropout ? Dead : Lit;
            string o = (oLit && !dropout) ? Lit : Dead;
            tmp.text = Compose(on, o);
            if (glow != null)
                glow.text = Compose(dropout ? "#00000000" : Lit + "40", (oLit && !dropout) ? Lit + "40" : "#00000000");
        }

        private static string Compose(string on, string o) =>
            $"<color={on}>HALCY</color><color={o}>O</color><color={on}>N</color>\n<size=55%><color={on}>T O W E R</color></size>";
    }
}
