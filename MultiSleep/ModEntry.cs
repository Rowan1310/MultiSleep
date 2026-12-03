using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MultiSleep.Integrations.GenericModConfigMenu;
using MultiSleep.MultiSleep;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MultiSleep
{
    internal sealed class ModEntry : Mod
    {
        public static ModEntry Instance;
        public ModConfig Config;
        private IModHelper _helper;
        private Harmony _harmony;
        private MultiSleepManager _multiSleepManager;

        private bool _isWaitingBetweenDays;
        private double _remainingDelaySeconds;

        public ModEntry() : base()
        {
            Instance = this;
        }

        /*********
         ** Public methods
         *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {
            if (ArchipelagoIsLoaded(helper))
            {
                return;
            }

            _helper = helper;
            _harmony = new Harmony(ModManifest.UniqueID);
            _multiSleepManager = new MultiSleepManager(Monitor, _helper, _harmony);

            Config = Helper.ReadConfig<ModConfig>();
            Config.DelayBetweenDaysSeconds = Math.Clamp(Config.DelayBetweenDaysSeconds, 0, 30);

            _helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            _helper.Events.GameLoop.SaveCreating += OnSaveCreating;
            _helper.Events.GameLoop.DayStarted += OnDayStarted;
            _helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            _helper.Events.Display.RenderedHud += OnRenderedHud;

            _multiSleepManager.InjectMultiSleepOption(Config.MultiSleepCostPerDay);
        }

        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            ResetModIntegrations();
        }

        private void OnSaveCreating(object sender, SaveCreatingEventArgs e)
        {
            _helper.WriteConfig(Config);
        }

        //EventPriority needs to be super low. We need to run this after all other DayStarteds, because this one also might trigger a DayEnding and we want other mods to run in their expected order.
        [EventPriority((EventPriority)((int)EventPriority.Low * 10))]
        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            int delaySeconds = Math.Clamp(Config?.DelayBetweenDaysSeconds ?? 0, 0, 30);

            if (delaySeconds > 0 && MultiSleepManager.IsMultiSleepActive() && Context.IsWorldReady)
            {
                _remainingDelaySeconds = delaySeconds;
                _isWaitingBetweenDays = true;
                return;
            }

            ExecuteMultiSleepStep();
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            if (!_isWaitingBetweenDays)
            {
                return;
            }

            if (!Context.IsWorldReady || !MultiSleepManager.IsMultiSleepActive())
            {
                _isWaitingBetweenDays = false;
                _remainingDelaySeconds = 0;
                return;
            }

            _remainingDelaySeconds -= Game1.currentGameTime.ElapsedGameTime.TotalSeconds;
            if (_remainingDelaySeconds > 0)
            {
                return;
            }

            _isWaitingBetweenDays = false;
            _remainingDelaySeconds = 0;
            ExecuteMultiSleepStep();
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


        private void ExecuteMultiSleepStep()
        {
            if (MultiSleepManager.TryDoMultiSleepOnDayStarted())
            {
                return;
            }
        }

        private static bool ArchipelagoIsLoaded(IModHelper helper)
        {
            return helper.ModRegistry.IsLoaded("KaitoKid.StardewArchipelago");
        }

        private void ResetModIntegrations()
        {
            var GenericModConfigMenu = new GenericModConfig(this);
            GenericModConfigMenu.RegisterConfig();
        }
    }
}
