using System;
using System.Collections;
using System.Linq;
using ANToolkit;
using ANToolkit.Cam;
using ANToolkit.Controllers;
using Asuna.CharManagement;
using Asuna.CharManagement.CharacterCreator;
using Asuna.Playground;
using HutongGames.PlayMaker;
using NeonNights.CharacterCreator;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    public static class OverheardCall
    {
        private const string Restraint = "TappyApartment_Cutscene";
        private const int NpcSeed = 4417;

        private static GameObject npc;
        private static bool running;

        public static bool IsRunning => running;

        public static void OnSceneLoaded(Scene scene)
        {
            npc = null;
            if (scene.name != Plugin.NpcScene.Value) return;
            if (ModSave.Stage != QuestStage.NotStarted) return;
            if (Plugin.NpcPosition.Value == Vector3.zero) return;

            ModRunner.Run(SpawnDelayed(Plugin.NpcPosition.Value));
        }

        public static void Respawn()
        {
            if (running) return;
            if (npc != null) UnityEngine.Object.Destroy(npc);
            OnSceneLoaded(SceneManager.GetActiveScene());
        }

        private static IEnumerator SpawnDelayed(Vector3 pos)
        {
            yield return null;
            yield return null;
            npc = SpawnPhoneGuy(pos);
        }

        public static void Tick()
        {
            if (running || npc == null || ModSave.Stage != QuestStage.NotStarted) return;

            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) return;

            Vector3 trigger = Plugin.TriggerPosition.Value != Vector3.zero ? Plugin.TriggerPosition.Value : npc.transform.position;
            Vector2 d = (Vector2)(player.transform.position - trigger);
            if (d.magnitude <= Plugin.TriggerRadius.Value)
                ModRunner.Run(Run(npc.transform));
        }

        public static void DebugPlayHere()
        {
            if (running) return;
            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) return;
            if (npc == null) npc = SpawnPhoneGuy(player.transform.position + new Vector3(4f, 1.5f, 0f));
            ModRunner.Run(Run(npc.transform));
        }

        private static IEnumerator Run(Transform target)
        {
            running = true;
            ModLog.Write("Phone call scene started.");

            PlayerController player = Entity.GetPlayer<PlayerController>();
            player?.AddInputRestraint(Restraint);
            PlayerInteract.CanInteract.Add(Restraint);
            NN_GameplayCutscene.AddGameplayCutscene(Restraint);

            GameObject borders = null;
            try
            {
                GameObject prefab = Resources.Load<GameObject>("UI/CutsceneBorders");
                if (prefab != null) borders = UnityEngine.Object.Instantiate(prefab);
            }
            catch (Exception e) { ModLog.Write("Cutscene borders: " + e.Message); }

            FollowUnit cam = FollowUnit.Instance;
            cam?.PushCameraTarget(target);
            yield return new WaitForSeconds(1.6f);

            bool done = false;
            Story.Play(Texts.OverheardCall, Texts.PhoneGuyName, null, null, () => done = true);
            while (!done) yield return null;

            yield return new WaitForSeconds(0.4f);
            cam?.PopCameraTarget();
            yield return new WaitForSeconds(1.2f);

            if (borders != null)
            {
                var anim = borders.GetComponent<Animator>();
                if (anim != null) anim.SetTrigger("FadeOut");
                UnityEngine.Object.Destroy(borders, 3f);
            }

            player?.RemoveInputRestraint(Restraint);
            PlayerInteract.CanInteract.Remove(Restraint);
            NN_GameplayCutscene.RemoveGameplayCutscene(Restraint);

            ModSave.Stage = QuestStage.OverheardCall;
            HangUpAndLeave();

            yield return new WaitForSeconds(0.3f);
            Story.Thought(Texts.AfterCallThought, () => ApartmentMission.Start());

            running = false;
        }

        private static void HangUpAndLeave()
        {
            if (npc == null) return;
            GameObject guy = npc;
            npc = null;
            ModRunner.Run(WalkAway(guy));
        }

        private static IEnumerator WalkAway(GameObject guy)
        {
            var pop = guy.GetComponent<AIPopulationCharacter>();
            if (pop != null && pop.isOnPhone)
            {
                try { pop.TogglePhone(); } catch (Exception e) { ModLog.Write("Put phone away: " + e.Message); }
                yield return new WaitForSeconds(1.2f);
            }
            if (guy == null) yield break;

            AINavigation nav = guy.GetComponent<AINavigation>();
            bool walking = false;
            if (nav != null)
            {
                try
                {
                    nav.DidInteraction = true;
                    nav.enabled = true;
                    walking = true;
                }
                catch (Exception e) { ModLog.Write("Walk away: " + e.Message); }
            }
            yield return new WaitForSeconds(walking ? 45f : 2f);
            if (guy != null) UnityEngine.Object.Destroy(guy);
        }

        private static GameObject SpawnPhoneGuy(Vector3 pos)
        {
            GameObject prefab = null;
            CC_CharacterRandomizer overrideData = null;
            var mgr = Asuna.Playground.AIPopulationManager.Instance;
            if (mgr != null && mgr.Populations != null)
            {
                var data = mgr.Populations.FirstOrDefault(p => p != null && p.Prefab != null);
                if (data != null) { prefab = data.Prefab; overrideData = data.OverrideRandomizer; }
            }

            GameObject go;
            if (prefab != null)
            {
                go = UnityEngine.Object.Instantiate(prefab, pos, prefab.transform.rotation);
                ModLog.Write($"Phone guy from population prefab '{prefab.name}'.");
            }
            else
            {
                CharacterHandler template = UnityEngine.Object.FindObjectsOfType<CharacterHandler>()
                    .FirstOrDefault(h => h.GetComponentInParent<PlayerController>() == null && h.GetComponent<CharacterHandlerRandomizer>() != null);
                if (template == null)
                {
                    ModLog.Write("No pedestrian or population in the scene, the phone guy will be invisible.");
                    go = new GameObject("TappyApartment_PhoneGuy");
                    go.transform.position = pos;
                    return go;
                }
                go = UnityEngine.Object.Instantiate(template.gameObject, pos, template.transform.rotation);
                ModLog.Write($"Phone guy cloned from '{template.name}'.");
            }
            go.name = "TappyApartment_PhoneGuy";

            AINavigation nav = go.GetComponent<AINavigation>();
            if (nav != null) nav.enabled = false;
            var pop = go.GetComponent<AIPopulationCharacter>();
            if (pop != null) { pop.PhoneChance = 0f; pop.IsRunner = false; }
            StripLogic(go);

            var rnd = go.GetComponent<CharacterHandlerRandomizer>();
            if (rnd != null)
            {
                if (overrideData != null) rnd.RandomizerData = overrideData;
                rnd.Gender = Gender.Male;
                rnd.UseRandomSeed = false;
                rnd.Seed = NpcSeed;
                rnd.GenerateOnStart = true;
            }
            else ModLog.Write("Phone guy has no CharacterHandlerRandomizer, keeping the template look.");

            var hidden = go.GetComponentsInChildren<Renderer>(true).Where(r => !r.forceRenderingOff).ToList();
            foreach (Renderer r in hidden) r.forceRenderingOff = true;
            ModRunner.Run(RevealAndPickUpPhone(go, hidden));

            ModLog.Write($"Phone guy placed at {pos}.");
            return go;
        }

        private static IEnumerator RevealAndPickUpPhone(GameObject go, System.Collections.Generic.List<Renderer> hidden)
        {
            for (int i = 0; i < 5; i++) yield return null;
            foreach (Renderer r in hidden) if (r != null) r.forceRenderingOff = false;
            yield return new WaitForSeconds(0.3f);
            if (go == null) yield break;
            try { go.GetComponent<AIPopulationCharacter>()?.TogglePhone(); }
            catch (Exception e) { ModLog.Write("Pick up phone: " + e.Message); }
        }

        private static readonly string[] StripNames = { "Fsm", "Interact", "Wander", "AIPath", "Seeker", "Detection", "Dialogue", "Trigger", "Spawner", "Customer", "Pathfinding" };

        private static void StripLogic(GameObject go)
        {
            foreach (PlayMakerFSM fsm in go.GetComponentsInChildren<PlayMakerFSM>(true))
                UnityEngine.Object.DestroyImmediate(fsm);

            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string n = mb.GetType().Name;
                if (StripNames.Any(s => n.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0))
                    UnityEngine.Object.Destroy(mb);
            }
        }
    }
}
