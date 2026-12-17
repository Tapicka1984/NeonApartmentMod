using System;
using System.Collections.Generic;
using System.Globalization;
using ANToolkit;
using ANToolkit.Controllers;
using Asuna.Dialogues;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    internal static class DebugInput
    {
        private static readonly Key[] ModKeys = { Key.F3, Key.F4, Key.F5, Key.F8, Key.F9, Key.F10, Key.F11 };
        private static bool bindsChecked;

        public static void Tick()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (!bindsChecked) CheckGameBinds();
            if (!kb.ctrlKey.isPressed) return;
            if (DialogueManager.IsInDialogue || OverheardCall.IsRunning) return;
            bool shift = kb.shiftKey.isPressed;

            if (kb.f3Key.wasPressedThisFrame)
            {
                if (shift) PlaceDoorHere();
                else PrintPlayerPosition();
            }

            if (kb.f4Key.wasPressedThisFrame)
            {
                if (shift) PlacePhoneGuyHere();
                else
                {
                    ModLog.Write("Ctrl+F4: play the phone call here (stage " + ModSave.Stage + ")");
                    OverheardCall.DebugPlayHere();
                }
            }

            if (kb.f5Key.wasPressedThisFrame)
            {
                ModLog.Write("Ctrl+F5: Halcyon Tower door (stage " + ModSave.Stage + ")");
                if (ApartmentScene.IsInApartment) ApartmentScene.Exit();
                else if (ModSave.Stage == QuestStage.OwnsApartment) ApartmentScene.Enter();
                else if (ModSave.Stage == QuestStage.NotStarted) Story.Thought(Texts.DoorLocked);
                else
                {
                    if (ModSave.Stage == QuestStage.OverheardCall)
                    {
                        ModSave.Stage = QuestStage.FoundBuilding;
                        ApartmentMission.CompleteFind();
                        WorldSpawner.ShowFoundNotice();
                    }
                    WorldSpawner.OfferRent();
                }
            }

            if (kb.f8Key.wasPressedThisFrame) ApartmentServices.Sleep();
            if (kb.f9Key.wasPressedThisFrame) ApartmentServices.Shower();

            if (kb.f10Key.wasPressedThisFrame) ReloadAndGoToDoor();

            if (kb.f11Key.wasPressedThisFrame)
            {
                ApartmentMission.Abandon();
                ModSave.ResetCurrent();
                OverheardCall.Respawn();
                WorldSpawner.Respawn();
                ModLog.Write("Ctrl+F11: mod state reset for this save.");
            }
        }

        private static Vector3? PlayerPos()
        {
            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) { ModLog.Write("Player not found."); return null; }
            return player.transform.position;
        }

        private static string Fmt(Vector3 p)
        {
            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
            return $"{{\"x\":{F(p.x)},\"y\":{F(p.y)},\"z\":{F(p.z)}}}";
        }

        private static void PrintPlayerPosition()
        {
            Vector3? p = PlayerPos();
            if (p == null) return;
            string line = $"Scene: {SceneManager.GetActiveScene().name} | Position: {Fmt(p.Value)}";
            ModLog.Write(line);
            GUIUtility.systemCopyBuffer = line;
        }

        private static void PlaceDoorHere()
        {
            Vector3? p = PlayerPos();
            if (p == null) return;
            Plugin.BuildingDoorScene.Value = SceneManager.GetActiveScene().name;
            Plugin.BuildingDoorPosition.Value = p.Value;
            ModLog.Write($"Ctrl+Shift+F3: Halcyon Tower door moved to {Plugin.BuildingDoorScene.Value} {Fmt(p.Value)}");
            WorldSpawner.Respawn();
        }

        private static void PlacePhoneGuyHere()
        {
            Vector3? p = PlayerPos();
            if (p == null) return;
            Plugin.NpcScene.Value = SceneManager.GetActiveScene().name;
            Plugin.NpcPosition.Value = p.Value;
            ModLog.Write($"Ctrl+Shift+F4: phone guy moved to {Plugin.NpcScene.Value} {Fmt(p.Value)}");
            OverheardCall.Respawn();
        }

        private static void ReloadAndGoToDoor()
        {
            Plugin.Instance.Config.Reload();
            ModLog.Write("Ctrl+F10: config reloaded.");
            OverheardCall.Respawn();
            WorldSpawner.Respawn();

            if (SceneManager.GetActiveScene().name != Plugin.BuildingDoorScene.Value || Plugin.BuildingDoorPosition.Value == Vector3.zero)
            {
                ModLog.Write($"Halcyon Tower is not in this scene (it is in {Plugin.BuildingDoorScene.Value}).");
                return;
            }
            Teleport(Plugin.BuildingDoorPosition.Value + new Vector3(0f, -1.5f, 0f));
        }

        private static void Teleport(Vector3 pos)
        {
            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) return;
            GameObject go = player.gameObject;

            var disabled = new List<Behaviour>();
            foreach (Behaviour b in go.GetComponents<Behaviour>())
            {
                if (b != null && b.enabled && b.GetType().Name == "FollowerEntity") { b.enabled = false; disabled.Add(b); }
            }
            CharacterController cc = go.GetComponent<CharacterController>();
            bool ccOn = cc != null && cc.enabled;
            if (ccOn) cc.enabled = false;

            go.transform.position = pos;

            if (ccOn) cc.enabled = true;
            ModRunner.Run(ReEnable(disabled));
            ModLog.Write($"Player moved to {Fmt(pos)}.");
        }

        private static System.Collections.IEnumerator ReEnable(List<Behaviour> list)
        {
            yield return null;
            foreach (Behaviour b in list) if (b != null) b.enabled = true;
        }

        private static void CheckGameBinds()
        {
            if (Entity.GetPlayer<PlayerController>() == null) return;
            bindsChecked = true;
            try
            {
                var used = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (InputAction action in InputSystem.ListEnabledActions())
                    foreach (InputBinding b in action.bindings)
                    {
                        string path = b.effectivePath;
                        if (string.IsNullOrEmpty(path) || !path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase)) continue;
                        string key = path.Substring("<Keyboard>/".Length);
                        if (!used.ContainsKey(key)) used[key] = action.name;
                    }

                var conflicts = new List<string>();
                foreach (Key k in ModKeys)
                {
                    string name = Keyboard.current[k].name;
                    if (used.TryGetValue(name, out string act)) conflicts.Add($"{name.ToUpper()} = {act}");
                }
                ModLog.Write(conflicts.Count == 0
                    ? "Debug keys do not conflict with the game."
                    : "The game also uses these debug keys: " + string.Join(", ", conflicts));
            }
            catch (Exception e) { ModLog.Write("Key check failed: " + e.Message); }
        }
    }
}
