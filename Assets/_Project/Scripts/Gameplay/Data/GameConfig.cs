using TMPro;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Корень данных: GameBootstrap держит ссылку только на него. Остальные конфиги добавляются по фазам.</summary>
    [CreateAssetMenu(menuName = "FruitFactory/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private BoardConfig _board;
        [SerializeField] private AnimConfig _anim;
        [SerializeField] private RulesConfig _rules;
        [SerializeField] private ChainData _chain;
        [SerializeField] private CrateConfig _crate;
        [SerializeField] private LevelCurve _levelCurve;
        [SerializeField] private RecipeBookData _recipes;
        [SerializeField] private EconomyConfig _economy;
        [SerializeField] private AdsConfig _ads;
        [SerializeField] private AudioConfig _audio;
        [SerializeField] private WormConfig _worms;
        [SerializeField] private BackgroundsConfig _backgrounds;
        [SerializeField] private FactoryConfig _factory;
        [SerializeField] private LocalizationTable _localization;
        [Tooltip("Обучающие уровни 1–5: ручные раскладки, заказы и подсказки.")]
        [SerializeField] private TutorialLevelData[] _tutorials = new TutorialLevelData[0];
        [Tooltip("Шрифт интерфейса и текста в мире (Nunito ExtraBold SDF: кириллица и латиница).")]
        [SerializeField] private TMP_FontAsset _uiFont;

        [Header("Пулы")]
        [Tooltip("Сколько твинов может идти одновременно до расширения массива.")]
        [Min(1)] [SerializeField] private int _tweenCapacity = 32;
        [Tooltip("Прогрев пула FruitView: 35 клеток + фрукты, которые ещё доигрывают анимацию.")]
        [Min(1)] [SerializeField] private int _fruitPoolSize = 45;
        [Tooltip("Прогрев пула ящиков-препятствий: до 10 на уровне.")]
        [Min(1)] [SerializeField] private int _boxPoolSize = 10;

        public BoardConfig Board => _board;

        public AnimConfig Anim => _anim;

        public RulesConfig Rules => _rules;

        public ChainData Chain => _chain;

        public CrateConfig Crate => _crate;

        public LevelCurve LevelCurve => _levelCurve;

        public RecipeBookData Recipes => _recipes;

        public EconomyConfig Economy => _economy;

        public AdsConfig Ads => _ads;

        public AudioConfig Audio => _audio;

        public WormConfig Worms => _worms;

        public BackgroundsConfig Backgrounds => _backgrounds;

        public FactoryConfig Factory => _factory;

        public LocalizationTable Localization => _localization;

        public TutorialLevelData[] Tutorials => _tutorials;

        public TMP_FontAsset UiFont => _uiFont;

        public int TweenCapacity => _tweenCapacity;

        public int FruitPoolSize => _fruitPoolSize;

        public int BoxPoolSize => _boxPoolSize;

        /// <summary>Пустая строка — всё на месте; иначе перечень пропущенных ссылок.</summary>
        public string FindMissingReferences()
        {
            var missing = string.Empty;
            if (_board == null)
                missing += " Board";
            if (_anim == null)
                missing += " Anim";
            if (_rules == null)
                missing += " Rules";
            if (_chain == null)
                missing += " Chain";
            if (_crate == null)
                missing += " Crate";
            if (_levelCurve == null)
                missing += " LevelCurve";
            if (_recipes == null)
                missing += " Recipes";
            if (_economy == null)
                missing += " Economy";
            if (_factory == null)
                missing += " Factory";
            if (_ads == null)
                missing += " Ads";
            if (_audio == null)
                missing += " Audio";
            if (_worms == null)
                missing += " Worms";
            if (_backgrounds == null || _backgrounds.entries.Length == 0)
                missing += " Backgrounds";
            if (_localization == null)
                missing += " Localization";
            if (_uiFont == null)
                missing += " UiFont";
            return missing.Trim();
        }
    }
}
