using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "cz.tappy.neonapartment";
        public const string Name = "Neon Apartment Mod";
        public const string Version = "0.4.6";

        internal static Plugin Instance;
        internal static ManualLogSource Log;

        internal static ConfigEntry<int> ApartmentPrice;
        internal static ConfigEntry<string> NpcScene;
        internal static ConfigEntry<Vector3> NpcPosition;
        internal static ConfigEntry<Vector3> TriggerPosition;
        internal static ConfigEntry<float> TriggerRadius;
        internal static ConfigEntry<string> BuildingDoorScene;
        internal static ConfigEntry<Vector3> BuildingDoorPosition;
        internal static ConfigEntry<float> BuildingNoticeRadius;
        internal static ConfigEntry<bool> ShowArrow;
        internal static ConfigEntry<Vector3> SignOffset;
        internal static ConfigEntry<float> SignSize;
        internal static ConfigEntry<bool> DoorVisual;
        internal static ConfigEntry<Vector3> DoorVisualOffset;
        internal static ConfigEntry<Vector3> DoorVisualSize;
        internal static ConfigEntry<bool> HideMural;
        internal static ConfigEntry<string> HostScene;
        internal static ConfigEntry<string> HostSceneKeepRoots;
        internal static ConfigEntry<Vector3> ApartmentSpawnPosition;
        internal static ConfigEntry<float> ApartmentBrightness;
        internal static ConfigEntry<float> LampBrightness;
        internal static ConfigEntry<float> ApartmentZoomMin;
        internal static ConfigEntry<float> ApartmentZoomMax;
        internal static ConfigEntry<bool> DebugKeys;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            ApartmentPrice = Config.Bind("Quest", "ApartmentPrice", 17000,
                "Apartment price in game money.");

            NpcScene = Config.Bind("Quest", "NpcScene", "NC_Z2_Residential_District",
                "Scene with the guy on the phone.");
            NpcPosition = Config.Bind("Quest", "NpcPosition", new Vector3(22.13f, 3.0f, 0f),
                "Where the guy on the phone stands.");
            TriggerPosition = Config.Bind("Quest", "TriggerPosition", new Vector3(0f, 0f, 0f),
                "Where the scene starts. 0,0,0 = next to the guy.");
            TriggerRadius = Config.Bind("Quest", "TriggerRadius", 6f,
                "How close Zoey has to be to start the scene.");

            BuildingDoorScene = Config.Bind("Building", "DoorScene", "NC_Z2_Residential_District",
                "Scene with the Halcyon Tower entrance.");
            BuildingDoorPosition = Config.Bind("Building", "DoorPosition", new Vector3(13.55f, 18.04f, 0f),
                "Position of the Halcyon Tower entrance.");
            BuildingNoticeRadius = Config.Bind("Building", "NoticeRadius", 4f,
                "How close Zoey has to be to notice the building.");
            ShowArrow = Config.Bind("Building", "ShowArrow", true,
                "Show an arrow to Halcyon Tower until Zoey finds it.");
            SignOffset = Config.Bind("Building", "SignOffset", new Vector3(-0.72f, 3.75f, 0f),
                "Neon sign offset from the entrance.");
            SignSize = Config.Bind("Building", "SignSize", 5.5f,
                "Neon sign size.");
            DoorVisual = Config.Bind("Building", "DoorVisual", true,
                "Show a door on the building.");
            DoorVisualOffset = Config.Bind("Building", "DoorVisualOffset", new Vector3(-0.72f, 1.05f, 0f),
                "Door offset from the entrance (bottom center).");
            DoorVisualSize = Config.Bind("Building", "DoorVisualSize", new Vector3(2.75f, 2.3f, 0f),
                "Door width (x) and height (y). 0 = original size.");
            HideMural = Config.Bind("Building", "HideMural", true,
                "Hide the graffiti behind the door.");

            HostScene = Config.Bind("Apartment", "HostScene", "NC_Z2_Residential_HighTide_Floor2",
                "Game scene the apartment is built in.");
            HostSceneKeepRoots = Config.Bind("Apartment", "HostSceneKeepRoots", "",
                "Root objects of the host scene to keep visible, separated by commas.");
            ApartmentSpawnPosition = Config.Bind("Apartment", "SpawnPosition", new Vector3(0f, 0f, 0f),
                "Where Zoey appears if the layout has no spawn marker.");
            ApartmentBrightness = Config.Bind("Apartment", "Brightness", 0.4f,
                "Apartment brightness. 0 = value from layout.json. " +
                "In the apartment: Ctrl + numpad +/- or Ctrl + PageUp/PageDown.");
            LampBrightness = Config.Bind("Apartment", "LampBrightness", 1f,
                "Lamp brightness multiplier. In the apartment: Ctrl + Shift + numpad +/- or Ctrl + Shift + PageUp/PageDown.");
            ApartmentZoomMin = Config.Bind("Apartment", "CameraZoomMin", 6f,
                "Closest camera zoom in the apartment (game default 2).");
            ApartmentZoomMax = Config.Bind("Apartment", "CameraZoomMax", 11f,
                "Farthest camera zoom in the apartment (game default 5).");

            DebugKeys = Config.Bind("Debug", "EnableDebugKeys", false,
                "Ctrl+F3 = log position, Ctrl+Shift+F3 = move the entrance here, Ctrl+F4 = play the phone call here, " +
                "Ctrl+Shift+F4 = move the phone guy here, Ctrl+F5 = use the door, Ctrl+F8 = sleep, " +
                "Ctrl+F9 = shower, Ctrl+F10 = reload config and go to the entrance, Ctrl+F11 = reset the quest in this save.");

            new Harmony(Guid).PatchAll();

            ModSave.Init();
            ModSave.OnModStateLoaded.AddListener(ApartmentMission.RestoreFromModSave);

            SceneManager.sceneLoaded += OnSceneLoaded;
            ApartmentScene.Init();

            var runner = new GameObject("NeonApartmentMod_Runner");
            runner.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(runner);
            runner.AddComponent<ModRunner>();

            ModLog.Write($"{Name} {Version} loaded.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ModLog.Write($"Scene loaded: {scene.name}");
            OverheardCall.OnSceneLoaded(scene);
            WorldSpawner.OnSceneLoaded(scene);
            QuestArrow.OnSceneLoaded();
            ApartmentScene.OnSceneLoaded(scene);
        }
    }
}
