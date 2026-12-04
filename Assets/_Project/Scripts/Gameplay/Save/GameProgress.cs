using System;

namespace FruitFactory.Gameplay.Save
{
    /// <summary>
    /// Сохраняемый прогресс игрока. Каждое поле пишет только его сервис-владелец: монеты — EconomyService,
    /// цеха — FactoryService, коллекцию — CollectionService, уровень и снимок — LevelController,
    /// счётчик и время записи — SaveService. Цеха и фрукты — по индексу в данных (D37).
    /// </summary>
    [Serializable]
    public sealed class GameProgress
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>+1 при каждой записи: при равных монетах выигрывает более свежая копия.</summary>
        public long saveCounter;

        /// <summary>Время записи (серверное, если платформа его даёт), мс Unix.</summary>
        public long savedAtUnixMs;

        /// <summary>Следующий непройденный уровень; только растёт.</summary>
        public int level = 1;

        public int coins;

        /// <summary>Сколько монет заработано за всё время: по нему выбирается базовая копия при слиянии.</summary>
        public long totalCoinsEarned;

        /// <summary>Уровни цехов 0–3 по порядку FactoryConfig.stations.</summary>
        public int[] stationLevels = new int[4];

        /// <summary>Открытые ступени фруктов (индекс = ступень − 1).</summary>
        public bool[] discovered = new bool[10];

        /// <summary>Звуковые эффекты (поле называется по-старому ради совместимости сохранений).</summary>
        public bool soundOn = true;
        public bool musicOn = true;
        public bool vibrationOn = true;

        /// <summary>Сколько фруктов каждого вида собрано (индекс = ступень − 1) и выдана ли награда за полную карточку.</summary>
        public int[] collected = new int[10];
        public bool[] collectedRewarded = new bool[10];

        /// <summary>Ежедневный бонус: день (сутки UTC с 1970) последнего получения и сколько дней подряд.</summary>
        public int dailyDay = -1;
        public int dailyStreak;

        /// <summary>Фоны по порядку BackgroundsConfig: куплены / сколько раз смотрели рекламу; выбранный фон.</summary>
        public bool[] backgroundsOwned = new bool[0];
        public int[] backgroundAdViews = new int[0];
        public int background;

        /// <summary>Подсказку «перетащи червяка в ведро» уже показывали до конца.</summary>
        public bool wormTipDone;

        /// <summary>Начатый уровень целиком (D7); level = 0 — уровня нет.</summary>
        public LevelSnapshot snapshot = new LevelSnapshot();

        public bool HasSnapshot => snapshot != null && snapshot.level > 0;

        /// <summary>Глубокая копия через те же поля, что пишутся в JSON.</summary>
        public GameProgress Clone() => UnityEngine.JsonUtility.FromJson<GameProgress>(UnityEngine.JsonUtility.ToJson(this));

        /// <summary>Скопировать все поля из other в этот объект (сервисы держат ссылку на него).</summary>
        public void CopyFrom(GameProgress other)
        {
            UnityEngine.JsonUtility.FromJsonOverwrite(UnityEngine.JsonUtility.ToJson(other), this);
        }
    }

    /// <summary>
    /// Снимок начатого уровня после каждого действия: поле, ходы, заказы и состояние генератора (≈ 1,5 КБ).
    /// Клетки — коды BoardSnapshot (0 пусто, 1…99 фрукт, 100 + n ящик).
    /// </summary>
    [Serializable]
    public sealed class LevelSnapshot
    {
        public int level;
        public int attempt;
        public ulong rngState;
        public int movesLeft;
        public int crateStreak;
        public int[] cells = new int[0];
        public OrderState[] orders = new OrderState[0];
        public int ordersIssued;
        public int ordersDone;
        public int earnedCoins;
        public bool introBonusTaken;
        public int extraMovesTaken;
        public WormState[] worms = new WormState[0];
        public int wormNextId = 1;

        /// <summary>Уровень уже начат (Playing / OutOfMoves), а не только показана карточка.</summary>
        public bool started;
    }

    /// <summary>Червяк на поле: клетка, фрукт, который он ест (-1 — ползёт), и сколько откусил.</summary>
    [Serializable]
    public sealed class WormState
    {
        public int id;
        public int cell;
        public int target = -1;
        public int targetLevel;
        public int bites;
    }

    /// <summary>Заказ в слоте; пустой слот — levels пуст.</summary>
    [Serializable]
    public sealed class OrderState
    {
        public int id;
        public string recipeId = string.Empty;
        public int[] levels = new int[0];
        public bool[] delivered = new bool[0];
        public int reward;
    }
}
