using System;
using FruitFactory.Core.Logging;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Economy;
using FruitFactory.Gameplay.Factory;
using FruitFactory.Gameplay.Moves;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.Pests;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Level
{
    /// <summary>
    /// Уровень: состояния, ходы, заказы, победа и проигрыш. Все действия игрока над полем идут через него,
    /// поэтому побочные эффекты (открыть соседние ящики, закрыть заказ) случаются по порядку,
    /// а не из обработчиков событий модели (D24). Победа — все заказы уровня закрыты; проигрыш — ходов нет,
    /// слить и сдать нечего.
    /// </summary>
    public sealed class LevelController
    {
        private readonly BoardModel _board;
        private readonly MergeRules _rules;
        private readonly MoveCounter _moves;
        private readonly CrateService _crate;
        private readonly LevelFactory _factory;
        private readonly OrderService _orders;
        private readonly RulesConfig _rulesConfig;
        private readonly int[] _deliverCells = new int[2];

        private SeededRandom _rng;
        private FactoryEffects _effects;
        private bool _hasEffects;

        public LevelController(BoardModel board, MergeRules rules, MoveCounter moves, CrateService crate,
            LevelFactory factory, OrderService orders, RulesConfig rulesConfig)
        {
            _board = board;
            _rules = rules;
            _moves = moves;
            _crate = crate;
            _factory = factory;
            _orders = orders;
            _rulesConfig = rulesConfig;
            Pests = new PestService(board);
        }

        /// <summary>Червяки уровня: двигаются после каждого действия игрока.</summary>
        public PestService Pests { get; }

        public event Action<LevelState> StateChanged;

        public LevelState State { get; private set; } = LevelState.Menu;

        public LevelSetup Setup { get; private set; }

        public OrderService Orders => _orders;

        /// <summary>Уровень Сокового цеха, если эффектов фабрики нет (тесты, симулятор без фабрики).</summary>
        public int JuiceTier { get; set; }

        /// <summary>Эффекты фабрики на попытку: читаются в начале каждой попытки. null — без фабрики.</summary>
        public Func<FactoryEffects> EffectsProvider { get; set; }

        /// <summary>Куда зачислять награду победы; null — не зачислять (симулятор).</summary>
        public EconomyService Economy { get; set; }

        public EconomyConfig EconomyConfig { get; set; }

        /// <summary>Прогресс: после победы level становится следующим уровнем.</summary>
        public GameProgress Progress { get; set; }

        /// <summary>Награда последней победы: заказы + coinsPerMoveLeft × оставшиеся ходы + winBonus.</summary>
        public int LastReward { get; private set; }

        /// <summary>«+3 хода за рекламу» на карточке уровня уже взяты в этой попытке.</summary>
        public bool IntroBonusTaken { get; set; }

        /// <summary>Сколько раз в этой попытке взяли «+5 ходов» после проигрыша.</summary>
        public int ExtraMovesTaken { get; set; }

        /// <summary>Награда последней победы уже удвоена за рекламу.</summary>
        public bool RewardDoubled { get; set; }

        /// <summary>Есть начатый уровень, который можно продолжить с главного экрана.</summary>
        public bool CanContinue => Progress != null && Progress.HasSnapshot && Progress.snapshot.level == Progress.level;

        /// <summary>Подготовить попытку уровня (по умолчанию первую) и показать его карточку.</summary>
        public void StartLevel(int level, int attempt = 1) => Prepare(level, attempt);

        /// <summary>«Заново»: тот же уровень, следующая попытка с новым seed.</summary>
        public void Restart() => Prepare(Setup.Level, Setup.Attempt + 1);

        public void NextLevel() => Prepare(Setup.Level + 1, 1);

        /// <summary>Главный экран: уровень не идёт, поле остаётся как было.</summary>
        public void ShowMenu() => SetState(LevelState.Menu);

        /// <summary>«Играть» из меню: начатый уровень из снимка или следующий непройденный по прогрессу.</summary>
        public void StartNext()
        {
            if (CanContinue && Restore(Progress.snapshot))
                return;
            StartLevel(Progress != null ? Progress.level : (Setup?.Level ?? 0) + 1);
        }

        /// <summary>
        /// Записать снимок в прогресс: идёт уровень — текущее состояние, победа — снимка нет, меню — без изменений.
        /// Вызывает SaveService перед записью.
        /// </summary>
        public void WriteSnapshot(GameProgress progress)
        {
            if (progress == null || Setup == null)
                return;
            switch (State)
            {
                case LevelState.Won:
                    progress.snapshot = new LevelSnapshot();
                    break;
                case LevelState.Intro:
                case LevelState.Playing:
                case LevelState.OutOfMoves:
                    progress.snapshot = Capture();
                    break;
            }
        }

        public LevelSnapshot Capture()
        {
            var snapshot = new LevelSnapshot
            {
                level = Setup.Level,
                attempt = Setup.Attempt,
                rngState = _rng.State,
                movesLeft = _moves.Left,
                crateStreak = _crate.Streak,
                cells = _board.ToSnapshot().cells,
                introBonusTaken = IntroBonusTaken,
                extraMovesTaken = ExtraMovesTaken,
                started = State != LevelState.Intro,
            };
            _orders.Capture(snapshot);
            Pests.Capture(snapshot);
            return snapshot;
        }

        /// <summary>Продолжить уровень из снимка. false — снимок не подходит полю (игрок начнёт уровень заново).</summary>
        public bool Restore(LevelSnapshot snapshot)
        {
            if (snapshot == null || snapshot.level < 1 || snapshot.cells == null || snapshot.cells.Length != _board.Count)
                return false;
            var layout = new BoardSnapshot { columns = _board.Columns, rows = _board.Rows, cells = snapshot.cells };
            if (!_board.Restore(layout))
            {
                GameLog.Warning(nameof(LevelController), $"Снимок уровня {snapshot.level} не прошёл проверку поля.");
                return false;
            }

            Setup = _factory.Create(snapshot.level, Math.Max(1, snapshot.attempt));
            _rng = SeededRandom.FromState(snapshot.rngState);
            _crate.Streak = snapshot.crateStreak;
            ReadEffects();
            var tier = _hasEffects ? _effects.RecipeTier : JuiceTier;
            _moves.Reset(snapshot.movesLeft);
            _orders.Restore(Setup, _rng, tier, RecipeShare(tier), _hasEffects ? _effects.OrderBonus : 0f, snapshot);
            IntroBonusTaken = snapshot.introBonusTaken;
            ExtraMovesTaken = snapshot.extraMovesTaken;
            Pests.EatMoves = EatMoves();
            Pests.Restore(snapshot);
            LastReward = 0;
            if (!snapshot.started)
            {
                SetState(LevelState.Intro, true);
                return true;
            }

            SetState(LevelState.Playing, true);
            CheckEnd();
            return true;
        }

        public void Begin()
        {
            if (State == LevelState.Intro)
                SetState(LevelState.Playing);
        }

        public CrateResult TapCrate()
        {
            if (State != LevelState.Playing)
                return CrateResult.NoMoves;

            var result = _hasEffects
                ? _crate.Tap(_rng, Setup.BaseLevel, _effects.CrateP2, _effects.CrateP3)
                : _crate.Tap(_rng, Setup.BaseLevel);
            if (result == CrateResult.Spawned)
            {
                Pests.Step();
                SpawnWorms();
            }

            CheckEnd();
            return result;
        }

        /// <summary>
        /// Бросить фрукт из from на клетку to: пусто — перенос, такой же — слияние, другой — обмен.
        /// false — действие недопустимо, поле не изменилось.
        /// </summary>
        public bool TryDrop(int from, int to)
        {
            if (State != LevelState.Playing || !_board.InRange(to) || !_board.InRange(from) || !_board[from].IsFruit)
                return false;

            var target = _board[to];
            bool applied;
            if (target.IsEmpty)
                applied = _board.Apply(new MoveCommand(from, to));
            else if (target.IsFruit && target.Level == _board[from].Level)
                applied = Merge(from, to);
            else if (target.IsFruit)
                applied = _board.Apply(new SwapCommand(from, to));
            else
                applied = false;

            if (applied)
            {
                Pests.Step();
                CheckEnd();
            }

            return applied;
        }

        /// <summary>Сдать фрукт из клетки в заказ слота. false — заказу этот фрукт не нужен.</summary>
        public bool TryDeliver(int cell, int slot)
        {
            if (State != LevelState.Playing || !_board.InRange(cell) || !_board[cell].IsFruit)
                return false;
            if (!Deliver(cell, slot))
                return false;
            Pests.Step();
            CheckEnd();
            return true;
        }

        /// <summary>
        /// Тап по карточке: если все недостающие фрукты заказа есть на поле — они сами летят в заказ.
        /// </summary>
        public bool TryDeliverAll(int slot)
        {
            if (State != LevelState.Playing || slot < 0 || slot >= _orders.SlotCount)
                return false;
            var order = _orders.Slots[slot];
            if (order == null)
                return false;

            var needed = 0;
            for (var part = 0; part < order.Count; part++)
            {
                if (order.IsDone(part))
                    continue;
                var cell = FindFruit(order.LevelAt(part), needed);
                if (cell < 0)
                    return false;
                _deliverCells[needed++] = cell;
            }

            for (var i = 0; i < needed; i++)
                Deliver(_deliverCells[i], slot);
            if (needed > 0)
                Pests.Step();
            CheckEnd();
            return needed > 0;
        }

        /// <summary>Червяк брошен в ведро: убираем без хода (остальные червяки стоят).</summary>
        public bool TryBinWorm(int wormId) => State == LevelState.Playing && Pests.Remove(wormId);

        /// <summary>«+N ходов» (реклама, debug): из OutOfMoves возвращает в Playing.</summary>
        public void AddMoves(int amount)
        {
            _moves.Add(amount);
            if (State == LevelState.OutOfMoves && _moves.HasMoves)
                SetState(LevelState.Playing);
        }

        /// <summary>Есть ли на поле пара одинаковых фруктов.</summary>
        public bool HasMergeablePair()
        {
            for (var i = 0; i < _board.Count; i++)
            {
                if (!_board[i].IsFruit)
                    continue;
                for (var j = i + 1; j < _board.Count; j++)
                    if (_rules.CanMerge(_board, i, j))
                        return true;
            }

            return false;
        }

        /// <summary>Есть ли на поле фрукт, который можно сдать в активный заказ.</summary>
        public bool HasDeliverableFruit()
        {
            for (var i = 0; i < _board.Count; i++)
                if (_board[i].IsFruit && _orders.IsNeeded(_board[i].Level))
                    return true;
            return false;
        }

        private bool Deliver(int cell, int slot)
        {
            var level = _board[cell].Level;
            if (!_orders.CanDeliver(slot, level))
                return false;
            _board.Apply(new DeliverCommand(cell, slot));
            _orders.Deliver(slot, level);
            return true;
        }

        /// <summary>Клетка с фруктом ступени level, не занятая уже выбранными (первые skip в _deliverCells).</summary>
        private int FindFruit(int level, int skip)
        {
            for (var i = 0; i < _board.Count; i++)
            {
                if (!_board[i].IsFruit || _board[i].Level != level)
                    continue;
                var taken = false;
                for (var k = 0; k < skip; k++)
                    if (_deliverCells[k] == i)
                        taken = true;
                if (!taken)
                    return i;
            }

            return -1;
        }

        private bool Merge(int from, int to)
        {
            if (!_board.Apply(new MergeCommand(from, to, _rules)))
                return false;

            var absorbed = false;
            var events = _board.Events;
            for (var i = 0; i < events.Count; i++)
                if (events[i].Type == BoardEventType.Absorbed)
                    absorbed = true;

            OpenNeighborBoxes(to);
            if (absorbed)
                _moves.Add(_rulesConfig.juicyBonusMoves); // «сочное слияние»: +ход за третий фрукт
            return true;
        }

        private void OpenNeighborBoxes(int cell)
        {
            var x = _board.X(cell);
            var y = _board.Y(cell);
            TryOpen(x, y + 1);
            TryOpen(x + 1, y);
            TryOpen(x, y - 1);
            TryOpen(x - 1, y);
        }

        private void TryOpen(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _board.Columns || y >= _board.Rows)
                return;
            _board.Apply(new OpenBoxCommand(_board.Index(x, y)));
        }

        private void Prepare(int level, int attempt)
        {
            Setup = _factory.Create(level, attempt);
            _rng = new SeededRandom(Setup.Seed);
            _crate.Streak = 0;
            _board.Restore(StartLayout());
            ReadEffects();
            var tier = _hasEffects ? _effects.RecipeTier : JuiceTier;
            _moves.Reset(Setup.Moves + (_hasEffects ? _effects.ExtraMoves : 0));
            _orders.Start(Setup, _rng, tier, RecipeShare(tier), _hasEffects ? _effects.OrderBonus : 0f);
            LastReward = 0;
            RewardDoubled = false;
            IntroBonusTaken = false;
            ExtraMovesTaken = 0;
            Pests.EatMoves = EatMoves();
            Pests.Clear();
            SetState(LevelState.Intro, true);
        }

        private int EatMoves() => Math.Max(1, Setup.WormEatMoves) + (_hasEffects ? _effects.FruitHp : 0);

        /// <summary>Вместе с фруктом из ящика может приползти червяк (или два) в случайную пустую клетку.</summary>
        private void SpawnWorms()
        {
            if (Setup.WormChance <= 0f || Pests.Count >= Setup.WormMax || _rng.NextFloat() >= Setup.WormChance)
                return;
            var count = _rng.NextFloat() < Setup.WormDouble ? 2 : 1;
            for (var n = 0; n < count && Pests.Count < Setup.WormMax; n++)
            {
                var free = 0;
                for (var i = 0; i < _board.Count; i++)
                    if (_board[i].IsEmpty && Pests.FindAt(i) < 0)
                        free++;
                if (free == 0)
                    return;
                var pick = _rng.Range(0, free);
                for (var i = 0; i < _board.Count; i++)
                {
                    if (!_board[i].IsEmpty || Pests.FindAt(i) >= 0)
                        continue;
                    if (pick-- == 0)
                    {
                        Pests.Spawn(i);
                        break;
                    }
                }
            }
        }

        private void ReadEffects()
        {
            _hasEffects = EffectsProvider != null;
            _effects = _hasEffects ? EffectsProvider() : default;
        }

        /// <summary>Обучающий уровень — ручная раскладка; иначе (или если она не подходит полю) — по seed.</summary>
        private BoardSnapshot StartLayout()
        {
            if (Setup.Tutorial != null)
            {
                var layout = Setup.Tutorial.BuildLayout(_board.Columns, _board.Rows, _board.MaxLevel, out var error);
                if (layout != null)
                    return layout;
                GameLog.Error(nameof(LevelController), error);
            }

            return StartLayoutBuilder.Build(_board, Setup, _rng);
        }

        private float RecipeShare(int tier)
        {
            var shares = _rulesConfig.recipeShareByTier;
            if (shares == null || shares.Length == 0)
                return 0f;
            return shares[Math.Clamp(tier, 0, shares.Length - 1)];
        }

        private void CheckEnd()
        {
            if (State != LevelState.Playing)
                return;
            if (_orders.AllDone)
                Win();
            else if (!_moves.HasMoves && !HasMergeablePair() && !HasDeliverableFruit())
                SetState(LevelState.OutOfMoves);
        }

        private void Win()
        {
            // Проигрыш даёт 0 монет, иначе он стал бы фермой монет (раздел 7.6).
            if (EconomyConfig != null)
                LastReward = _orders.EarnedCoins + EconomyConfig.coinsPerMoveLeft * _moves.Left + EconomyConfig.winBonus;
            Economy?.Add(LastReward);
            if (Progress != null && Progress.level <= Setup.Level)
                Progress.level = Setup.Level + 1;
            if (Progress != null)
                Progress.snapshot = new LevelSnapshot();
            Pests.Clear();
            SetState(LevelState.Won);
        }

        private void SetState(LevelState state, bool force = false)
        {
            if (State == state && !force)
                return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
