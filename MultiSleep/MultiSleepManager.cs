
using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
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
        private long _lastUpdateTimestamp;
        private int _lastLoggedSecond = -1;
        private bool _waitingForDelay;

        public bool IsActive => _remainingDays > 0 || _waitingForDelay;

        public MultiSleepManager(
            IMonitor monitor,
            IModHelper helper,
            Func<ModConfig> getConfig)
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
            int delay = Math.Clamp(
                config.DelayBetweenDaysSeconds, 0, 30);

            if (cost > 0 && Game1.player.Money < cost)
            {
                Game1.addHUDMessage(
                    new HUDMessage(
                        $"Not enough gold for MultiSleep ({cost}g/day).",
                        HUDMessage.error_type));

                Stop();
                return;
            }

            if (cost > 0)
                Game1.player.Money -= cost;

            _remainingDays = Math.Max(0, totalDays - 1);
            _waitingForDelay = false;
            _delayTimerSeconds = 0;
            _lastUpdateTimestamp = 0;
            _lastLoggedSecond = -1;

            _monitor.Log(
                $"[MultiSleep] Start totalDays={totalDays}, " +
                $"remainingExtraDays={_remainingDays}, " +
                $"delayConfig={delay}s, costPerDay={cost}.",
                LogLevel.Info);

            TriggerSleepNow();
        }

        public void Stop()
        {
            _remainingDays = 0;
            _waitingForDelay = false;
            _delayTimerSeconds = 0;
            _lastUpdateTimestamp = 0;
            _lastLoggedSecond = -1;
        }

        public void OnDayStarted()
        {
            _monitor.Log(
                $"[MultiSleep] OnDayStarted fired. " +
                $"remainingExtraDays={_remainingDays}, " +
                $"waitingForDelay={_waitingForDelay}.",
                LogLevel.Info);

            if (_remainingDays <= 0)
            {
                Stop();
                return;
            }

            var config = _getConfig();

            int delay = Math.Clamp(
                config.DelayBetweenDaysSeconds, 0, 30);

            if (delay > 0)
            {
                _waitingForDelay = true;
                _delayTimerSeconds = delay;

                // Simpan waktu awal menggunakan Stopwatch.
                _lastUpdateTimestamp = Stopwatch.GetTimestamp();

                _lastLoggedSecond = -1;

                _monitor.Log(
                    $"[MultiSleep] Delay started: {delay}s " +
                    $"for {_remainingDays} remaining day(s).",
                    LogLevel.Info);
            }
            else
            {
                _monitor.Log(
                    "[MultiSleep] Delay is 0s, sleeping immediately for next day.",
                    LogLevel.Info);

                ConsumeDayAndSleep();
            }
        }

        public void OnUpdateTicked(UpdateTickedEventArgs e)
        {
            if (!_waitingForDelay)
                return;

            // e.Ticks adalah total tick, bukan selisih tick.
            // Stopwatch menghitung selisih waktu sebenarnya.
            long now = Stopwatch.GetTimestamp();

            double deltaSeconds =
                (now - _lastUpdateTimestamp) /
                (double)Stopwatch.Frequency;

            _lastUpdateTimestamp = now;

            if (deltaSeconds > 0)
                _delayTimerSeconds -= deltaSeconds;

            int secondsLeft = Math.Max(
                0,
                (int)Math.Ceiling(_delayTimerSeconds));

            if (secondsLeft != _lastLoggedSecond)
            {
                _lastLoggedSecond = secondsLeft;

                _monitor.Log(
                    $"[MultiSleep] Countdown: {secondsLeft}s left " +
                    $"(fadeToBlack={Game1.fadeToBlack}, " +
                    $"newDay={Game1.newDay}).",
                    LogLevel.Info);
            }

            if (_delayTimerSeconds <= 0)
            {
                _monitor.Log(
                    "[MultiSleep] Delay finished, triggering next day sleep.",
                    LogLevel.Info);

                _waitingForDelay = false;
                _delayTimerSeconds = 0;
                _lastUpdateTimestamp = 0;
                _lastLoggedSecond = -1;

                ConsumeDayAndSleep();
            }
        }

        public void OnRenderedHud(RenderedHudEventArgs e)
        {
            if (!_waitingForDelay)
                return;

            int secondsLeft = Math.Max(
                1,
                (int)Math.Ceiling(_delayTimerSeconds));

            string text =
                $"MultiSleep: next day in {secondsLeft}s " +
                $"({_remainingDays} day(s) left)";

            Vector2 pos = new Vector2(32, 140);

            e.SpriteBatch.DrawString(
                Game1.dialogueFont,
                text,
                pos + new Vector2(2, 2),
                Color.Black);

            e.SpriteBatch.DrawString(
                Game1.dialogueFont,
                text,
                pos,
                Color.White);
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
                Game1.addHUDMessage(
                    new HUDMessage(
                        $"MultiSleep stopped: ran out of gold ({cost}g/day).",
                        HUDMessage.error_type));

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
                GameLocation location =
                    Game1.currentLocation ?? Game1.getFarm();

                var startSleep =
                    _helper.Reflection.GetMethod(
                        location,
                        "startSleep",
                        required: false);

                if (startSleep != null)
                {
                    _monitor.Log(
                        $"[MultiSleep] Invoking startSleep on " +
                        $"{location.NameOrUniqueName}.",
                        LogLevel.Info);

                    startSleep.Invoke();
                    return;
                }

                var farmHouse =
                    Game1.getLocationFromName("FarmHouse");

                var fallbackSleep =
                    farmHouse != null
                        ? _helper.Reflection.GetMethod(
                            farmHouse,
                            "startSleep",
                            required: false)
                        : null;

                if (fallbackSleep != null)
                {
                    _monitor.Log(
                        "[MultiSleep] Invoking fallback startSleep on FarmHouse.",
                        LogLevel.Info);

                    fallbackSleep.Invoke();
                }
                else
                {
                    _monitor.Log(
                        "[MultiSleep] Could not find startSleep method " +
                        "on current location or FarmHouse.",
                        LogLevel.Warn);

                    Stop();
                }
            }
            catch (Exception ex)
            {
                _monitor.Log(
                    $"[MultiSleep] Failed to trigger sleep: {ex}",
                    LogLevel.Error);

                Stop();
            }
        }
    }
}
