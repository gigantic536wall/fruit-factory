using System.Collections.Generic;
using FruitFactory.Core.Tweening;
using FruitFactory.Gameplay.Layout;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Pests;
using TMPro;
using UnityEngine;

namespace FruitFactory.Gameplay.View
{
    /// <summary>
    /// Червяки и ведро. Только показывает PestService: червяк ползёт по клеткам, над едящим — сколько ходов
    /// осталось до конца фрукта, убранный летит в ведро. Ведро видно на уровнях, где бывают червяки.
    /// Перетаскивание червяка ведёт DragController (BeginDrag / Follow / ReturnToCell).
    /// </summary>
    public sealed class PestView
    {
        private const string SortingLayer = "Drag";
        private const float WormSize = 0.78f;
        private const float BucketFill = 0.9f;
        private const float CounterHeight = 0.34f;
        private const float MoveSec = 0.22f;
        private const float BinSec = 0.3f;

        private readonly GameContext _ctx;
        private readonly PestService _pests;
        private readonly Transform _root;
        private readonly Sprite _wormSprite;
        private readonly TMP_FontAsset _font;
        private readonly SpriteRenderer _bucket;
        private readonly Dictionary<int, Item> _items = new Dictionary<int, Item>();
        private readonly Stack<Item> _free = new Stack<Item>();
        private Item _dragged;

        private sealed class Item
        {
            public int Id;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public TextMeshPro Counter;
        }

        public PestView(Transform parent, GameContext ctx, Sprite worm, Sprite bucket)
        {
            _ctx = ctx;
            _pests = ctx.Level.Pests;
            _wormSprite = worm;
            _font = ctx.Config.UiFont;
            _root = new GameObject("Pests").transform;
            _root.SetParent(parent, false);

            _bucket = new GameObject("Bucket").AddComponent<SpriteRenderer>();
            _bucket.transform.SetParent(_root, false);
            _bucket.sprite = bucket;
            _bucket.sortingLayerName = "Board";
            _bucket.sortingOrder = 5;

            _pests.Changed += OnChanged;
            ctx.Layout.LayoutChanged += _ => PlaceAll();
            ctx.Level.StateChanged += _ => RefreshBucket();
            PlaceAll();
        }

        /// <summary>Центр ведра в мире — сюда бросают червяка.</summary>
        public Vector2 BucketPosition => _bucket.transform.position;

        /// <summary>Радиус ведра в клетках для попадания при броске.</summary>
        public float BucketRadius => _bucket.transform.localScale.x * 0.6f;

        public bool BucketVisible => _bucket.enabled;

        public Transform BeginDrag(int id)
        {
            if (!_items.TryGetValue(id, out var item))
                return null;
            _ctx.Tweens.KillTarget(item.Transform);
            _dragged = item;
            item.Transform.localScale = Vector3.one * WormSize * 1.15f;
            item.Renderer.sortingOrder = 20;
            return item.Transform;
        }

        public void ReturnToCell(int id)
        {
            if (!_items.TryGetValue(id, out var item))
                return;
            _dragged = null;
            item.Renderer.sortingOrder = 10;
            item.Transform.localScale = Vector3.one * WormSize;
            var worm = _pests.Get(id);
            if (worm != null)
                _ctx.Tweens.MoveTo(item.Transform, CellPosition(worm.Cell), MoveSec, Ease.OutQuad);
        }

        private void OnChanged(PestService pests)
        {
            var events = pests.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Type)
                {
                    case PestEventType.Reset:
                        Rebuild();
                        break;
                    case PestEventType.Spawned:
                    {
                        var item = Show(e.WormId, e.To);
                        item.Transform.localScale = Vector3.zero;
                        _ctx.Tweens.ScaleTo(item.Transform, Vector3.one * WormSize, MoveSec * 1.5f, Ease.OutBack);
                        break;
                    }
                    case PestEventType.Moved:
                        if (_items.TryGetValue(e.WormId, out var moved))
                        {
                            moved.Renderer.flipX = _ctx.Board.X(e.To) < _ctx.Board.X(e.From);
                            _ctx.Tweens.MoveTo(moved.Transform, CellPosition(e.To), MoveSec, Ease.OutQuad);
                        }

                        break;
                    case PestEventType.Arrived:
                    case PestEventType.Bite:
                        if (_items.TryGetValue(e.WormId, out var eater))
                        {
                            SetCounter(eater, e.Left);
                            eater.Transform.localScale = Vector3.one * WormSize * 1.12f;
                            _ctx.Tweens.ScaleTo(eater.Transform, Vector3.one * WormSize, MoveSec, Ease.OutBack);
                        }

                        break;
                    case PestEventType.Ate:
                        if (_items.TryGetValue(e.WormId, out var fed))
                            SetCounter(fed, 0);
                        break;
                    case PestEventType.Removed:
                        Bin(e.WormId);
                        break;
                }
            }

            RefreshBucket();
        }

        private void Rebuild()
        {
            foreach (var item in _items.Values)
                Hide(item);
            _items.Clear();
            _dragged = null;
            foreach (var worm in _pests.Worms)
            {
                var item = Show(worm.Id, worm.Cell);
                SetCounter(item, worm.IsEating ? _pests.BitesLeft(worm) : 0);
            }

            RefreshBucket();
        }

        /// <summary>Убранный червяк летит в ведро и исчезает.</summary>
        private void Bin(int id)
        {
            if (!_items.TryGetValue(id, out var item))
                return;
            _items.Remove(id);
            if (_dragged == item)
                _dragged = null;
            SetCounter(item, 0);
            var target = _bucket.transform.position;
            _ctx.Tweens.ScaleTo(item.Transform, Vector3.zero, BinSec, Ease.Linear);
            _ctx.Tweens.MoveTo(item.Transform, new Vector3(target.x, target.y, 0f), BinSec, Ease.Linear,
                TweenRunner.NoLock, () => Hide(item));
            _bucket.transform.localScale *= 1.12f;
            _ctx.Tweens.ScaleTo(_bucket.transform, Vector3.one * BucketScale(), BinSec, Ease.OutBack);
        }

        private Item Show(int id, int cell)
        {
            var item = _free.Count > 0 ? _free.Pop() : Create();
            item.Id = id;
            item.Transform.gameObject.SetActive(true);
            item.Transform.localPosition = CellPosition(cell);
            item.Transform.localScale = Vector3.one * WormSize;
            item.Renderer.flipX = false;
            item.Renderer.sortingOrder = 10;
            SetCounter(item, 0);
            _items[id] = item;
            return item;
        }

        private void Hide(Item item)
        {
            _ctx.Tweens.KillTarget(item.Transform);
            item.Transform.gameObject.SetActive(false);
            _free.Push(item);
        }

        private Item Create()
        {
            var go = new GameObject("Worm");
            go.transform.SetParent(_root, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = _wormSprite;
            renderer.sortingLayerName = SortingLayer;
            var counter = WorldText.Create(go.transform, "Left", CounterHeight, Color.white, SortingLayer, _font, 12);
            counter.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            counter.outlineWidth = 0.25f;
            counter.outlineColor = new Color32(120, 20, 30, 255);
            return new Item { Transform = go.transform, Renderer = renderer, Counter = counter };
        }

        /// <summary>Над едящим червяком — сколько ходов осталось до конца фрукта.</summary>
        private static void SetCounter(Item item, int left)
        {
            item.Counter.enabled = left > 0;
            if (left > 0)
                item.Counter.text = left.ToString();
        }

        private void PlaceAll()
        {
            var layout = _ctx.Layout.Current;
            if (layout == null)
                return;
            var bucket = layout.ScreenToWorld(layout.Bucket.center);
            _bucket.transform.position = new Vector3(bucket.x, bucket.y, 0f);
            _bucket.transform.localScale = Vector3.one * BucketScale();
            foreach (var item in _items.Values)
            {
                var worm = _pests.Get(item.Id);
                if (worm != null && item != _dragged)
                    item.Transform.localPosition = CellPosition(worm.Cell);
            }

            RefreshBucket();
        }

        private float BucketScale()
        {
            var layout = _ctx.Layout.Current;
            return layout == null ? 1f : layout.Bucket.height / layout.CellSize * BucketFill;
        }

        /// <summary>Ведро — на уровнях с червяками (и пока хоть один на поле).</summary>
        private void RefreshBucket()
        {
            var level = _ctx.Level;
            var inLevel = level.State == LevelState.Playing || level.State == LevelState.Intro ||
                          level.State == LevelState.OutOfMoves;
            _bucket.enabled = inLevel && ((level.Setup != null && level.Setup.WormChance > 0f) || _pests.Count > 0);
        }

        private Vector3 CellPosition(int cell)
        {
            var world = _ctx.Layout.Current.CellToWorld(new Vector2Int(_ctx.Board.X(cell), _ctx.Board.Y(cell)));
            return new Vector3(world.x, world.y + 0.08f, 0f);
        }
    }
}
