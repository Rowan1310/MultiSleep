
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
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

            int cost = Math.Max(0, _getConfig().CostPerDay);

            if (cost > 0 && Game1.player.Money < cost)
            {
                Game1.addHUDMessage(new HUDMessage(
                    $"Not enough gold ({cost}g/day).",
                    HUDMessage.error_type));

                Stop();
                return;
            }

            if (cost > 0)
                Game1.player.Money -= cost;

            _remainingDays = totalDays - 1;
            _waitingForDelay = false;
            _delayTimerSeconds = 0;
            _lastUpdateTimestamp = 0;
            _lastLoggedSecond = -1;

            _monitor.Log(
                $"Starting MultiSleep for {totalDays} days.",
                LogLevel.Info);

            TriggerSleepNow();
        }

        public void StartUntilNextSpecialDate()
        {
            try
            {
                WorldDate currentDate = new WorldDate(Game1.Date);
                int daysUntilNextEvent = -1;

                var characterData = DataLoader.Characters(Game1.content);

                for (int offset = 1;
                     offset <= WorldDate.DaysPerYear;
                     offset++)
                {
                    WorldDate candidate = new WorldDate(currentDate);
                    candidate.TotalDays += offset;

                    bool isFestival = Utility.isFestivalDay(
                        candidate.DayOfMonth,
                        candidate.Season);

                    bool isBirthday = characterData.Values.Any(data =>
                    {
                        Type type = data.GetType();

                        object birthSeason = type
                            .GetProperty("BirthSeason")
                            ?.GetValue(data);

                        object birthDay = type
                            .GetProperty("BirthDay")
                            ?.GetValue(data);

                        if (birthSeason == null || birthDay == null)
                            return false;

                        return birthSeason.ToString() == candidate.Season.ToString()
                            && Convert.ToInt32(birthDay) == candidate.DayOfMonth;
                    });

                    bool isWedding =
                        Game1.player.friendshipData.Values.Any(friendship =>
                            friendship.WeddingDate != null &&
                            friendship.WeddingDate.TotalDays ==
                            candidate.TotalDays);

                    if (isFestival || isBirthday || isWedding)
                    {
                        daysUntilNextEvent = offset;
                        break;
                    }
                }

                if (daysUntilNextEvent <= 0)
                {
                    Game1.addHUDMessage(new HUDMessage(
                        "No upcoming special date found.",
                        HUDMessage.error_type));
                    return;
                }

                _monitor.Log(
                    $"Next special date in {daysUntilNextEvent} days.",
                    LogLevel.Info);

                StartMultiSleep(daysUntilNextEvent);
            }
            catch (Exception ex)
            {
                _monitor.Log(
                    $"Special date search failed: {ex}",
                    LogLevel.Error);

                Game1.addHUDMessage(new HUDMessage(
                    "Couldn't find the next special date.",
                    HUDMessage.error_type));
            }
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
            if (_remainingDays <= 0)
            {
                Stop();
                return;
            }

            int delay = Math.Clamp(
                _getConfig().DelayBetweenDaysSeconds, 0, 30);

            if (delay > 0)
            {
                _waitingForDelay = true;
                _delayTimerSeconds = delay;
                _lastUpdateTimestamp = Stopwatch.GetTimestamp();
                _lastLoggedSecond = -1;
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
                    $"MultiSleep countdown: {secondsLeft}s",
                    LogLevel.Trace);
            }

            if (_delayTimerSeconds <= 0)
            {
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
                $"MultiSleep: next day in {secondsLeft}s";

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

            int cost = Math.Max(0, _getConfig().CostPerDay);

            if (cost > 0 && Game1.player.Money < cost)
            {
                Game1.addHUDMessage(new HUDMessage(
                    $"MultiSleep stopped: insufficient gold ({cost}g/day).",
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

                var startSleep = _helper.Reflection.GetMethod(
                    location,
                    "startSleep",
                    required: false);

                if (startSleep != null)
                {
                    startSleep.Invoke();
                    return;
                }

                var farmHouse =
                    Game1.getLocationFromName("FarmHouse");

                var fallbackSleep = farmHouse != null
                    ? _helper.Reflection.GetMethod(
                        farmHouse,
                        "startSleep",
                        required: false)
                    : null;

                if (fallbackSleep != null)
                {
                    fallbackSleep.Invoke();
                }
                else
                {
                    _monitor.Log(
                        "Could not find startSleep method.",
                        LogLevel.Warn);

                    Stop();
                }
            }
            catch (Exception ex)
            {
                _monitor.Log(
                    $"Failed to trigger sleep: {ex}",
                    LogLevel.Error);

                Stop();
            }
        }
    }
}
