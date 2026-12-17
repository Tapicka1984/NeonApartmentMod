using System;
using System.Collections.Generic;
using ANToolkit;
using ANToolkit.Controllers;
using Asuna.CharManagement;
using Asuna.Trading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonApartmentMod
{
    public static class WorldSpawner
    {
        private static GameObject door;
        private static GameObject sign;
        private static bool noticeShown;

        public static GameObject Door => door;

        public static void OnSceneLoaded(Scene scene)
        {
            door = null;
            sign = null;
            noticeShown = false;
            if (scene.name == Plugin.BuildingDoorScene.Value && Plugin.BuildingDoorPosition.Value != Vector3.zero)
            {
                Vector3 dp = Plugin.BuildingDoorPosition.Value;
                door = SpawnBuildingDoor(new Vector3(dp.x + Plugin.DoorVisualOffset.Value.x, dp.y + 0.3f, dp.z));
                try { sign = HalcyonSign.Create(Plugin.BuildingDoorPosition.Value); }
                catch (Exception e) { ModLog.Write("Could not create the sign: " + e); }
                ModRunner.Run(SpawnDoorVisualDelayed(Plugin.BuildingDoorPosition.Value));
            }
        }

        private static System.Collections.IEnumerator SpawnDoorVisualDelayed(Vector3 pos)
        {
            yield return null;
            try { HalcyonDoorVisual.Create(pos); }
            catch (Exception e) { ModLog.Write("Could not create the door: " + e); }
        }

        public static void Respawn()
        {
            if (door != null) UnityEngine.Object.Destroy(door);
            if (sign != null) UnityEngine.Object.Destroy(sign);
            HalcyonDoorVisual.Destroy();
            OnSceneLoaded(SceneManager.GetActiveScene());
        }

        public static void Tick()
        {
            if (door == null || noticeShown || ModSave.Stage != QuestStage.OverheardCall) return;
            if (OverheardCall.IsRunning || Asuna.Dialogues.DialogueManager.IsInDialogue) return;

            PlayerController player = Entity.GetPlayer<PlayerController>();
            if (player == null) return;

            if (((Vector2)(player.transform.position - door.transform.position)).magnitude <= Plugin.BuildingNoticeRadius.Value)
            {
                noticeShown = true;
                MarkFound();
            }
        }

        private static void MarkFound()
        {
            if (ModSave.Stage >= QuestStage.FoundBuilding) return;
            ModSave.Stage = QuestStage.FoundBuilding;
            ApartmentMission.CompleteFind();
            ShowFoundNotice();
        }

        internal static void ShowFoundNotice()
        {
            try { ImportantNotification.Create(Texts.FoundNotice); }
            catch (Exception e) { ModLog.Write("Notification: " + e.Message); }
            ModLog.Write("Halcyon Tower found.");
        }

        public static GameObject SpawnBuildingDoor(Vector3 position)
        {
            return CreateInteractable("TappyApartment_HalcyonDoor", position, new Vector3(1.4f, 1.8f, 1f),
                InteractionType.Door, it =>
                {
                    switch (ModSave.Stage)
                    {
                        case QuestStage.NotStarted:
                            Story.Thought(Texts.DoorLocked, it.InteractionFinished);
                            break;
                        case QuestStage.OverheardCall:
                        case QuestStage.FoundBuilding:
                            MarkFound();
                            OfferRent(it.InteractionFinished);
                            break;
                        default:
                            it.InteractionFinished();
                            ApartmentScene.Enter();
                            break;
                    }
                });
        }

        public static void OfferRent(Action onEnd = null)
        {
            int price = Plugin.ApartmentPrice.Value;
            bool canPay = CurrencyHelper.CanPay(price);

            var choices = new List<Story.Choice>
            {
                new Story.Choice
                {
                    Text = Texts.ChoiceRent,
                    Then = new[] { canPay ? Texts.Rented : Texts.NotEnoughMoney },
                    OnChosen = () =>
                    {
                        if (!canPay) return;
                        if (CurrencyHelper.Pay(price, Character.Player))
                        {
                            ModSave.Stage = QuestStage.OwnsApartment;
                            ApartmentMission.CompleteRent();
                            HalcyonDoorVisual.Refresh();
                        }
                        else ModLog.Write("Payment failed.");
                    }
                },
                new Story.Choice { Text = Texts.ChoiceLater }
            };

            Story.Play(Texts.RentSign, Texts.ZoeyName, Character.Player, choices, onEnd);
        }

        internal static GameObject CreateInteractable(string name, Vector3 position, Vector3 size,
            InteractionType type, Action<Interactable> onInteract)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.position = position;

            Interactable template = UnityEngine.Object.FindObjectOfType<Interactable>();
            if (template != null) go.layer = template.gameObject.layer;
            else ModLog.Write($"{name}: no Interactable in the scene, using the default layer.");

            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.isTrigger = true;

            var interactable = go.AddComponent<Interactable>();
            interactable.TypeOfInteraction = type;
            interactable.ShowFeelerIcon = true;
            interactable.MaxDistance = 2.5f;
            interactable.LookAtInteracter = false;
            interactable.Interacted.AddListener(() =>
            {
                try { onInteract(interactable); }
                catch (Exception e)
                {
                    ModLog.Write($"{name}: interaction error: {e}");
                    interactable.InteractionFinished();
                }
            });

            go.SetActive(true);
            ModLog.Write($"Created {name} at {position}.");
            return go;
        }
    }
}
