namespace FruitFactory.Core.Tweening
{
    /// <summary>Значение кривой на отрезке [0, 1]: Evaluate(e, 0) = 0, Evaluate(e, 1) = 1.</summary>
    public static class Easing
    {
        private const float BackOvershoot = 1.70158f;

        public static float Evaluate(Ease ease, float t)
        {
            if (t <= 0f)
                return 0f;
            if (t >= 1f)
                return 1f;

            var u = 1f - t;
            switch (ease)
            {
                case Ease.OutQuad:
                    return 1f - u * u;
                case Ease.OutCubic:
                    return 1f - u * u * u;
                case Ease.OutBack:
                    var v = t - 1f;
                    return 1f + (BackOvershoot + 1f) * v * v * v + BackOvershoot * v * v;
                default:
                    return t;
            }
        }
    }
}
