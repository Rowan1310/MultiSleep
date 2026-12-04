
using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MultiSleep
{
    public class ModEntry : Mod
    {
        private ModConfig _config = new();
        private MultiSleepManager? _manager;

        public override void Entry(IModHelper helper)
        {
            _config = helper.ReadConfig<ModConfig>();

            _manager = new MultiSleepManager(
                Monitor,
                helper,
                () => _config);

            var harmony = new Harmony(ModManifest.UniqueID);
            BedMenuPatch.Apply(harmony, _manager);

            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.RenderedHud += OnRenderedHud;
            helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;

            helper.ConsoleCommands.Add(
                "multisleep",
                "Sleep for multiple days. Usage: multisleep <days>",
                OnMultiSleepCommand);

            helper.ConsoleCommands.Add(
                "multisleep_stop",
                "Stop an active MultiSleep sequence.",
                OnStopMultiSleepCommand);
        }

        private void OnGameLaunched(
            object? sender,
            GameLaunchedEventArgs e)
        {
            ConfigMenu.TryRegister(
                Helper,
                ModManifest,
                _config,
                resetConfig: () =>
                {
                    _config = new ModConfig();
                    Helper.WriteConfig(_config);
                },
                saveConfig: () => Helper.WriteConfig(_config));
        }

        private void OnDayStarted(
            object? sender,
            DayStartedEventArgs e)
        {
            _manager?.OnDayStarted();
        }

        private void OnUpdateTicked(
            object? sender,
            UpdateTickedEventArgs e)
        {
            _manager?.OnUpdateTicked(e);
        }

        private void OnRenderedHud(
            object? sender,
            RenderedHudEventArgs e)
        {
            _manager?.OnRenderedHud(e);
        }

        private void OnReturnedToTitle(
            object? sender,
            ReturnedToTitleEventArgs e)
        {
            _manager?.Stop();
        }

        private void OnMultiSleepCommand(
            string command,
            string[] args)
        {
            if (!Context.IsWorldReady)
            {
                Monitor.Log(
                    "Load a save first.",
                    LogLevel.Warn);
                return;
            }

            if (args.Length == 0 ||
                !int.TryParse(args[0], out int days) ||
                days <= 0)
            {
                Monitor.Log(
                    "Usage: multisleep <days>",
                    LogLevel.Info);
                return;
            }

            _manager?.StartMultiSleep(days);
        }

        private void OnStopMultiSleepCommand(
            string command,
            string[] args)
        {
            _manager?.Stop();

            Monitor.Log(
                "MultiSleep stopped.",
                LogLevel.Info);
        }
    }
}
