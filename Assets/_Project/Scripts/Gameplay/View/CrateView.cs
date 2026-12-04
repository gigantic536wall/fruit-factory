using FruitFactory.Core.Logging;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay.Crate;
using FruitFactory.Gameplay.Moves;
using TMPro;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>Ящик под полем (портрет) или слева (альбом) со счётчиком ходов; вздрагивает, если поле заполнено.</summary>
    public sealed class CrateView : MonoBehaviour
    {
        private static readonly Color MovesColor = Color.white;
        private static readonly Color LowMovesColor = new Color(1f, 0.35f, 0.3f);
        private const float MovesHeight = 0.42f;

        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("При стольких ходах и меньше счётчик краснеет.")]
        [Min(0)] [SerializeField] private int _lowMoves = 5;
        [Tooltip("Размер ящика в клетках.")]
        [Min(0.3f)] [SerializeField] private float _size = 1.3f;

        private GameContext _ctx;
        private MoveCounter _moves;
        private TextMeshPro _movesText;

        public void Init(GameContext ctx, MoveCounter moves)
        {
            if (_renderer == null)
            {
                GameLog.Error(nameof(CrateView), "Init: не назначен SpriteRenderer.");
                return;
            }

            _ctx = ctx;
            _moves = moves;
            transform.localScale = Vector3.one * _size;
            _movesText = WorldText.Create(transform, "Moves", MovesHeight, MovesColor, "FX", ctx.Config.UiFont);
            // Тёмная обводка: цифра читается поверх пёстрой картинки ящика.
            _movesText.outlineWidth = 0.3f;
            _movesText.outlineColor = new Color32(60, 35, 20, 255);
            _moves.Changed += OnMovesChanged;
            OnMovesChanged(_moves.Left);
        }

        private void OnDestroy()
        {
            if (_moves != null)
                _moves.Changed -= OnMovesChanged;
        }

        /// <summary>Попадает ли точка экрана в ящик.</summary>
        public bool Contains(Vector2 screen) => _ctx.Layout.Current.Crate.Contains(screen);

        public void PlayResult(CrateResult result)
        {
            var t = transform;
            var baseScale = Vector3.one * _size;
            if (result == CrateResult.Spawned)
            {
                t.localScale = baseScale * 0.9f;
                _ctx.Tweens.ScaleTo(t, baseScale, _ctx.Config.Anim.spawnSec, Ease.OutBack);
            }
            else
            {
                // Вздрагивание: ход не списан.
                t.localScale = new Vector3(baseScale.x * 1.12f, baseScale.y * 0.9f, 1f);
                _ctx.Tweens.ScaleTo(t, baseScale, _ctx.Config.Anim.mergeSec, Ease.OutBack);
            }
        }

        private void OnMovesChanged(int left)
        {
            _movesText.text = left.ToString();
            _movesText.color = left <= _lowMoves ? LowMovesColor : MovesColor;
        }
    }
}
