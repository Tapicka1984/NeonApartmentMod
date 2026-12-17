using System;
using ANToolkit;
using ANToolkit.Save;
using ANToolkit.UI;
using Asuna.CharManagement;
using Asuna.Dialogues;
using Asuna.Weather;
using NeonNights.Minigames;
using UnityEngine.Events;

namespace NeonApartmentMod
{
    public static class ApartmentServices
    {
        public static int WakeUpHour = 8;

        public static void Sleep(Action onDone = null)
        {
            Popup.Create(new PopupData
            {
                Message = Texts.SleepQuestion,
                YesLabel = Texts.SleepYes,
                NoLabel = Texts.SleepNo,
                OnYes = () => DoSleep(onDone),
                OnNo = () => onDone?.Invoke()
            });
        }

        private static void DoSleep(Action onDone)
        {
            EZFade fade = ScreenFade.FadeOut(0.8f);
            fade.OnFadedIn.AddListener(Once(fade.OnFadedIn, () =>
            {
                if (DNCTime.Instance != null)
                    DNCTime.Instance.SetTime(WakeUpHour, 0, 0, forceEvents: true);

                ModSave.Current.SleptTimes++;
                SaveManager.SaveGame();

                ScreenFade.FadeIn(0.8f, fade);
                Dialogue.CreateSimple(Texts.WokeUp, Character.Player, "Idle", Texts.ZoeyName).PlayAsPopup();
                onDone?.Invoke();
            }));
        }

        public static void Shower(Action onDone = null)
        {
            UnityAction handler = null;
            handler = () =>
            {
                ShowerManager.OnShowerComplete.RemoveListener(handler);
                onDone?.Invoke();
            };
            ShowerManager.OnShowerComplete.AddListener(handler);
            ShowerManager.Create(rounds: 2, canCancel: true, playMusic: true);
        }

        private static UnityAction Once(UnityEvent ev, Action action)
        {
            UnityAction wrapper = null;
            wrapper = () =>
            {
                ev.RemoveListener(wrapper);
                action();
            };
            return wrapper;
        }
    }
}
