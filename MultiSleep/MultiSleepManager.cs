using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace MultiSleep
{
    public class MultiSleepManager
    {
        private readonly IMonitor _monitor;
        private readonly IModHelper _helper;
        private readonly Func<ModConfig> _getConfig;

        private int _remainingDays;
        private double _delayTimerSeconds;
        private bool _waitingForDelay;

        public bool IsActive => _remainingDays > 0 || _waitingForDelay;

        public MultiSleepManager(IMonitor monitor, IModHelper helper, Func<ModConfig> getConfig)
        {
            _monitor = monitor;
            _helper = helper;
            _getConfig = getConfig;
        }

        public void StartMultiSleep(int totalDays)
        {
            if (totalDays <= 0)
                return;

            var config = _getConfig();
            int cost = Math.Max(0, config.CostPerDay);

            if (cost > 0 && Game1.player.Money < cost)
            {
                Game1.addHUDMessage(new HUDMessage($"Not enough gold for MultiSleep ({cost}g/day).", HUDMessage.error_type));
                Stop();
                return;
            }

            if (cost > 0)
                Game1.player.Money -= cost;

            // totalDays - 1 karena hari berjalan saat ini akan langsung dihitung saat tidur pertama kali
            _remainingDays = Math.Max(0, totalDays - 1);
            _waitingForDelay = false;
            _delayTimerSeconds = 0;

            TriggerSleepNow();
        }

        public void Stop()
        {
            _remainingDays = 0;
            _waitingForDelay = false;
            _delayTimerSeconds = 0;
        }

        public void OnDayStarted()
        {
            if (_remainingDays <= 0)
            {
                Stop();
                return;
            }

            var config = _getConfig();
            int delay = Math.Clamp(config.DelayBetweenDaysSeconds, 0, 30);

            if (delay > 0)
            {
                _waitingForDelay = true;
                _delayTimerSeconds = delay;
            }
            else
            {
                ConsumeDayAndSleep();
            }
        }

        public void OnUpdateTicked(UpdateTickedEventArgs e)
        {
            if (!_waitingForDelay)
                return;

            // Tunggu sampai layar transisi hari baru selesai agar tidak bertabrakan dengan save/fade
            if (Game1.fadeToBlack || Game1.newDay)
                return;

            _delayTimerSeconds -= e.Ticks / 60.0;
            if (_delayTimerSeconds <= 0)
            {
                _waitingForDelay = false;
                _delayTimerSeconds = 0;
                ConsumeDayAndSleep();
            }
        }

        public void OnRenderedHud(RenderedHudEventArgs e)
        {
            if (!_waitingForDelay)
                return;

            int secondsLeft = Math.Max(1, (int)Math.Ceiling(_delayTimerSeconds));
            string text = $"MultiSleep: next day in {secondsLeft}s ({_remainingDays} day(s) left)";
            Vector2 pos = new Vector2(32, 140);

            e.SpriteBatch.DrawString(Game1.dialogueFont, text, pos + new Vector2(2, 2), Color.Black);
            e.SpriteBatch.DrawString(Game1.dialogueFont, text, pos, Color.White);
        }

        private void ConsumeDayAndSleep()
        {
            if (_remainingDays <= 0)
            {
                Stop();
                return;
            }

            var config = _getConfig();
            int cost = Math.Max(0, config.CostPerDay);

            if (cost > 0 && Game1.player.Money < cost)
            {
                Game1.addHUDMessage(new HUDMessage($"MultiSleep stopped: ran out of gold ({cost}g/day).", HUDMessage.error_type));
                Stop();
                return;
            }

            if (cost > 0)
                Game1.player.Money -= cost;

            _remainingDays--;
            TriggerSleepNow();
        }

        private void TriggerSleepNow()
        {
            try
            {
                GameLocation location = Game1.currentLocation ?? Game1.getFarm();
                var startSleep = _helper.Reflection.GetMethod(location, "startSleep", required: false);
                if (startSleep != null)
                {
                    startSleep.Invoke();
                    return;
                }

                // Fallback jika lokasi saat ini bukan Farmhouse/Cabin
                var farmHouse = Game1.getLocationFromName("FarmHouse");
                var fallbackSleep = farmHouse != null ? _helper.Reflection.GetMethod(farmHouse, "startSleep", required: false) : null;
                if (fallbackSleep != null)
                {
                    fallbackSleep.Invoke();
                }
                else
                {
                    _monitor.Log("Could not find startSleep method on current location or FarmHouse.", LogLevel.Warn);
                    Stop();
                }
            }
            catch (Exception ex)
            {
                _monitor.Log($"Failed to trigger sleep: {ex}", LogLevel.Error);
                Stop();
            }
        }
    }
}
