using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace NeonApartmentMod
{
    internal class ModRunner : MonoBehaviour
    {
        internal static ModRunner Instance;

        private void Awake() => Instance = this;

        public static Coroutine Run(IEnumerator routine) => Instance != null ? Instance.StartCoroutine(routine) : null;

        private void Update()
        {
            Safe("phone call", OverheardCall.Tick);
            Safe("building", WorldSpawner.Tick);
            Safe("arrow", QuestArrow.Tick);
            Safe("apartment", ApartmentControls.Tick);
            if (Plugin.DebugKeys.Value) Safe("debug keys", DebugInput.Tick);
        }

        private void OnGUI()
        {
            try { Toast.Draw(); } catch {  }
        }

        private static readonly System.Collections.Generic.HashSet<string> logged = new System.Collections.Generic.HashSet<string>();
        private static void Safe(string what, Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                if (logged.Add(what + e.GetType().Name + e.Message)) ModLog.Write($"Error in Update ({what}): {e}");
            }
        }
    }

    internal static class ModLog
    {
        private static readonly string PathLog = System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "NeonApartmentMod.log");

        public static void Write(string msg)
        {
            try { File.AppendAllText(PathLog, $"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}"); }
            catch {  }
            Plugin.Log?.LogInfo(msg);
        }
    }
}
