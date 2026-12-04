using System;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Monetization;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Rewards
{
    /// <summary>
    /// Ежедневный бонус: раз в сутки (UTC) монеты из EconomyConfig.dailyRewards по дню серии; серия растёт,
    /// если забирать каждый день, и начинается заново после пропуска; после 7-го дня — снова с 1-го.
    /// Владелец полей dailyDay / dailyStreak в GameProgress. Время — из платформы (сервер Яндекса или часы устройства).
    /// </summary>
    public sealed class DailyBonusService
    {
        private const long MsPerDay = 24L * 60 * 60 * 1000;

        private readonly EconomyConfig _config;
        private readonly GameProgress _progress;
        private readonly EconomyService _economy;
        private readonly Func<long> _nowMs;

        public DailyBonusService(EconomyConfig config, GameProgress progress, EconomyService economy, Func<long> nowMs)
        {
            _config = config;
            _progress = progress;
            _economy = economy;
            _nowMs = nowMs;
        }

        /// <summary>Бонус забран: сколько монет.</summary>
        public event Action<int> Claimed;

        public int Days => _config.dailyRewards.Length;

        public int Today => (int)(_nowMs() / MsPerDay);

        public bool CanClaim => Days > 0 && _progress.dailyDay != Today;

        /// <summary>Какой день серии (0…Days−1) будет забран сегодня.</summary>
        public int DayIndex
        {
            get
            {
                if (Days == 0)
                    return 0;
                if (!CanClaim)
                    return Math.Max(0, (_progress.dailyStreak - 1) % Days);
                return Continues ? _progress.dailyStreak % Days : 0;
            }
        }

        public int Reward(int day) => _config.dailyRewards[Math.Max(0, Math.Min(day, Days - 1))];

        public int TodayReward => Reward(DayIndex);

        /// <summary>Забрать сегодняшний бонус; multiplier = 2 после рекламы. Возвращает начисленные монеты.</summary>
        public int Claim(int multiplier = 1)
        {
            if (!CanClaim)
                return 0;
            var coins = TodayReward * Math.Max(1, multiplier);
            _progress.dailyStreak = Continues ? _progress.dailyStreak + 1 : 1;
            _progress.dailyDay = Today;
            _economy.Add(coins);
            Claimed?.Invoke(coins);
            return coins;
        }

        private bool Continues => _progress.dailyDay == Today - 1 && _progress.dailyStreak > 0;
    }

    /// <summary>«Бонус дня ×2 за рекламу».</summary>
    public sealed class DailyDoubleOffer : RewardedOffer
    {
        private readonly DailyBonusService _daily;

        public DailyDoubleOffer(DailyBonusService daily)
        {
            _daily = daily;
        }

        public override string Id => "daily_double";

        public override bool IsAvailable => _daily.CanClaim;

        public override void Grant() => _daily.Claim(2);
    }
}
