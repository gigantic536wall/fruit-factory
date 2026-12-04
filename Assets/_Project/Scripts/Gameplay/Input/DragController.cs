using FruitFactory.Core.Logging;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.View;
using UnityEngine;

namespace FruitFactory.Gameplay.Input
{
    /// <summary>
    /// Касание → фрукт в руке → LevelController.TryDrop. Фрукт поднимается над пальцем на dragOffsetCells,
    /// при отпускании падает в ближайшую клетку в радиусе dropRadiusCells; если действие недопустимо —
    /// возвращается; брошенный на карточку заказа — сдаётся, если нужен. Тап по ящику — LevelController.TapCrate,
    /// тап по карточке — сдать заказ целиком, если все фрукты на поле. Червяк в клетке важнее фрукта под ним:
    /// его тащат в ведро (LevelController.TryBinWorm), мимо ведра — возвращается. Вне Playing и под интерфейсом
    /// (IInputBlocker) касания игнорируются: переходы между экранами делает UI.
    /// </summary>
    public sealed class DragController : MonoBehaviour
    {
        private const int None = -1;

        private GameContext _ctx;
        private BoardView _view;
        private CrateView _crate;
        private LevelController _level;
        private AnimConfig _anim;
        private int _from = None;
        private FruitView _held;
        private bool _crateTap;
        private int _cardTap = None;
        private IInputBlocker _blocker;
        private Transform _worm;
        private int _wormId = None;

        public bool IsDragging => _held != null || _worm != null;

        public void Init(GameContext ctx, BoardView view, LevelController level, CrateView crate, IInputBlocker blocker)
        {
            if (view == null || level == null || crate == null)
            {
                GameLog.Error(nameof(DragController), "Init: не переданы BoardView, LevelController или CrateView.");
                return;
            }

            _ctx = ctx;
            _view = view;
            _level = level;
            _crate = crate;
            _blocker = blocker;
            _anim = ctx.Config.Anim;
            _ctx.Input.Pressed += OnPressed;
            _ctx.Input.Moved += OnMoved;
            _ctx.Input.Released += OnReleased;
            _ctx.Input.Canceled += OnCanceled;
        }

        private void OnDestroy()
        {
            if (_ctx == null)
                return;
            _ctx.Input.Pressed -= OnPressed;
            _ctx.Input.Moved -= OnMoved;
            _ctx.Input.Released -= OnReleased;
            _ctx.Input.Canceled -= OnCanceled;
        }

        private void OnPressed(Vector2 screen)
        {
            if (_level.State != LevelState.Playing || (_blocker != null && _blocker.IsBlocked(screen)))
                return;

            if (_crate.Contains(screen))
            {
                _crateTap = true;
                return;
            }

            if (_ctx.Layout.Current.TryScreenToSlot(screen, _level.Orders.SlotCount, out var slot))
            {
                _cardTap = slot;
                return;
            }

            if (!_ctx.Layout.Current.TryScreenToCell(screen, out var cell))
                return;

            var index = _ctx.Board.Index(cell.x, cell.y);
            var wormId = _level.Pests.FindAt(index);
            if (wormId >= 0 && _view.Pests != null)
            {
                _worm = _view.Pests.BeginDrag(wormId);
                if (_worm == null)
                    return;
                _wormId = wormId;
                FollowWorm(screen);
                return;
            }

            if (!_ctx.Board[index].IsFruit)
                return;

            _held = _view.BeginDrag(index);
            if (_held == null)
                return;

            _from = index;
            Follow(screen);
        }

        private void OnMoved(Vector2 screen)
        {
            if (_held != null)
                Follow(screen);
            if (_worm != null)
                FollowWorm(screen);
        }

        private void OnReleased(Vector2 screen)
        {
            if (_crateTap)
            {
                _crateTap = false;
                if (_crate.Contains(screen))
                    _crate.PlayResult(_level.TapCrate());
                return;
            }

            if (_cardTap != None)
            {
                // Тап по карточке: все нужные фрукты есть на поле — они сами летят в заказ.
                if (_ctx.Layout.Current.TryScreenToSlot(screen, _level.Orders.SlotCount, out var tapped) && tapped == _cardTap)
                    _level.TryDeliverAll(tapped);
                _cardTap = None;
                return;
            }

            if (_worm != null)
            {
                FollowWorm(screen);
                var id = _wormId;
                var inBucket = IsOverBucket(screen);
                _worm = null;
                _wormId = None;
                if (!inBucket || !_level.TryBinWorm(id))
                    _view.Pests.ReturnToCell(id);
                return;
            }

            if (_held == null)
                return;

            Follow(screen);
            var from = _from;
            _held = null;
            _from = None;
            _view.EndDrag();

            // Брошен на карточку заказа: сдать, если заказу нужен, иначе вернуть.
            if (_ctx.Layout.Current.TryScreenToSlot(screen, _level.Orders.SlotCount, out var slot))
            {
                if (!_level.TryDeliver(from, slot))
                    _view.ReturnToCell(from);
                return;
            }

            var target = FindDropCell(_view.ViewAt(from).transform.localPosition);
            if (target == None || target == from || _view.IsBusy(target) || !_level.TryDrop(from, target))
                _view.ReturnToCell(from);
        }

        private void OnCanceled()
        {
            _crateTap = false;
            _cardTap = None;
            if (_worm != null)
            {
                _worm = null;
                _view.Pests.ReturnToCell(_wormId);
                _wormId = None;
            }

            if (_held == null)
                return;
            var from = _from;
            _held = null;
            _from = None;
            _view.EndDrag();
            _view.ReturnToCell(from);
        }

        private void Follow(Vector2 screen)
        {
            var world = _ctx.Layout.Current.ScreenToWorld(screen);
            _held.transform.localPosition = new Vector3(world.x, world.y + _anim.dragOffsetCells, 0f);
        }

        private void FollowWorm(Vector2 screen)
        {
            var world = _ctx.Layout.Current.ScreenToWorld(screen);
            _worm.localPosition = new Vector3(world.x, world.y + _anim.dragOffsetCells, 0f);
        }

        /// <summary>Палец над ведром или червяк в радиусе ведра.</summary>
        private bool IsOverBucket(Vector2 screen)
        {
            var pests = _view.Pests;
            if (!pests.BucketVisible)
                return false;
            if (_ctx.Layout.Current.Bucket.Contains(screen))
                return true;
            var offset = (Vector2)_worm.localPosition - pests.BucketPosition;
            return offset.sqrMagnitude <= pests.BucketRadius * pests.BucketRadius;
        }

        /// <summary>Ближайшая к центру фрукта клетка, если центр в радиусе dropRadiusCells от неё.</summary>
        private int FindDropCell(Vector3 position)
        {
            var board = _ctx.Board;
            var x = Mathf.RoundToInt(position.x + (board.Columns - 1) * 0.5f);
            var y = Mathf.RoundToInt(position.y + (board.Rows - 1) * 0.5f);
            if (x < 0 || y < 0 || x >= board.Columns || y >= board.Rows)
                return None;

            var index = board.Index(x, y);
            var center = _view.CellPosition(index);
            var dx = position.x - center.x;
            var dy = position.y - center.y;
            var radius = _anim.dropRadiusCells;
            return dx * dx + dy * dy <= radius * radius ? index : None;
        }
    }
}
