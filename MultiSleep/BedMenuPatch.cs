
using System;
using HarmonyLib;
using StardewValley;

namespace MultiSleep
{
    internal static class BedMenuPatch
    {
        private static MultiSleepManager? _manager;

        public static void Apply(
            Harmony harmony,
            MultiSleepManager manager)
        {
            _manager = manager;

            var createQuestionMethod = AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.createQuestionDialogue),
                new Type[]
                {
                    typeof(string),
                    typeof(Response[]),
                    typeof(string),
                    typeof(StardewValley.Object)
                });

            var answerMethod = AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.answerDialogueAction));

            harmony.Patch(
                createQuestionMethod,
                prefix: new HarmonyMethod(
                    typeof(BedMenuPatch),
                    nameof(BeforeCreateQuestion)));

            harmony.Patch(
                answerMethod,
                prefix: new HarmonyMethod(
                    typeof(BedMenuPatch),
                    nameof(BeforeAnswerDialogue)));
        }

        private static void BeforeCreateQuestion(
            ref string question,
            ref Response[] answerChoices,
            ref string dialogKey,
            StardewValley.Object actionObject)
        {
            if (dialogKey != "Sleep")
                return;

            question = "How long would you like to sleep?";

            answerChoices = new Response[]
            {
                new Response("OneDay", "1 Day"),
                new Response("SevenDays", "7 Days"),
                new Response("TwentyEightDays", "28 Days"),
                new Response("SpecialDate", "Next Special Date"),
                new Response("Cancel", "Cancel")
            };

            dialogKey = "MultiSleepMenu";
        }

        private static bool BeforeAnswerDialogue(
            string questionAndAnswer,
            string[] questionParams,
            ref bool __result)
        {
            if (!questionAndAnswer.StartsWith(
                "MultiSleepMenu_",
                StringComparison.Ordinal))
            {
                return true;
            }

            string answer = questionAndAnswer.Substring(
                "MultiSleepMenu_".Length);

            switch (answer)
            {
                case "OneDay":
                    _manager?.StartMultiSleep(1);
                    break;

                case "SevenDays":
                    _manager?.StartMultiSleep(7);
                    break;

                case "TwentyEightDays":
                    _manager?.StartMultiSleep(28);
                    break;

                case "SpecialDate":
                    _manager?.StartUntilNextSpecialDate();
                    break;

                case "Cancel":
                    break;
            }

            __result = true;
            return false;
        }
    }
}
