using System;
using System.Collections.Generic;

namespace FruitFactory.Gameplay.Board
{
    /// <summary>
    /// Поле: массив клеток и единственный способ его менять — Apply(команда). Чистый C#, без Unity-объектов.
    /// После каждой команды события лежат в Events (буфер структур, переиспользуется) и срабатывает Changed.
    /// Индекс клетки = y * Columns + x; (0, 0) — нижняя левая.
    /// </summary>
    public sealed class BoardModel
    {
        private readonly Cell[] _cells;
        private readonly List<BoardEvent> _events = new List<BoardEvent>(8);

        public BoardModel(int columns, int rows, int maxLevel)
        {
            if (columns <= 0 || rows <= 0)
                throw new ArgumentOutOfRangeException(nameof(columns), "Поле должно быть хотя бы 1 × 1.");
            if (maxLevel <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxLevel));

            Columns = columns;
            Rows = rows;
            MaxLevel = maxLevel;
            _cells = new Cell[columns * rows];
        }

        /// <summary>Срабатывает после каждой применённой команды и после Restore.</summary>
        public event Action<BoardModel> Changed;

        public int Columns { get; }
        public int Rows { get; }
        public int MaxLevel { get; }
        public int Count => _cells.Length;

        /// <summary>События последней команды; действительны до следующего Apply.</summary>
        public IReadOnlyList<BoardEvent> Events => _events;

        public Cell this[int index] => _cells[index];

        public Cell Get(int x, int y) => _cells[Index(x, y)];

        public int Index(int x, int y) => y * Columns + x;

        public int X(int index) => index % Columns;

        public int Y(int index) => index / Columns;

        public bool InRange(int index) => index >= 0 && index < _cells.Length;

        public bool AreNeighbors(int a, int b)
        {
            if (!InRange(a) || !InRange(b))
                return false;
            var dx = Math.Abs(X(a) - X(b));
            var dy = Math.Abs(Y(a) - Y(b));
            return dx + dy == 1;
        }

        public int CountFruits()
        {
            var count = 0;
            for (var i = 0; i < _cells.Length; i++)
                if (_cells[i].IsFruit)
                    count++;
            return count;
        }

        public int CountEmpty()
        {
            var count = 0;
            for (var i = 0; i < _cells.Length; i++)
                if (_cells[i].IsEmpty)
                    count++;
            return count;
        }

        public bool CanApply<T>(in T command) where T : struct, IBoardCommand => command.CanApply(this);

        /// <summary>Применить команду. false — команда недопустима, поле не изменилось, Changed не срабатывает.</summary>
        public bool Apply<T>(in T command) where T : struct, IBoardCommand
        {
            if (!command.CanApply(this))
                return false;

            _events.Clear();
            command.Apply(this);
            Changed?.Invoke(this);
            return true;
        }

        public BoardSnapshot ToSnapshot()
        {
            var snapshot = new BoardSnapshot { columns = Columns, rows = Rows, cells = new int[_cells.Length] };
            for (var i = 0; i < _cells.Length; i++)
                snapshot.cells[i] = BoardSnapshot.Encode(_cells[i]);
            return snapshot;
        }

        /// <summary>Восстановить поле. При несовпадении размера или битых данных поле не меняется и возвращается false.</summary>
        public bool Restore(BoardSnapshot snapshot)
        {
            if (snapshot == null || snapshot.columns != Columns || snapshot.rows != Rows ||
                snapshot.cells == null || snapshot.cells.Length != _cells.Length)
                return false;

            var decoded = new Cell[_cells.Length];
            for (var i = 0; i < decoded.Length; i++)
                if (!BoardSnapshot.TryDecode(snapshot.cells[i], MaxLevel, out decoded[i]))
                    return false;

            Array.Copy(decoded, _cells, decoded.Length);
            _events.Clear();
            _events.Add(new BoardEvent(BoardEventType.Reset, -1, -1, 0));
            Changed?.Invoke(this);
            return true;
        }

        internal void Set(int index, Cell cell) => _cells[index] = cell;

        internal void Emit(in BoardEvent boardEvent) => _events.Add(boardEvent);
    }
}
