using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Moves;

namespace FruitFactory.Gameplay.Monetization
{
    /// <summary>Награда за rewarded: когда доступна и что даёт. Выдаёт её только AdService — после закрытия рекламы.</summary>
    public abstract class RewardedOffer
    {
        /// <summary>id награды для платформы и аналитики.</summary>
        public abstract string Id { get; }

        public abstract bool IsAvailable { get; }

        public abstract void Grant();
    }

    /// <summary>«+3 хода» на карточке уровня: раз за попытку, до начала уровня.</summary>
    public sealed class StartMovesOffer : RewardedOffer
    {
        private readonly LevelController _level;
        private readonly MoveCounter _moves;
        private readonly AdsConfig _config;

        public StartMovesOffer(LevelController level, MoveCounter moves, AdsConfig config)
        {
            _level = level;
            _moves = moves;
            _config = config;
        }

        public override string Id => "start_moves";

        public int Amount => _config.startMoves;

        public override bool IsAvailable => _level.State == LevelState.Intro && !_level.IntroBonusTaken;

        public override void Grant()
        {
            _level.IntroBonusTaken = true;
            _moves.Add(_config.startMoves);
        }
    }

    /// <summary>«+5 ходов», когда ходы кончились: не больше extraMovesPerAttempt раз за попытку.</summary>
    public sealed class ExtraMovesOffer : RewardedOffer
    {
        private readonly LevelController _level;
        private readonly AdsConfig _config;

        public ExtraMovesOffer(LevelController level, AdsConfig config)
        {
            _level = level;
            _config = config;
        }

        public override string Id => "extra_moves";

        public int Amount => _config.extraMoves;

        public override bool IsAvailable =>
            _level.State == LevelState.OutOfMoves && _level.ExtraMovesTaken < _config.extraMovesPerAttempt;

        public override void Grant()
        {
            _level.ExtraMovesTaken++;
            _level.AddMoves(_config.extraMoves);
        }
    }

    /// <summary>«Монеты ×2» на экране победы: раз за уровень, если заработано не меньше doubleCoinsMinReward.</summary>
    public sealed class DoubleCoinsOffer : RewardedOffer
    {
        private readonly LevelController _level;
        private readonly EconomyService _economy;
        private readonly EconomyConfig _economyConfig;
        private readonly AdsConfig _config;

        public DoubleCoinsOffer(LevelController level, EconomyService economy, EconomyConfig economyConfig, AdsConfig config)
        {
            _level = level;
            _economy = economy;
            _economyConfig = economyConfig;
            _config = config;
        }

        public override string Id => "double_coins";

        public int Multiplier => _economyConfig.doubleCoinsMultiplier;

        public override bool IsAvailable => _level.State == LevelState.Won && !_level.RewardDoubled &&
                                            _level.LastReward >= _config.doubleCoinsMinReward && Multiplier > 1;

        public override void Grant()
        {
            _level.RewardDoubled = true;
            _economy.Add(_level.LastReward * (Multiplier - 1));
        }
    }

    /// <summary>Три предложения игры; создаются один раз в GameBootstrap.</summary>
    public sealed class RewardedOffers
    {
        public RewardedOffers(LevelController level, MoveCounter moves, EconomyService economy, EconomyConfig economyConfig,
            AdsConfig config)
        {
            StartMoves = new StartMovesOffer(level, moves, config);
            ExtraMoves = new ExtraMovesOffer(level, config);
            DoubleCoins = new DoubleCoinsOffer(level, economy, economyConfig, config);
        }

        public StartMovesOffer StartMoves { get; }

        public ExtraMovesOffer ExtraMoves { get; }

        public DoubleCoinsOffer DoubleCoins { get; }
    }
}
