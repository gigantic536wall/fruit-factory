using FruitFactory.Gameplay.Board;
using UnityEngine;

namespace FruitFactory.Gameplay.Data
{
    /// <summary>Действие, которое показывает рука обучения.</summary>
    public enum TutorialHint
    {
        TapCrate = 0,
        Merge = 1,
        Deliver = 2,

        /// <summary>Перетащить червяка в ведро (показывается один раз, когда впервые появился червяк).</summary>
        BinWorm = 3,
    }

    /// <summary>
    /// Обучающий уровень (1–5): ручная раскладка вместо случайной, заданные заказы и шаги подсказок.
    /// Раскладка — строки сверху вниз: «.» пусто, «1»…«9» фрукт этой ступени, «#» пустой ящик-препятствие.
    /// </summary>
    [CreateAssetMenu(menuName = "FruitFactory/Tutorial Level", fileName = "Tutorial_01")]
    public sealed class TutorialLevelData : ScriptableObject
    {
        [Min(1)] public int level = 1;

        [Tooltip("Ходы уровня; 0 — из LevelCurve.")]
        [Min(0)] public int moves;

        [Tooltip("Заказы по одному фрукту в порядке выдачи (ступени цепочки).")]
        public int[] orders = { 3, 4 };

        [Tooltip("Строки поля сверху вниз; «.» пусто, цифра — фрукт, «#» — ящик.")]
        public string[] layout = new string[0];

        [Tooltip("Что по очереди показывает рука; шаг закрывается, когда игрок сделал это действие.")]
        public TutorialHint[] hints = new TutorialHint[0];

        /// <summary>Снимок поля columns × rows из layout. null и текст ошибки, если раскладка не подходит полю.</summary>
        public BoardSnapshot BuildLayout(int columns, int rows, int maxLevel, out string error)
        {
            error = null;
            if (layout == null || layout.Length != rows)
            {
                error = $"{name}: строк {layout?.Length ?? 0}, нужно {rows}.";
                return null;
            }

            var snapshot = new BoardSnapshot { columns = columns, rows = rows, cells = new int[columns * rows] };
            for (var line = 0; line < rows; line++)
            {
                var text = layout[line] ?? string.Empty;
                if (text.Length != columns)
                {
                    error = $"{name}: в строке {line + 1} {text.Length} символов, нужно {columns}.";
                    return null;
                }

                var y = rows - 1 - line;
                for (var x = 0; x < columns; x++)
                {
                    var c = text[x];
                    int code;
                    if (c == '.')
                        code = 0;
                    else if (c == '#')
                        code = BoardSnapshot.BoxBase;
                    else if (c >= '1' && c <= '9' && c - '0' <= maxLevel)
                        code = c - '0';
                    else
                    {
                        error = $"{name}: неизвестная клетка «{c}» в строке {line + 1}.";
                        return null;
                    }

                    snapshot.cells[y * columns + x] = code;
                }
            }

            return snapshot;
        }

        /// <summary>Ошибки данных: раскладка, заказы вне цепочки. Пустая строка — всё в порядке.</summary>
        public string Validate(int columns, int rows, int maxLevel)
        {
            BuildLayout(columns, rows, maxLevel, out var error);
            if (error != null)
                return error;
            if (orders == null || orders.Length == 0)
                return $"{name}: нет заказов.";
            foreach (var order in orders)
                if (order < 1 || order > maxLevel)
                    return $"{name}: заказ {order} вне цепочки 1…{maxLevel}.";
            return string.Empty;
        }
    }

    /// <summary>Поиск обучающего уровня по номеру.</summary>
    public static class TutorialLevels
    {
        public static TutorialLevelData Find(TutorialLevelData[] levels, int level)
        {
            if (levels == null)
                return null;
            foreach (var data in levels)
                if (data != null && data.level == level)
                    return data;
            return null;
        }
    }
}
