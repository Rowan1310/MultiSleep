
using System;
using HarmonyLib;
using StardewValley;

namespace MultiSleep
{
    internal static class BedMenuPatch
    {
        private static MultiSleepManager? _manager;
        private static string? _pendingAction;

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
                new Response("SpecialDate", "Next Birthday / Festival / Wedding"),
                new Response("Cancel", "Cancel")
            };

            dialogKey = "MultiSleepMenu";
        }

        private static bool BeforeAnswerDialogue(
            string questionAndAnswer,
            string[] questionParams,
            ref bool __result)
        {
            // Confirmation dialogue.
            if (questionAndAnswer.StartsWith(
                "MultiSleepConfirm_",
                StringComparison.Ordinal))
            {
                string answer = questionAndAnswer.Substring(
                    "MultiSleepConfirm_".Length);

                string? action = _pendingAction;
                _pendingAction = null;

                if (answer == "Yes" && action != null)
                {
                    StartSelectedSleep(action);
                }

                __result = true;
                return false;
            }

            // Main MultiSleep menu.
            if (!questionAndAnswer.StartsWith(
                "MultiSleepMenu_",
                StringComparison.Ordinal))
            {
                return true;
            }

            string selectedAction = questionAndAnswer.Substring(
                "MultiSleepMenu_".Length);

            if (selectedAction == "Cancel")
            {
                _pendingAction = null;
                __result = true;
                return false;
            }

            // One Day: start sleeping immediately without confirmation.
            if (selectedAction == "OneDay")
            {
                _pendingAction = null;
                StartSelectedSleep(selectedAction);

                __result = true;
                return false;
            }

            // Other options still require confirmation.
            _pendingAction = selectedAction;

            string confirmationText = selectedAction switch
            {
                "SevenDays" =>
                    "Are you sure you want to sleep for 7 days?",

                "TwentyEightDays" =>
                    "Are you sure you want to sleep for 28 days?",

                "SpecialDate" =>
                    "Continue sleeping until the next birthday, festival, or wedding?",

                _ => "Are you sure you want to continue?"
            };

            Response[] confirmationChoices =
            {
                new Response("Yes", "Yes"),
                new Response("No", "No")
            };

            Game1.currentLocation.createQuestionDialogue(
                confirmationText,
                confirmationChoices,
                "MultiSleepConfirm",
                null);

            __result = true;
            return false;
        }

        private static void StartSelectedSleep(string action)
        {
            switch (action)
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
            }
        }
    }
}
