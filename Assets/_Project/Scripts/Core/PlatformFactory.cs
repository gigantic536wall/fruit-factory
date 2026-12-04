using System;
using FruitFactory.Core.Interfaces;

namespace FruitFactory.Core
{
    /// <summary>
    /// Точка подмены платформы. Адаптер Яндекса живёт вне наших сборок (D14) и регистрирует себя сам через
    /// [RuntimeInitializeOnLoadMethod]; GameBootstrap берёт его отсюда или, если пусто, редакторную платформу.
    /// Одна из двух разрешённых статик (Architecture Contract, п. 2).
    /// </summary>
    public static class PlatformFactory
    {
        public static Func<IPlatformService> Override { get; set; }
    }
}
