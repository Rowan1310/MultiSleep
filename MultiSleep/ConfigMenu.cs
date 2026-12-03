using System;
using StardewModdingAPI;

namespace MultiSleep
{
    internal static class ConfigMenu
    {
        public static void TryRegister(IModHelper helper, object manifest, ModConfig config, Action resetConfig, Action saveConfig)
        {
            var api = helper.ModRegistry.GetApi<dynamic>("spacechase0.GenericModConfigMenu");
            if (api == null)
                return;

            try
            {
                api.Register(
                    manifest,
                    resetConfig,
                    saveConfig
                );

                api.AddNumberOption(
                    manifest,
                    (Func<int>)(() => config.CostPerDay),
                    (Action<int>)(value => config.CostPerDay = Math.Max(0, value)),
                    (Func<string>)(() => "Cost Per Day"),
                    (Func<string>)(() => "Gold cost for each slept day (0 to disable)."),
                    0,
                    1000,
                    10,
                    (Func<int, string>)(value => $"{value}g")
                );

                api.AddNumberOption(
                    manifest,
                    (Func<int>)(() => config.DelayBetweenDaysSeconds),
                    (Action<int>)(value => config.DelayBetweenDaysSeconds = Math.Clamp(value, 0, 30)),
                    (Func<string>)(() => "Delay Between Days (s)"),
                    (Func<string>)(() => "Delay in seconds between each day (0 to 30)."),
                    0,
                    30,
                    1,
                    (Func<int, string>)(value => $"{value}s")
                );
            }
            catch
            {
                // Abaikan jika versi API GMCM di perangkat berbeda
            }
        }
    }
}
