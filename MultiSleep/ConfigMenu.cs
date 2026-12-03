using System;
using StardewModdingAPI;

namespace MultiSleep
{
    public interface IGenericModConfigMenuApi
    {
        void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);
        void AddNumberOption(IManifest mod, Func<int> getValue, Action<int> setValue, Func<string> name, Func<string>? tooltip = null, int? min = null, int? max = null, int? interval = null, Func<int, string>? formatValue = null, string? fieldId = null);
    }

    internal static class ConfigMenu
    {
        public static void TryRegister(IModHelper helper, IManifest manifest, ModConfig config, Action resetConfig, Action saveConfig)
        {
            var api = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (api == null)
                return;

            try
            {
                api.Register(
                    mod: manifest,
                    reset: resetConfig,
                    save: saveConfig
                );

                api.AddNumberOption(
                    mod: manifest,
                    name: () => "Cost Per Day",
                    tooltip: () => "Gold cost for each slept day (0 to disable).",
                    min: 0,
                    max: 1000,
                    interval: 10,
                    getValue: () => config.CostPerDay,
                    setValue: value => config.CostPerDay = Math.Max(0, value),
                    formatValue: value => $"{value}g"
                );

                api.AddNumberOption(
                    mod: manifest,
                    name: () => "Delay Between Days (s)",
                    tooltip: () => "Delay in seconds between each day (0 to 30).",
                    min: 0,
                    max: 30,
                    interval: 1,
                    getValue: () => config.DelayBetweenDaysSeconds,
                    setValue: value => config.DelayBetweenDaysSeconds = Math.Clamp(value, 0, 30),
                    formatValue: value => $"{value}s"
                );
            }
            catch
            {
                // Abaikan jika signature API GMCM di versi tersebut berbeda
            }
        }
    }
}
