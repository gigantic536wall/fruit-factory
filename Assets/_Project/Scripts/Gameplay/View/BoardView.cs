using System;
using FruitFactory.Core.Logging;
using FruitFactory.Core.Pooling;
using FruitFactory.Core.Ticking;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Orders;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Проигрывает события BoardModel: появление, перенос, обмен, слияние. Модель меняется мгновенно,
    /// вид догоняет анимациями; занятыми считаются только клетки, на которых сейчас идёт твин (ключ = индекс клетки).
    /// Поле стоит в начале координат, клетка = 1 мировая единица (см. BoardLayout).
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private static readonly Color CellColor = new Color(0.55f, 0.38f, 0.22f);
        private static readonly Color DimColor = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color BackingColor = new Color(0.17f, 0.1f, 0.06f);
        private const float BackingMargin = 0.28f;
        private const float FrameMargin = 0.62f;

        [SerializeField] private SpriteRenderer _cellPrefab;
        [SerializeField] private FruitView _fruitPrefab;
        [SerializeField] private BoxView _boxPrefab;
        [SerializeField] private Transform _cellsRoot;
        [SerializeField] private Transform _fruitsRoot;
        [Range(0.5f, 1f)] [SerializeField] private float _tileFill = 0.92f;
        [Tooltip("Масштаб нового фрукта в начале «пружины» слияния.")]
        [Min(1f)] [SerializeField] private float _mergePop = 1.2f;
        [Tooltip("Размер фрукта, долетевшего до карточки заказа.")]
        [Range(0.1f, 1f)] [SerializeField] private float _deliverShrink = 0.4f;
        [Tooltip("Круг для вспышки и капель слияния.")]
        [SerializeField] private Sprite _fxSprite;
        [Tooltip("Червяк и ведро для него.")]
        [SerializeField] private Sprite _wormSprite;
        [SerializeField] private Sprite _bucketSprite;
        [Tooltip("Деревянная рамка поля (9-slice); пусто — тёмная подложка.")]
        [SerializeField] private Sprite _frameSprite;

        private GameContext _ctx;
        private BoardModel _model;
        private ChainData _chain;
        private AnimConfig _anim;
        private TweenRunner _tweens;
        private PrefabPool<FruitView> _fruitPool;
        private PrefabPool<BoxView> _boxPool;
        private FruitView[] _views;
        private BoxView[] _boxes;
        private FruitView _dragged;
        private OrderService _orders;
        private Vector3 _deliverScale;
        private MergeFx _mergeFx;

        private const int FxDrops = 48;
        private const int FxFlashes = 6;
        private const ulong FxSeed = 0xF00D;
        private const int FloatingCapacity = 6;
        private const float FloatingHeight = 0.42f;

        public BoardModel Model => _model;

        public GameContext Context => _ctx;

        /// <summary>Всплывающий текст в мире («+40» над заказом).</summary>
        public FloatingText Floating { get; private set; }

        /// <summary>Червяки и ведро.</summary>
        public PestView Pests { get; private set; }

        /// <summary>Подняли фрукт этой ступени (0 — отпустили): карточки заказов подсвечиваются.</summary>
        public event Action<int> DragLevelChanged;

        public void Init(GameContext ctx)
        {
            if (_cellPrefab == null || _fruitPrefab == null || _boxPrefab == null || _cellsRoot == null || _fruitsRoot == null
                || _fxSprite == null || _wormSprite == null || _bucketSprite == null)
            {
                GameLog.Error(nameof(BoardView), "Init: не назначены префабы или корни в инспекторе.");
                return;
            }

            _ctx = ctx;
            _model = ctx.Board;
            _chain = ctx.Config.Chain;
            _anim = ctx.Config.Anim;
            _tweens = ctx.Tweens;
            _views = new FruitView[_model.Count];
            _boxes = new BoxView[_model.Count];

            BuildCells();
            _fruitPool = new PrefabPool<FruitView>(_fruitPrefab, _fruitsRoot, ctx.Config.FruitPoolSize);
            _boxPool = new PrefabPool<BoxView>(_boxPrefab, _cellsRoot, ctx.Config.BoxPoolSize);
            _orders = ctx.Level.Orders;
            _deliverScale = Vector3.one * _deliverShrink;
            _mergeFx = new MergeFx(transform, _fxSprite, FxDrops, FxFlashes, FxSeed);
            Floating = new FloatingText(transform, ctx.Config.UiFont, FloatingHeight, FloatingCapacity);
            ctx.Ticks.Register(_mergeFx, TickPhase.View);
            ctx.Ticks.Register(Floating, TickPhase.View);
            Pests = new PestView(transform, ctx, _wormSprite, _bucketSprite);
            _model.Changed += OnBoardChanged;
            _orders.Changed += RefreshNeeded;
            Rebuild();
            RefreshNeeded();
        }

        private void OnDestroy()
        {
            if (_model != null)
                _model.Changed -= OnBoardChanged;
            if (_orders != null)
                _orders.Changed -= RefreshNeeded;
        }

        /// <summary>Вид фрукта в клетке (null — пусто).</summary>
        public FruitView ViewAt(int cell) => _views[cell];

        /// <summary>Клетка анимируется — её нельзя брать и бросать на неё.</summary>
        public bool IsBusy(int cell) => _tweens.IsLocked(cell);

        public Vector3 CellPosition(int cell)
        {
            var world = _ctx.Layout.Current.CellToWorld(new Vector2Int(_model.X(cell), _model.Y(cell)));
            return new Vector3(world.x, world.y, 0f);
        }

        public FruitView BeginDrag(int cell)
        {
            var view = _views[cell];
            if (view == null || IsBusy(cell))
                return null;

            _dragged = view;
            _tweens.KillTarget(view.transform);
            view.SetDragging(true);
            view.transform.localScale = view.BaseScale * _anim.liftScale;
            HighlightLevel(view.Level, view);
            DragLevelChanged?.Invoke(view.Level);
            return view;
        }

        /// <summary>Отпустить фрукт: обычный масштаб и слой. Вызывается до команды — её анимация перекроет масштаб, если нужно.</summary>
        public void EndDrag()
        {
            if (_dragged == null)
                return;
            _dragged.SetDragging(false);
            _tweens.ScaleTo(_dragged.transform, _dragged.BaseScale, _anim.moveSec);
            _dragged = null;
            HighlightLevel(0, null);
            DragLevelChanged?.Invoke(0);
        }

        /// <summary>Вернуть фрукт клетки на место (промах или недопустимая команда).</summary>
        public void ReturnToCell(int cell)
        {
            var view = _views[cell];
            if (view != null)
                _tweens.MoveTo(view.transform, CellPosition(cell), _anim.moveSec, Ease.OutQuad, cell);
        }

        private void HighlightLevel(int level, FruitView except)
        {
            for (var i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                if (v != null && v != except)
                    v.SetDimmed(level != 0 && v.Level != level, DimColor);
            }
        }

        private void BuildCells()
        {
            // Тёмная подложка под клетками: поле отделено от фона и между клетками видны ровные швы.
            var backing = new GameObject("Backing").AddComponent<SpriteRenderer>();
            backing.transform.SetParent(_cellsRoot, false);
            backing.sortingLayerName = _cellPrefab.sortingLayerName;
            backing.sortingOrder = _cellPrefab.sortingOrder - 1;
            if (_frameSprite != null)
            {
                backing.sprite = _frameSprite;
                backing.drawMode = SpriteDrawMode.Sliced;
                backing.size = new Vector2(_model.Columns + FrameMargin, _model.Rows + FrameMargin);
            }
            else
            {
                backing.sprite = _cellPrefab.sprite;
                backing.color = BackingColor;
                backing.transform.localScale = new Vector3(_model.Columns + BackingMargin, _model.Rows + BackingMargin, 1f);
            }

            var pool = new PrefabPool<SpriteRenderer>(_cellPrefab, _cellsRoot, _model.Count);
            for (var i = 0; i < _model.Count; i++)
            {
                var cell = pool.Get();
                cell.transform.localPosition = CellPosition(i);
                cell.transform.localScale = Vector3.one * _tileFill;
                cell.color = CellColor;
            }
        }

        private void OnBoardChanged(BoardModel model)
        {
            var events = model.Events;
            for (var i = 0; i < events.Count; i++)
                Play(events[i]);
            RefreshNeeded();
        }

        /// <summary>Галочка «нужно для заказа» ровно на фруктах, которые закрывают активные заказы.</summary>
        private void RefreshNeeded()
        {
            for (var i = 0; i < _views.Length; i++)
                if (_views[i] != null)
                    _views[i].SetNeeded(_orders.IsNeeded(_views[i].Level));
        }

        private void Play(in BoardEvent e)
        {
            switch (e.Type)
            {
                case BoardEventType.Reset:
                    Rebuild();
                    break;
                case BoardEventType.Spawned:
                    Spawn(e.To, e.Level, 0f, _anim.spawnSec);
                    break;
                case BoardEventType.Moved:
                    Relocate(e.From, e.To, _anim.moveSec);
                    break;
                case BoardEventType.Swapped:
                {
                    var a = _views[e.From];
                    var b = _views[e.To];
                    _views[e.From] = b;
                    _views[e.To] = a;
                    MoveView(a, e.To, _anim.moveSec);
                    MoveView(b, e.From, _anim.moveSec);
                    break;
                }
                case BoardEventType.Merged:
                    Vanish(e.From, e.To);
                    Vanish(e.To, e.To);
                    Spawn(e.To, e.Level, _mergePop, _anim.mergeSec);
                    PlayMergeFx(e.To, e.Level);
                    break;
                case BoardEventType.Absorbed:
                    Vanish(e.From, e.To);
                    break;
                case BoardEventType.TopMerged:
                    Vanish(e.From, e.To);
                    Vanish(e.To, e.To);
                    PlayMergeFx(e.To, _chain.MaxLevel);
                    break;
                case BoardEventType.BoxOpened:
                    OpenBox(e.To, e.Level);
                    break;
                case BoardEventType.Delivered:
                    FlyToOrder(e.From, e.To);
                    break;
                case BoardEventType.Eaten:
                    Vanish(e.From, e.From);
                    break;
            }
        }

        private void PlayMergeFx(int cell, int level)
        {
            var data = _chain.Get(level);
            _mergeFx.Play(CellPosition(cell), data != null ? data.tint : Color.white);
        }

        private void Rebuild()
        {
            _dragged = null;
            for (var i = 0; i < _views.Length; i++)
            {
                if (_views[i] != null)
                    Release(_views[i]);
                _views[i] = null;
                if (_boxes[i] != null)
                    ReleaseBox(_boxes[i]);
                _boxes[i] = null;
                var cell = _model[i];
                if (cell.IsFruit)
                    Spawn(i, cell.Level, 1f, 0f);
                else if (cell.IsBox)
                    PlaceBox(i);
            }
        }

        /// <summary>Новый фрукт в клетке; fromScale = 0 — вырастает с нуля, 1.2 — «пружина» после слияния.</summary>
        private void Spawn(int cell, int level, float fromScale, float duration)
        {
            var data = _chain.Get(level);
            if (data == null)
            {
                GameLog.Error(nameof(BoardView), $"Нет FruitData для ступени {level}.");
                return;
            }

            var view = _fruitPool.Get();
            if (view.ReleaseAction == null)
                view.Bind(Release);
            view.Setup(data);
            view.transform.localPosition = CellPosition(cell);
            _views[cell] = view;

            if (duration <= 0f)
                return;
            view.transform.localScale = view.BaseScale * fromScale;
            _tweens.ScaleTo(view.transform, view.BaseScale, duration, Ease.OutBack, cell);
        }

        private void Relocate(int from, int to, float duration)
        {
            var view = _views[from];
            _views[from] = null;
            _views[to] = view;
            MoveView(view, to, duration);
        }

        private void MoveView(FruitView view, int to, float duration)
        {
            if (view == null)
                return;
            _tweens.MoveTo(view.transform, CellPosition(to), duration, Ease.OutQuad, to);
        }

        /// <summary>Фрукт из клетки from съезжается в target, сжимается и возвращается в пул.</summary>
        private void Vanish(int from, int target)
        {
            var view = _views[from];
            _views[from] = null;
            if (view == null)
                return;

            if (view == _dragged)
                _dragged = null;
            _tweens.ScaleTo(view.transform, Vector3.zero, _anim.mergeSec, Ease.OutQuad);
            _tweens.MoveTo(view.transform, CellPosition(target), _anim.mergeSec, Ease.OutQuad, target, view.ReleaseAction);
        }

        /// <summary>Фрукт летит в карточку заказа и исчезает в ней.</summary>
        private void FlyToOrder(int cell, int slot)
        {
            var view = _views[cell];
            _views[cell] = null;
            if (view == null)
                return;
            if (view == _dragged)
                _dragged = null;

            var layout = _ctx.Layout.Current;
            var target = layout.ScreenToWorld(layout.OrderSlotRect(slot, _orders.SlotCount).center);
            view.SetNeeded(false);
            view.SetDragging(true);
            _tweens.ScaleTo(view.transform, _deliverScale, _anim.deliverSec, Ease.OutQuad);
            _tweens.MoveTo(view.transform, new Vector3(target.x, target.y, 0f), _anim.deliverSec, Ease.OutCubic,
                TweenRunner.NoLock, view.ReleaseAction);
        }

        private void PlaceBox(int cell)
        {
            var box = _boxPool.Get();
            if (box.ReleaseAction == null)
                box.Bind(ReleaseBox);
            box.transform.localPosition = CellPosition(cell);
            box.transform.localScale = Vector3.one * _tileFill;
            _boxes[cell] = box;
        }

        /// <summary>Ящик сжимается и исчезает; если внутри был фрукт — он выпрыгивает на его месте.</summary>
        private void OpenBox(int cell, int level)
        {
            var box = _boxes[cell];
            _boxes[cell] = null;
            if (box != null)
                _tweens.ScaleTo(box.transform, Vector3.zero, _anim.mergeSec, Ease.OutQuad, cell, box.ReleaseAction);
            if (level > 0)
                Spawn(cell, level, 0f, _anim.spawnSec);
        }

        private void ReleaseBox(BoxView box)
        {
            _tweens.KillTarget(box.transform);
            _boxPool.Release(box);
        }

        private void Release(FruitView view)
        {
            _tweens.KillTarget(view.transform);
            _fruitPool.Release(view);
        }
    }
}
