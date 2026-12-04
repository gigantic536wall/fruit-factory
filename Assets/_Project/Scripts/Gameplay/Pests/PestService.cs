using System;
using System.Collections.Generic;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Save;

namespace FruitFactory.Gameplay.Pests
{
    public enum PestEventType : byte
    {
        /// <summary>Червяки заменены целиком (новая попытка, снимок): вид перестраивается.</summary>
        Reset = 0,
        /// <summary>Червяк появился в клетке To.</summary>
        Spawned = 1,
        /// <summary>Червяк переполз из From в To.</summary>
        Moved = 2,
        /// <summary>Червяк откусил от фрукта в To; Left — сколько укусов осталось.</summary>
        Bite = 3,
        /// <summary>Червяк доел фрукт в To.</summary>
        Ate = 4,
        /// <summary>Червяк убран в ведро.</summary>
        Removed = 5,
        /// <summary>Червяк добрался до фрукта в To и начинает есть; Left — укусов до конца.</summary>
        Arrived = 6,
    }

    public readonly struct PestEvent
    {
        public readonly PestEventType Type;
        public readonly int WormId;
        public readonly int From;
        public readonly int To;
        public readonly int Left;

        public PestEvent(PestEventType type, int wormId, int from, int to, int left = 0)
        {
            Type = type;
            WormId = wormId;
            From = from;
            To = to;
            Left = left;
        }
    }

    /// <summary>Червяк на поле: клетка, фрукт, который он ест, и сколько уже откусил.</summary>
    public sealed class Worm
    {
        public int Id;
        public int Cell;
        public int Target = -1;
        public int TargetLevel;
        public int Bites;

        public bool IsEating => Target >= 0;
    }

    /// <summary>
    /// Червяки поверх поля. Каждый ход игрока (Step) червяк ползёт на одну клетку к ближайшему фрукту;
    /// дополз — ест EatMoves ходов, после чего фрукт исчезает (EatCommand) и червяк ищет следующий.
    /// Убрал фрукт из-под червяка или слил его — червяк начинает заново. Червяк ползёт поверх фруктов и ящиков,
    /// но не на клетку другого червяка. Порядок действий задаёт LevelController (D24).
    /// </summary>
    public sealed class PestService
    {
        private readonly BoardModel _board;
        private readonly List<Worm> _worms = new List<Worm>();
        private readonly List<PestEvent> _events = new List<PestEvent>();
        private int _nextId = 1;

        public PestService(BoardModel board)
        {
            _board = board;
        }

        /// <summary>Что-то изменилось; события — в Events до следующего изменения.</summary>
        public event Action<PestService> Changed;

        public IReadOnlyList<Worm> Worms => _worms;

        public IReadOnlyList<PestEvent> Events => _events;

        public int Count => _worms.Count;

        /// <summary>Сколько ходов червяк ест фрукт (полоса уровня + Теплица).</summary>
        public int EatMoves { get; set; } = 3;

        /// <summary>id червяка в клетке или -1.</summary>
        public int FindAt(int cell)
        {
            for (var i = _worms.Count - 1; i >= 0; i--)
                if (_worms[i].Cell == cell)
                    return _worms[i].Id;
            return -1;
        }

        public Worm Get(int id)
        {
            foreach (var worm in _worms)
                if (worm.Id == id)
                    return worm;
            return null;
        }

        /// <summary>Сколько укусов осталось до конца фрукта (только для едящего червяка).</summary>
        public int BitesLeft(Worm worm) => Math.Max(0, EatMoves - worm.Bites);

        public void Clear()
        {
            _events.Clear();
            _worms.Clear();
            _events.Add(new PestEvent(PestEventType.Reset, 0, -1, -1));
            Changed?.Invoke(this);
        }

        public bool Spawn(int cell)
        {
            if (!_board.InRange(cell) || FindAt(cell) >= 0)
                return false;
            _events.Clear();
            var worm = new Worm { Id = _nextId++, Cell = cell };
            _worms.Add(worm);
            _events.Add(new PestEvent(PestEventType.Spawned, worm.Id, cell, cell));
            Changed?.Invoke(this);
            return true;
        }

        public bool Remove(int id)
        {
            var worm = Get(id);
            if (worm == null)
                return false;
            _events.Clear();
            _worms.Remove(worm);
            _events.Add(new PestEvent(PestEventType.Removed, id, worm.Cell, worm.Cell));
            Changed?.Invoke(this);
            return true;
        }

        /// <summary>Игрок сделал ход: каждый червяк ползёт или откусывает.</summary>
        public void Step()
        {
            if (_worms.Count == 0)
                return;
            _events.Clear();
            for (var i = 0; i < _worms.Count; i++)
                StepWorm(_worms[i]);
            if (_events.Count > 0)
                Changed?.Invoke(this);
        }

        public void Capture(LevelSnapshot snapshot)
        {
            snapshot.wormNextId = _nextId;
            snapshot.worms = new WormState[_worms.Count];
            for (var i = 0; i < _worms.Count; i++)
            {
                var w = _worms[i];
                snapshot.worms[i] = new WormState
                    { id = w.Id, cell = w.Cell, target = w.Target, targetLevel = w.TargetLevel, bites = w.Bites };
            }
        }

        public void Restore(LevelSnapshot snapshot)
        {
            _worms.Clear();
            _events.Clear();
            _nextId = Math.Max(1, snapshot.wormNextId);
            if (snapshot.worms != null)
                foreach (var s in snapshot.worms)
                    if (s != null && _board.InRange(s.cell))
                        _worms.Add(new Worm
                            { Id = s.id, Cell = s.cell, Target = s.target, TargetLevel = s.targetLevel, Bites = s.bites });
            _events.Add(new PestEvent(PestEventType.Reset, 0, -1, -1));
            Changed?.Invoke(this);
        }

        private void StepWorm(Worm worm)
        {
            if (worm.IsEating && !StillThere(worm))
            {
                worm.Target = -1;
                worm.Bites = 0;
            }

            if (worm.IsEating)
            {
                worm.Bites++;
                if (worm.Bites < EatMoves)
                {
                    _events.Add(new PestEvent(PestEventType.Bite, worm.Id, worm.Cell, worm.Cell, BitesLeft(worm)));
                    return;
                }

                _board.Apply(new EatCommand(worm.Target));
                _events.Add(new PestEvent(PestEventType.Ate, worm.Id, worm.Cell, worm.Cell));
                worm.Target = -1;
                worm.Bites = 0;
                return;
            }

            var target = NearestFruit(worm);
            if (target < 0)
                return;
            if (target != worm.Cell)
            {
                var next = NextCell(worm, target);
                if (next == worm.Cell)
                    return;
                _events.Add(new PestEvent(PestEventType.Moved, worm.Id, worm.Cell, next));
                worm.Cell = next;
                if (next != target)
                    return;
            }

            worm.Target = target;
            worm.TargetLevel = _board[target].Level;
            worm.Bites = 0;
            _events.Add(new PestEvent(PestEventType.Arrived, worm.Id, worm.Cell, worm.Cell, BitesLeft(worm)));
        }

        private bool StillThere(Worm worm) =>
            worm.Cell == worm.Target && _board[worm.Target].IsFruit && _board[worm.Target].Level == worm.TargetLevel;

        /// <summary>Ближайший по клеткам фрукт; занятые другим червяком — в последнюю очередь.</summary>
        private int NearestFruit(Worm worm)
        {
            var best = -1;
            var bestScore = int.MaxValue;
            for (var i = 0; i < _board.Count; i++)
            {
                if (!_board[i].IsFruit)
                    continue;
                var score = Distance(worm.Cell, i);
                foreach (var other in _worms)
                    if (other != worm && (other.Target == i || other.Cell == i))
                        score += 100;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Шаг на одну клетку к цели: сначала по дальней оси; клетку другого червяка обходит.</summary>
        private int NextCell(Worm worm, int target)
        {
            var x = _board.X(worm.Cell);
            var y = _board.Y(worm.Cell);
            var dx = Math.Sign(_board.X(target) - x);
            var dy = Math.Sign(_board.Y(target) - y);
            var horizontalFirst = Math.Abs(_board.X(target) - x) >= Math.Abs(_board.Y(target) - y);
            var first = horizontalFirst ? _board.Index(x + dx, y) : _board.Index(x, y + dy);
            var second = horizontalFirst ? _board.Index(x, y + dy) : _board.Index(x + dx, y);
            if ((horizontalFirst ? dx : dy) != 0 && FindAt(first) < 0)
                return first;
            if ((horizontalFirst ? dy : dx) != 0 && FindAt(second) < 0)
                return second;
            return worm.Cell;
        }

        private int Distance(int a, int b) =>
            Math.Abs(_board.X(a) - _board.X(b)) + Math.Abs(_board.Y(a) - _board.Y(b));
    }
}
