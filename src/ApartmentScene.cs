using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ANToolkit;
using ANToolkit.Controllers;
using ANToolkit.Level;
using ANToolkit.Save;
using ANToolkit.Utility;
using Asuna.CharManagement;
using Asuna.Dialogues;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    public static class ApartmentScene
    {
        private static bool exitPending;

        public static bool IsInApartment => ModSave.Current.InApartment;

        public static void Init()
        {
            ModLog.Write(ApartmentLayout.Exists
                ? "Apartment files found."
                : "Apartment files are missing. Run get_sprites.bat in the mod folder.");
        }

        public static void Enter()
        {
            if (!ApartmentLayout.Exists)
            {
                Story.Thought(Texts.ApartmentMissing);
                return;
            }

            ModSave.Current.InApartment = true;
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.HostScene.Value);
        }

        public static void Exit()
        {
            ApartmentCamera.Restore();
            ModSave.Current.InApartment = false;
            exitPending = true;
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.BuildingDoorScene.Value);
        }

        public static void OnSceneLoaded(Scene scene)
        {
            if (scene.name != Plugin.HostScene.Value || !IsInApartment) ApartmentCamera.Restore();
            if (scene.name == Plugin.HostScene.Value && IsInApartment)
            {
                ModRunner.Run(BuildApartment(scene));
            }
            else if (exitPending && scene.name == Plugin.BuildingDoorScene.Value)
            {
                exitPending = false;
                ModRunner.Run(PlacePlayerWhenReady(Plugin.BuildingDoorPosition.Value + new Vector3(Plugin.DoorVisualOffset.Value.x, -0.6f, 0f)));
            }
            else if (scene.name != Plugin.HostScene.Value && IsInApartment)
            {
                ModSave.Current.InApartment = false;
            }
        }

        private static IEnumerator BuildApartment(Scene scene)
        {
            yield return null;

            ApartmentLayout.Layout layout = ApartmentLayout.Load();
            if (layout == null) { Exit(); yield break; }

            string[] keep = Plugin.HostSceneKeepRoots.Value
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).ToArray();

            GameObject[] roots = scene.GetRootGameObjects();

            Material mat = roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true))
                .Select(r => r.sharedMaterial)
                .FirstOrDefault(m => m != null && m.shader != null && m.shader.name.Contains("Sprite-Lit"))
                ?? roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)).Select(r => r.sharedMaterial).FirstOrDefault(m => m != null);
            List<Component> globalLights = ApartmentLayout.FindGlobalLights(roots);

            foreach (GameObject root in roots)
            {
                bool hasPlayer = root.GetComponentInChildren<PlayerController>(true) != null;
                bool hasCamera = root.GetComponentInChildren<Camera>(true) != null;
                if (hasPlayer || hasCamera || keep.Contains(root.name)) continue;
                root.SetActive(false);
            }

            var apt = new GameObject("TappyApartment");
            SceneManager.MoveGameObjectToScene(apt, scene);
            List<ApartmentLayout.LMarker> markers = ApartmentLayout.Build(layout, apt, mat);
            ApartmentLayout.SetupLight(layout, apt, globalLights);
            ApartmentLayout.SetupLamps(layout, apt);

            Vector3 spawn = Plugin.ApartmentSpawnPosition.Value;
            foreach (ApartmentLayout.LMarker m in markers)
            {
                var pos = new Vector3(m.x, m.y, 0f);
                var size = new Vector3(Mathf.Max(0.5f, m.w), Mathf.Max(0.5f, m.h), 1f);
                switch (m.kind)
                {
                    case "Spawn": spawn = pos; break;
                    case "Bed": Hook(apt, "Bed", pos, size, InteractionType.Generic, it => ApartmentServices.Sleep(() => it.InteractionFinished())); break;
                    case "Shower": Hook(apt, "Shower", pos, size, InteractionType.Generic, it => ApartmentServices.Shower(() => it.InteractionFinished())); break;
                    case "Exit": Hook(apt, "Exit", pos, size, InteractionType.Door, it => { it.InteractionFinished(); Exit(); }); break;
                    default: ModLog.Write($"Marker {m.kind} has no function yet."); break;
                }
            }
            if (!markers.Any(m => m.kind == "Exit")) ModLog.Write("The layout has no Exit marker.");

            yield return PlacePlayerWhenReady(spawn);
            ApartmentCamera.Apply();
            try { ImportantNotification.Create(Texts.ApartmentBanner); } catch (Exception e) { ModLog.Write("Banner: " + e.Message); }
        }

        private static void Hook(GameObject apt, string name, Vector3 pos, Vector3 size, InteractionType type, Action<Interactable> onInteract)
        {
            GameObject go = WorldSpawner.CreateInteractable("TappyApartment_" + name, pos, size, type, onInteract);
            go.transform.SetParent(apt.transform, true);
        }

        private static IEnumerator PlacePlayerWhenReady(Vector3 position)
        {
            while (LevelTransition.isLoading) yield return null;
            if (position == Vector3.zero) yield break;

            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) yield break;

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = position;
            if (cc != null) cc.enabled = true;
        }

        [HarmonyPatch(typeof(DisplayLevelName), "Display")]
        private static class HideHostLevelName
        {
            private static bool Prefix()
            {
                if (!IsInApartment) return true;
                ModLog.Write("Host scene name hidden.");
                return false;
            }
        }
    }
}
