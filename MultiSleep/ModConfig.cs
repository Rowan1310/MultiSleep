namespace MultiSleep
{
    public class ModConfig
    {
        /// <summary>
        /// Price in gold to pay for each day of multisleeping. If you run out of gold, you wake up
        /// </summary>
        public int MultiSleepCostPerDay { get; set; } = 0;

        /// <summary>
        /// Delay in seconds between each slept day (0 to 30 seconds)
        /// </summary>
        public int DelayBetweenDaysSeconds { get; set; } = 0;
    }
    private void OnRenderedHud(object sender, RenderedHudEventArgs e)
{
    if (!_isWaitingBetweenDays || !Context.IsWorldReady)
    {
        return;
    }

    int secondsLeft = Math.Max(1, (int)Math.Ceiling(_remainingDelaySeconds));
    string text = $"MultiSleep: continuing in {secondsLeft}s...";

    SpriteFont font = Game1.dialogueFont;
    Vector2 textSize = font.MeasureString(text);
    int paddingX = 20;
    int paddingY = 12;

    int boxWidth = (int)textSize.X + paddingX * 2;
    int boxHeight = (int)textSize.Y + paddingY * 2;
    int x = (Game1.uiViewport.Width - boxWidth) / 2;
    int y = 32;

    StardewValley.Menus.IClickableMenu.drawTextureBox(
        e.SpriteBatch,
        Game1.menuTexture,
        new Rectangle(0, 256, 60, 60),
        x,
        y,
        boxWidth,
        boxHeight,
        Color.White,
        1f,
        drawShadow: true
    );

    Utility.drawTextWithShadow(
        e.SpriteBatch,
        text,
        font,
        new Vector2(x + paddingX, y + paddingY),
        Game1.textColor
    );
}

}
