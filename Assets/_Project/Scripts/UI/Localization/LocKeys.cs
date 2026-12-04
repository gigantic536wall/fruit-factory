namespace FruitFactory.UI.Localization
{
    /// <summary>Все ключи текстов. Тест проверяет, что у каждого есть ru и en в Loc_Main.</summary>
    public static class LocKeys
    {
        public const string MenuTitle = "menu.title";
        public const string MenuPlay = "menu.play";
        public const string MenuFactory = "menu.factory";
        public const string MenuCollection = "menu.collection";
        public const string MenuSettings = "menu.settings";
        public const string MenuContinue = "menu.continue";

        public const string HudLevel = "hud.level";

        public const string IntroTitle = "intro.title";
        public const string IntroHard = "intro.hard";
        public const string IntroOrders = "intro.orders";
        public const string IntroMoves = "intro.moves";
        public const string IntroBonusMoves = "intro.bonus_moves";
        public const string IntroStart = "intro.start";

        public const string WonTitle = "won.title";
        public const string WonReward = "won.reward";
        public const string WonDouble = "won.double";
        public const string WonNext = "won.next";

        public const string LoseTitle = "lose.title";
        public const string LoseOrdersLeft = "lose.orders_left";
        public const string LoseExtraMoves = "lose.extra_moves";
        public const string LoseRetry = "lose.retry";
        public const string LoseMenu = "lose.menu";

        public const string SettingsTitle = "settings.title";
        public const string SettingsSoundOn = "settings.sound_on";
        public const string SettingsSoundOff = "settings.sound_off";
        public const string SettingsLanguage = "settings.language";
        public const string SettingsToMenu = "settings.to_menu";
        public const string SettingsLogin = "settings.login";
        public const string CommonClose = "common.close";

        public const string FactoryTitle = "factory.title";
        public const string FactoryLevel = "factory.level";
        public const string FactoryUpgrade = "factory.upgrade";
        public const string FactoryMax = "factory.max";
        public const string FactoryClosed = "factory.closed";

        public const string EffectCrate = "effect.crate";
        public const string EffectCrate3 = "effect.crate3";
        public const string EffectMoves = "effect.moves";
        public const string EffectRecipes = "effect.recipes";
        public const string EffectBonus = "effect.bonus";

        public const string CollectionTitle = "collection.title";
        public const string CollectionCount = "collection.count";
        public const string CollectionNew = "collection.new";

        public const string ToastNewRecipe = "toast.new_recipe";
        public const string ToastNoCoins = "toast.no_coins";
        public const string ToastAdUnavailable = "toast.ad_unavailable";
        public const string ToastUpgraded = "toast.upgraded";

        public const string TutorialTap = "tutorial.tap";
        public const string TutorialMerge = "tutorial.merge";
        public const string TutorialDeliver = "tutorial.deliver";
        public const string TutorialFactory = "tutorial.factory";
        public const string TutorialWorm = "tutorial.worm";

        public const string MenuBackgrounds = "menu.backgrounds";
        public const string MenuPlayShort = "menu.play_short";
        public const string MenuContinueShort = "menu.continue_short";
        public const string SettingsMusic = "settings.music";
        public const string SettingsSfx = "settings.sfx";
        public const string SettingsVibration = "settings.vibration";
        public const string SettingsLanguageLabel = "settings.language_label";
        public const string SettingsLanguageName = "settings.language_name";
        public const string SettingsDaily = "settings.daily";
        public const string SettingsDailyHint = "settings.daily_hint";
        public const string SettingsAbout = "settings.about";
        public const string DailyTitle = "daily.title";
        public const string DailyDay = "daily.day";
        public const string DailyClaim = "daily.claim";
        public const string DailyDouble = "daily.double";
        public const string DailyTomorrow = "daily.tomorrow";
        public const string AboutTitle = "about.title";
        public const string AboutText = "about.text";
        public const string CollectionHint = "collection.hint";
        public const string IntroMovesLabel = "intro.moves_label";
        public const string ToastCollectionGoal = "toast.collection_goal";
        public const string BackgroundsTitle = "backgrounds.title";
        public const string BackgroundsSelect = "backgrounds.select";
        public const string BackgroundsSelected = "backgrounds.selected";
        public const string BackgroundsBuy = "backgrounds.buy";
        public const string BackgroundsAd = "backgrounds.ad";
        public const string ToastBackground = "toast.background";
        public const string EffectFruitHp = "effect.fruit_hp";

        /// <summary>Названия по id из данных: «fruit.cherry», «station.garden», «recipe.mors».</summary>
        public static string Fruit(string id) => "fruit." + id;
        public static string Station(string id) => "station." + id;
        public static string Recipe(string id) => "recipe." + id;

        public static string Background(string id) => "bg." + id;
    }
}
