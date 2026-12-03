using System;

namespace MultiSleep
{
    public class ModConfig
    {
        public int CostPerDay { get; set; } = 0;

        private int _delayBetweenDaysSeconds = 0;
        public int DelayBetweenDaysSeconds
        {
            get => _delayBetweenDaysSeconds;
            set => _delayBetweenDaysSeconds = Math.Clamp(value, 0, 30);
        }
    }
}
