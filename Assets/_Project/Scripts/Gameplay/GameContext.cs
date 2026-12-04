using FruitFactory.Core;
using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Ticking;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Collection;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Layout;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay
{
    /// <summary>
    /// Ссылки на сервисы игры в одном экземпляре. Создаёт и заполняет GameBootstrap; системы получают его
    /// в Init(GameContext). Новые сервисы добавляются сюда по фазам плана.
    /// </summary>
    public sealed class GameContext
    {
        public GameContext(GameConfig config, PauseService pause, TickRunner ticks, TweenRunner tweens,
            IPointerInput input, LayoutRig layout, BoardModel board, MergeRules mergeRules,
            MoveCounter moves, LevelController level, GameProgress progress, EconomyService economy,
            FactoryService factory, CollectionService collection)
        {
            Config = config;
            Pause = pause;
            Ticks = ticks;
            Tweens = tweens;
            Input = input;
            Layout = layout;
            Board = board;
            MergeRules = mergeRules;
            Moves = moves;
            Level = level;
            Progress = progress;
            Economy = economy;
            Factory = factory;
            Collection = collection;
        }

        public GameConfig Config { get; }
        public PauseService Pause { get; }
        public TickRunner Ticks { get; }
        public TweenRunner Tweens { get; }
        public IPointerInput Input { get; }
        public LayoutRig Layout { get; }
        public BoardModel Board { get; }
        public MergeRules MergeRules { get; }
        public MoveCounter Moves { get; }
        public LevelController Level { get; }
        public GameProgress Progress { get; }
        public EconomyService Economy { get; }
        public FactoryService Factory { get; }
        public CollectionService Collection { get; }
    }
}
