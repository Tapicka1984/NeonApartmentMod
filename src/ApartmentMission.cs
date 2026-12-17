using System.Collections.Generic;
using Asuna.Missions;
using Asuna.NewMissions;
using HarmonyLib;
using UnityEngine;

namespace NeonApartmentMod
{
    public static class ApartmentMission
    {
        public const string MissionId = "TappyApartment_APlaceOfMyOwn";
        public const string TaskFindId = "TappyApartment_FindHalcyon";
        public const string TaskRentId = "TappyApartment_RentUnit4B";

        private static NewMission baseMission;
        private static NewTask baseFind;
        private static NewTask baseRent;

        private static void EnsureRegistered()
        {
            if (baseMission != null && MissionContainer.GetMission(MissionId) == baseMission) return;

            baseFind = ScriptableObject.CreateInstance<NewTask>();
            baseFind.name = TaskFindId;
            baseFind.DefaultDisplayName = Texts.TaskFind;

            baseRent = ScriptableObject.CreateInstance<NewTask>();
            baseRent.name = TaskRentId;
            baseRent.DefaultDisplayName = Story.Format(Texts.TaskRent);
            baseRent.PrerequisiteTasks.Add(baseFind);

            baseMission = ScriptableObject.CreateInstance<NewMission>();
            baseMission.name = MissionId;
            baseMission.DisplayName = Texts.MissionName;
            baseMission.Description = Texts.MissionDescription;
            baseMission.MainStoryPriority = 0;
            baseMission.Repeatable = false;

            var t = Traverse.Create(baseMission);
            t.Field("Tasks").SetValue(new List<NewTask> { baseFind, baseRent });
            t.Field("startTask").SetValue(baseFind);
            t.Field("locationScene").SetValue(Plugin.NpcScene.Value);
            baseMission.RefreshTasks();

            baseFind.Mission = baseMission;
            baseRent.Mission = baseMission;

            Object.DontDestroyOnLoad(baseMission);
            Object.DontDestroyOnLoad(baseFind);
            Object.DontDestroyOnLoad(baseRent);

            MissionContainer.GetMissions()[MissionId] = baseMission;
            MissionContainer.GetTasks()[TaskFindId] = baseFind;
            MissionContainer.GetTasks()[TaskRentId] = baseRent;
            ModLog.Write("Mission registered.");
        }

        private static NewMission Active
        {
            get
            {
                List<NewMission> list = NewMission.GetMissionsByID(MissionId);
                return list.Count > 0 ? list[list.Count - 1] : null;
            }
        }

        public static void Start()
        {
            EnsureRegistered();
            if (Active != null) return;
            NewMission.StartNewMission(baseMission);
            ModSave.Current.MissionStarted = true;
            ModLog.Write("Mission started.");
        }

        public static void CompleteFind() => CompleteTask(TaskFindId);

        public static void CompleteRent() => CompleteTask(TaskRentId);

        private static void CompleteTask(string taskId)
        {
            NewMission m = Active;
            if (m == null) return;
            foreach (NewTask task in m.GetTasksByID(taskId))
                if (task.Completion != TaskCompletion.Complete)
                    task.Completion = TaskCompletion.Complete;
        }

        public static void Abandon()
        {
            List<NewMission> list = NewMission.GetMissionsByID(MissionId);
            foreach (NewMission m in list) if (m != null) m.Remove();
            list.Clear();
        }

        public static void RestoreFromModSave()
        {
            if (!ModSave.Current.MissionStarted) return;
            EnsureRegistered();

            NewMission.CanRunEvents.Add("TappyApartmentRestore");
            try
            {
                if (Active == null) NewMission.StartNewMission(baseMission);
                QuestStage s = ModSave.Stage;
                if (s >= QuestStage.FoundBuilding) CompleteFind();
                if (s >= QuestStage.OwnsApartment) CompleteRent();
            }
            finally
            {
                NewMission.CanRunEvents.Remove("TappyApartmentRestore");
            }
            ModLog.Write("Mission restored from the mod save.");
        }

        [HarmonyPatch(typeof(NewMission), nameof(NewMission.SaveMissions))]
        private static class Patch_SaveMissions
        {
            private static Dictionary<string, List<NewMission>> Current =>
                Traverse.Create(typeof(NewMission)).Field("Current").GetValue<Dictionary<string, List<NewMission>>>();

            private static void Prefix(out List<NewMission> __state)
            {
                __state = null;
                var current = Current;
                if (current != null && current.TryGetValue(MissionId, out var ours))
                {
                    __state = ours;
                    current.Remove(MissionId);
                }
            }

            private static void Postfix(List<NewMission> __state)
            {
                if (__state != null) Current[MissionId] = __state;
            }
        }
    }
}
