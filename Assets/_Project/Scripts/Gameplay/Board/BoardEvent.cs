namespace FruitFactory.Gameplay.Board
{
    public enum BoardEventType : byte
    {
        /// <summary>Поле восстановлено из снимка: вид перестраивается целиком.</summary>
        Reset = 0,
        /// <summary>В клетке To появился фрукт Level.</summary>
        Spawned = 1,
        /// <summary>Фрукт Level переехал из From в пустую To.</summary>
        Moved = 2,
        /// <summary>Фрукты поменялись местами: Level был во From, OtherLevel — в To.</summary>
        Swapped = 3,
        /// <summary>Фрукт из From слился с фруктом в To; в To теперь Level.</summary>
        Merged = 4,
        /// <summary>«Сочное слияние»: третий фрукт из From влился в To.</summary>
        Absorbed = 5,
        /// <summary>Слились два фрукта последней ступени Level: обе клетки From и To пусты, игроку бонус.</summary>
        TopMerged = 6,
        /// <summary>Ящик-препятствие в To открыт; Level — фрукт внутри (0 — пусто).</summary>
        BoxOpened = 7,
        /// <summary>Фрукт Level из клетки From сдан в заказ слота To; клетка пуста.</summary>
        Delivered = 8,
        /// <summary>Фрукт Level в клетке From съел червяк; клетка пуста.</summary>
        Eaten = 9,
    }

    /// <summary>Что произошло на поле за одну команду. Вид проигрывает события по порядку.</summary>
    public readonly struct BoardEvent
    {
        public readonly BoardEventType Type;
        public readonly int From;
        public readonly int To;
        public readonly int Level;
        public readonly int OtherLevel;

        public BoardEvent(BoardEventType type, int from, int to, int level, int otherLevel = 0)
        {
            Type = type;
            From = from;
            To = to;
            Level = level;
            OtherLevel = otherLevel;
        }

        public override string ToString() => $"{Type} {From}->{To} L{Level}/{OtherLevel}";
    }
}
