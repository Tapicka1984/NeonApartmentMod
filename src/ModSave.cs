using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ANToolkit.Save;
using UnityEngine;
using UnityEngine.Events;

namespace NeonApartmentMod
{
    public enum QuestStage
    {
        NotStarted = 0,
        OverheardCall = 1,
        FoundBuilding = 2,
        OwnsApartment = 3
    }

    [Serializable]
    public class ModSaveData
    {
        public int Version = 1;
        public string ParentSave = "";
        public int Stage;
        public bool MissionStarted;
        public bool InApartment;
        public int SleptTimes;
    }

    public static class ModSave
    {
        private const string LegacyKeyPrefix = "TappyApartment";

        public static ModSaveData Current { get; private set; } = new ModSaveData();

        public static readonly UnityEvent OnModStateLoaded = new UnityEvent();

        private static string Dir => Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "saves");

        public static QuestStage Stage
        {
            get => (QuestStage)Current.Stage;
            set { Current.Stage = (int)value; ModLog.Write("Quest stage: " + value); }
        }

        public static void Init()
        {
            Directory.CreateDirectory(Dir);

            SaveManager.PreNewGameStarted.AddListener(t =>
            {
                Current = new ModSaveData { ParentSave = t?.Name ?? "" };
                ModLog.Write("New game, empty mod state.");
            });

            SaveManager.PreGameLoaded.AddListener(t =>
            {
                Current = Read(t?.Name);
                ModLog.Write($"Loaded save '{t?.Name}', quest stage {Stage}.");
            });

            SaveManager.PostGameLoaded.AddListener(() =>
            {
                RemoveLegacyKeysFromParent();
                OnModStateLoaded.Invoke();
            });

            SaveManager.OnSaveWrite.AddListener(t =>
            {
                if (t != null) Write(t.Name);
            });

            SaveManager.OnSaveDelete.AddListener(name =>
            {
                try { File.Delete(PathFor(name)); } catch {  }
            });
        }

        public static void ResetCurrent()
        {
            Current = new ModSaveData { ParentSave = Current.ParentSave };
            OnModStateLoaded.Invoke();
        }

        private static ModSaveData Read(string saveName)
        {
            try
            {
                string path = PathFor(saveName);
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<ModSaveData>(File.ReadAllText(path));
                    if (data != null) return data;
                }
            }
            catch (Exception e) { ModLog.Write("Could not load the mod save: " + e.Message); }

            return new ModSaveData { ParentSave = saveName ?? "" };
        }

        private static void Write(string saveName)
        {
            try
            {
                Current.ParentSave = saveName;
                File.WriteAllText(PathFor(saveName), JsonUtility.ToJson(Current, true));
                ModLog.Write($"Mod state saved for '{saveName}'.");
            }
            catch (Exception e) { ModLog.Write("Could not write the mod save: " + e.Message); }
        }

        private static string PathFor(string saveName)
        {
            string safe = string.IsNullOrEmpty(saveName) ? "_default" : saveName;
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            return Path.Combine(Dir, safe + ".json");
        }

        private static void RemoveLegacyKeysFromParent()
        {
            SaveTable parent = SaveManager.GetCurrentSaveAsSaveTable();
            if (parent == null) return;

            List<string> legacy = parent.Keys.Where(k => k.StartsWith(LegacyKeyPrefix, StringComparison.Ordinal)).ToList();
            foreach (string k in legacy) parent.Remove(k);

            if (legacy.Count > 0)
                ModLog.Write($"Removed {legacy.Count} old mod keys from the game save.");
        }
    }
}
