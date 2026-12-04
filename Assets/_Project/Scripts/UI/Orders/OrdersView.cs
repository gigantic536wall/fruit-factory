using FruitFactory.Core.Logging;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay;
using FruitFactory.Gameplay.Layout;
using FruitFactory.Gameplay.Orders;
using FruitFactory.Gameplay.View;
using UnityEngine;

namespace FruitFactory.UI.Orders
{
    /// <summary>
    /// Карточки заказов в слотах раскладки: над полем в ряд (портрет) или справа столбиком (альбом).
    /// Только показывает OrderService; сдачу решают DragController и LevelController.
    /// </summary>
    public sealed class OrdersView : MonoBehaviour
    {
        private static readonly Color CoinColor = new Color(1f, 0.82f, 0.2f);

        [SerializeField] private Sprite _cardSprite;
        [SerializeField] private Sprite _checkSprite;
        [Tooltip("Доля слота, которую занимает карточка.")]
        [Range(0.5f, 1f)] [SerializeField] private float _fill = 0.9f;

        private GameContext _ctx;
        private OrderService _orders;
        private BoardView _board;
        private OrderCardView[] _cards;
        private Vector2 _cardSize;

        public void Init(GameContext ctx, BoardView board)
        {
            if (_cardSprite == null || _checkSprite == null)
            {
                GameLog.Error(nameof(OrdersView), "Init: не назначены спрайты карточки и галочки.");
                return;
            }

            _ctx = ctx;
            _orders = ctx.Level.Orders;
            _board = board;
            _cards = new OrderCardView[_orders.SlotCount];
            for (var i = 0; i < _cards.Length; i++)
            {
                var go = new GameObject($"Order{i}");
                go.transform.SetParent(transform, false);
                _cards[i] = go.AddComponent<OrderCardView>();
                _cards[i].Build(_cardSprite, _checkSprite, ctx.Config.Chain, ctx.Config.UiFont);
            }

            _orders.Changed += Refresh;
            _orders.OrderCompleted += OnOrderCompleted;
            _ctx.Layout.LayoutChanged += OnLayoutChanged;
            _board.DragLevelChanged += OnDragLevel;
            OnLayoutChanged(_ctx.Layout.Current);
        }

        private void OnDestroy()
        {
            if (_orders == null)
                return;
            _orders.Changed -= Refresh;
            _orders.OrderCompleted -= OnOrderCompleted;
            _ctx.Layout.LayoutChanged -= OnLayoutChanged;
            _board.DragLevelChanged -= OnDragLevel;
        }

        private void OnLayoutChanged(BoardLayout layout)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                var rect = layout.OrderSlotRect(i, _cards.Length);
                var center = layout.ScreenToWorld(rect.center);
                _cardSize = rect.size / layout.CellSize * _fill;
                _cards[i].Place(center, _cardSize);
            }

            Refresh();
        }

        private void Refresh()
        {
            for (var i = 0; i < _cards.Length; i++)
                _cards[i].Show(_orders.Slots[i]);
        }

        private void OnDragLevel(int level)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                var order = _orders.Slots[i];
                _cards[i].SetHighlight(level != 0 && order != null && order.NeedsLevel(level));
            }
        }

        private void OnOrderCompleted(int slot, Order order)
        {
            // Отщёлкивание: новая карточка выпрыгивает на месте закрытой.
            var card = _cards[slot].transform;
            var size = card.localScale;
            card.localScale = size * 0.6f;
            _ctx.Tweens.ScaleTo(card, size, _ctx.Config.Anim.deliverSec, Ease.OutBack);
            if (order.Reward > 0 && _board.Floating != null)
                _board.Floating.Show((Vector2)card.position + Vector2.up * (_cardSize.y * 0.3f), "+" + order.Reward, CoinColor);
        }
    }
}
