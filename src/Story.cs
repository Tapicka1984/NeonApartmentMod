using System;
using System.Collections.Generic;
using System.Globalization;
using Asuna.CharManagement;
using Asuna.Dialogues;
using UnityEngine;

namespace NeonApartmentMod
{
    public static class Story
    {
        public class Choice
        {
            public string Text;
            public string[] Then;
            public Action OnChosen;
        }

        public static Dialogue Play(string[] lines, string speakerName, Character speaker = null,
            List<Choice> choices = null, Action onEnd = null)
        {
            var all = new List<DialogueLine>();
            for (int i = 0; i < lines.Length; i++)
                all.Add(Line("l" + i, lines[i], i + 1 < lines.Length ? "l" + (i + 1) : "", speakerName, speaker));

            if (choices != null && all.Count > 0)
            {
                DialogueLine last = all[all.Count - 1];
                for (int c = 0; c < choices.Count; c++)
                {
                    Choice ch = choices[c];
                    string[] then = ch.Then ?? Array.Empty<string>();
                    var choice = new DialogueChoice
                    {
                        ChoiceID = "c" + c,
                        Text = Format(ch.Text),
                        TargetID = then.Length > 0 ? $"c{c}_0" : ""
                    };
                    if (ch.OnChosen != null) choice.OnChosen.AddListener(() => ch.OnChosen());
                    last.persistentChoices.Add(choice);

                    for (int i = 0; i < then.Length; i++)
                        all.Add(Line($"c{c}_{i}", then[i], i + 1 < then.Length ? $"c{c}_{i + 1}" : "", speakerName, speaker));
                }
            }

            Dialogue d = ScriptableObject.CreateInstance<Dialogue>();
            d.name = "TappyApartment_Dialogue";
            d.IgnoreLocalization = true;
            d.Lines.AddRange(all);
            d.OnDialogueEnd.AddListener(() =>
            {
                try { onEnd?.Invoke(); }
                catch (Exception e) { ModLog.Write("Error after dialogue: " + e); }
                UnityEngine.Object.Destroy(d);
            });
            d.Play();
            return d;
        }

        public static Dialogue Thought(string text, Action onEnd = null) =>
            Play(new[] { "@Thought:" + text }, Texts.ZoeyName, Character.Player, null, onEnd);

        private static DialogueLine Line(string id, string text, string next, string speakerName, Character speaker)
        {
            string name = speakerName;
            Character character = speaker;

            if (text.StartsWith("@Zoey:", StringComparison.Ordinal))
            {
                text = text.Substring(6);
                name = Texts.ZoeyName;
                character = Character.Player;
            }
            else if (text.StartsWith("@Thought:", StringComparison.Ordinal))
            {
                text = "<i>" + text.Substring(9) + "</i>";
                name = Texts.ZoeyName;
                character = Character.Player;
            }

            return new DialogueLine
            {
                LineID = id,
                Text = Format(text),
                NextID = next,
                TextColor = Color.white,
                DisplaySpriteInTextbox = character != null,
                Character = character,
                NameOverride = name,
                Speaker = name,
                BrowExpression = "Idle",
                EyeExpression = "Idle",
                MouthExpression = "Idle"
            };
        }

        public static string Format(string text) =>
            text.Replace("{price}", Plugin.ApartmentPrice.Value.ToString("N0", new CultureInfo("de-DE")));
    }
}
