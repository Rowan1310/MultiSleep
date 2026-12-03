namespace MultiSleep
{
    public class ModConfig
    {
        /// <summary>
        /// Price in gold to pay for each day of multisleeping. If you run out of gold, you wake up
        /// </summary>
        public int MultiSleepCostPerDay { get; set; } = 0;

        /// <summary>
        /// Delay in seconds between each slept day during MultiSleep (0 to 30 seconds).
        /// </summary>
        public int DelayBetweenDaysSeconds { get; set; } = 0;
    }
}
