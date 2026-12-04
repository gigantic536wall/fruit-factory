using System.Collections.Generic;
using FruitFactory.Gameplay.Data;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Seed Localization: добавляет в Loc_Main недостающие ключи с исходными текстами ru / en.
    /// Уже существующие записи не трогает — правки в ассете сохраняются.
    /// </summary>
    internal static class LocalizationSeed
    {
        private const string TablePath = "Assets/_Project/Data/Localization/Loc_Main.asset";

        internal static readonly string[,] Texts =
        {
            { "menu.title", "Фруктовая фабрика", "Fruit Factory" },
            { "menu.play", "Уровень {0}", "Level {0}" },
            { "menu.factory", "Фабрика", "Factory" },
            { "menu.collection", "Коллекция", "Collection" },
            { "menu.settings", "Настройки", "Settings" },
            { "menu.continue", "Продолжить: уровень {0}", "Continue: level {0}" },
            { "hud.level", "Уровень {0}", "Level {0}" },
            { "intro.title", "Уровень {0}", "Level {0}" },
            { "intro.hard", "Сложный уровень", "Hard level" },
            { "intro.orders", "Заказов: {0}", "Orders: {0}" },
            { "intro.moves", "Ходов: {0}", "Moves: {0}" },
            { "intro.bonus_moves", "+{0} хода за рекламу", "+{0} moves for an ad" },
            { "intro.start", "Начать", "Start" },
            { "won.title", "Победа!", "Victory!" },
            { "won.reward", "+{0} монет", "+{0} coins" },
            { "won.double", "×{0} за рекламу", "×{0} for an ad" },
            { "won.next", "Дальше", "Next" },
            { "lose.title", "Ходы кончились", "Out of moves" },
            { "lose.orders_left", "Осталось заказов: {0}", "Orders left: {0}" },
            { "lose.extra_moves", "+{0} ходов за рекламу", "+{0} moves for an ad" },
            { "lose.retry", "Заново", "Retry" },
            { "lose.menu", "Меню", "Menu" },
            { "settings.title", "Настройки", "Settings" },
            { "settings.sound_on", "Звук: вкл", "Sound: on" },
            { "settings.login", "Войти в аккаунт", "Sign in" },
            { "toast.ad_unavailable", "Реклама сейчас недоступна", "Ad is not available right now" },
            { "settings.sound_off", "Звук: выкл", "Sound: off" },
            { "settings.language", "Язык: русский", "Language: English" },
            { "settings.to_menu", "Выйти в меню", "Back to menu" },
            { "common.close", "Закрыть", "Close" },
            { "factory.title", "Фабрика", "Factory" },
            { "factory.level", "Ур. {0} из {1}", "Lv {0} of {1}" },
            { "factory.upgrade", "Улучшить · {0}", "Upgrade · {0}" },
            { "factory.max", "Максимум", "Maxed out" },
            { "factory.closed", "Закрыт", "Locked" },
            { "effect.crate", "Крупный фрукт из ящика: {0}%", "Bigger fruit from the crate: {0}%" },
            { "effect.crate3", "Фрукт на две ступени выше: {0}%", "Fruit two steps up: {0}%" },
            { "effect.moves", "+{0} хода в каждом уровне", "+{0} moves every level" },
            { "effect.recipes", "Заказы-рецепты: {0}%", "Recipe orders: {0}%" },
            { "effect.bonus", "+{0}% монет за заказы", "+{0}% coins for orders" },
            { "collection.title", "Коллекция", "Collection" },
            { "collection.count", "Открыто {0} из {1}", "{0} of {1} found" },
            { "collection.new", "Новый фрукт!", "New fruit!" },
            { "toast.new_recipe", "Новый рецепт: {0}", "New recipe: {0}" },
            { "toast.no_coins", "Не хватает монет", "Not enough coins" },
            { "toast.upgraded", "{0}: уровень {1}", "{0}: level {1}" },
            { "tutorial.tap", "Нажми на ящик", "Tap the crate" },
            { "tutorial.merge", "Соедини два одинаковых фрукта", "Join two matching fruits" },
            { "tutorial.deliver", "Перетащи фрукт в заказ", "Drag the fruit to the order" },
            { "tutorial.factory", "Улучши фабрику на монеты", "Upgrade the factory with coins" },
            { "tutorial.worm", "Перетащи червяка в ведро", "Drag the worm into the bucket" },
            { "menu.backgrounds", "Фоны", "Backgrounds" },
            { "menu.play_short", "Играть", "Play" },
            { "menu.continue_short", "Продолжить", "Continue" },
            { "settings.music", "Музыка", "Music" },
            { "settings.sfx", "Звуки", "Sounds" },
            { "settings.vibration", "Вибрация", "Vibration" },
            { "settings.language_label", "Язык", "Language" },
            { "settings.language_name", "Русский", "English" },
            { "settings.daily", "Ежедневный бонус", "Daily bonus" },
            { "settings.daily_hint", "Получай награды каждый день!", "Get rewards every day!" },
            { "settings.about", "О игре", "About" },
            { "daily.title", "Ежедневный бонус", "Daily bonus" },
            { "daily.day", "День {0}", "Day {0}" },
            { "daily.claim", "Забрать {0}", "Claim {0}" },
            { "daily.double", "{0} за рекламу", "{0} for an ad" },
            { "daily.tomorrow", "Следующий бонус — завтра", "Next bonus tomorrow" },
            { "about.title", "О игре", "About" },
            { "about.text", "Фруктовая фабрика, версия {0}\n\nСоединяй одинаковые фрукты, собирай заказы и улучшай фабрику.\n\nШрифт Nunito — SIL Open Font License.\nPluginYG2 — CC0.\nСделано на Unity.", "Fruit Factory, version {0}\n\nMerge matching fruits, fill orders and upgrade your factory.\n\nNunito font — SIL Open Font License.\nPluginYG2 — CC0.\nMade with Unity." },
            { "collection.hint", "Открыто видов: {0} из {1}. Собери {2} фруктов одного вида — получишь награду!", "Kinds found: {0} of {1}. Collect {2} fruits of a kind to get a reward!" },
            { "intro.moves_label", "Ходов:", "Moves:" },
            { "toast.collection_goal", "Карточка собрана: {0}! +{1}", "Card complete: {0}! +{1}" },
            { "backgrounds.title", "Фоны", "Backgrounds" },
            { "backgrounds.select", "Выбрать", "Select" },
            { "backgrounds.selected", "Выбран", "Selected" },
            { "backgrounds.buy", "Купить · {0}", "Buy · {0}" },
            { "backgrounds.ad", "Реклама {0}/{1}", "Ad {0}/{1}" },
            { "toast.background", "Новый фон: {0}", "New background: {0}" },
            { "effect.fruit_hp", "Червяку дольше есть: +{0}", "Worms eat slower: +{0}" },
            { "station.greenhouse", "Теплица", "Greenhouse" },
            { "bg.wood", "Деревянный стол", "Wooden table" },
            { "bg.cloth", "Скатерть", "Tablecloth" },
            { "bg.meadow", "Луг", "Meadow" },
            { "bg.mint", "Мятный горошек", "Mint dots" },
            { "bg.night", "Ночь", "Night" },
            { "bg.candy", "Карамель", "Candy" },
            { "fruit.cherry", "Вишня", "Cherry" },
            { "fruit.strawberry", "Клубника", "Strawberry" },
            { "fruit.plum", "Слива", "Plum" },
            { "fruit.lemon", "Лимон", "Lemon" },
            { "fruit.orange", "Апельсин", "Orange" },
            { "fruit.apple", "Яблоко", "Apple" },
            { "fruit.pear", "Груша", "Pear" },
            { "fruit.mango", "Манго", "Mango" },
            { "fruit.pineapple", "Ананас", "Pineapple" },
            { "fruit.watermelon", "Арбуз", "Watermelon" },
            { "station.garden", "Сад", "Garden" },
            { "station.store", "Склад", "Storehouse" },
            { "station.juice", "Соковый цех", "Juice shop" },
            { "station.shop", "Витрина", "Showcase" },
            { "recipe.mors", "Морс", "Berry drink" },
            { "recipe.citrus_juice", "Цитрусовый сок", "Citrus juice" },
            { "recipe.compote", "Компот", "Compote" },
            { "recipe.fruit_salad", "Фруктовый салат", "Fruit salad" },
            { "recipe.jam", "Джем", "Jam" },
            { "recipe.smoothie", "Смузи", "Smoothie" },
        };

        [MenuItem("Tools/Seed Localization")]
        public static void Seed()
        {
            var table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(TablePath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<LocalizationTable>();
                AssetDatabase.CreateAsset(table, TablePath);
            }

            var entries = new List<LocalizationTable.Entry>(table.entries);
            var existing = new HashSet<string>();
            foreach (var entry in entries)
                existing.Add(entry.key);

            var added = 0;
            for (var i = 0; i < Texts.GetLength(0); i++)
            {
                if (existing.Contains(Texts[i, 0]))
                    continue;
                entries.Add(new LocalizationTable.Entry { key = Texts[i, 0], ru = Texts[i, 1], en = Texts[i, 2] });
                added++;
            }

            table.entries = entries.ToArray();
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LocalizationSeed] Добавлено ключей: {added}, всего: {table.entries.Length}");
        }
    }
}
