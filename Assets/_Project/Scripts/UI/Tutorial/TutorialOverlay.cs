using FruitFactory.Core.Interfaces;
using FruitFactory.Core.Ticking;
using FruitFactory.Gameplay;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.Pests;
using FruitFactory.Gameplay.View;
using FruitFactory.UI.Localization;
using TMPro;
using UnityEngine;

namespace FruitFactory.UI.Tutorial
{
    /// <summary>
    /// Обучение действием на уровнях 1–5: рука показывает текущий шаг (тап по ящику, слияние, сдачу в заказ),
    /// над полем — одна строка текста. Шаг закрывается, когда игрок сделал это действие (событие поля).
    /// Если показать нечего (нет пары, нечего сдать) — рука показывает ящик, шаг не закрывается.
    /// </summary>
    public sealed class TutorialOverlay : ITickable
    {
        private const string SortingLayer = "FX";
        private const float HandSize = 0.72f;
        private const float DragSec = 1.1f;
        private const float HoldSec = 0.45f;
        private const float TapSec = 0.9f;
        private const float TextHeight = 0.36f;
        private const float PillHeight = 0.62f;
        private const float TextPadding = 0.6f;
        private const float PointsPerUnit = 10f;

        // Pivot руки — кончик пальца; палец касается цели чуть ниже центра, чтобы фрукт оставался виден.
        private static readonly Vector2 FingerOffset = new Vector2(0.08f, -0.18f);

        private readonly UIRoot _root;
        private readonly GameContext _ctx;
        private readonly GameObject _go;
        private readonly Transform _hand;
        private readonly SpriteRenderer _handSprite;
        private readonly SpriteRenderer _pill;
        private readonly TextMeshPro _text;

        private LevelSetup _setup;
        private TutorialLevelData _data;
        private int _step;
        private float _time;
        private TutorialHint _shown = (TutorialHint)(-1);
        private float _naturalWidth;

        public TutorialOverlay(UIRoot root, Transform parent)
        {
            _root = root;
            _ctx = root.Context;
            _go = new GameObject("TutorialOverlay");
            _go.transform.SetParent(parent, false);

            _pill = CreateSprite(_go.transform, "Pill", root.Theme.Rounded, new Color(0.1f, 0.06f, 0.03f, 0.72f), 50);
            _pill.drawMode = SpriteDrawMode.Sliced;
            _text = WorldText.Create(_pill.transform, "Text", TextHeight, Color.white, SortingLayer, root.Theme.Font, 51);

            _hand = new GameObject("Hand").transform;
            _hand.SetParent(_go.transform, false);
            _handSprite = CreateSprite(_hand, "Sprite", root.Theme.Hand != null ? root.Theme.Hand : root.Theme.Circle,
                Color.white, 53);
            _hand.localScale = Vector3.one * HandSize;

            _ctx.Level.StateChanged += OnLevelState;
            _ctx.Board.Changed += OnBoardChanged;
            _ctx.Level.Pests.Changed += OnPestsChanged;
            _root.Localization.Changed += OnLanguage;
            _ctx.Ticks.Register(this, TickPhase.View);
            _go.SetActive(false);
        }

        /// <summary>Текущий шаг или -1, если подсказок нет (для тестов и отладки).</summary>
        public int Step => _data != null && _step < _data.hints.Length ? _step : -1;

        public void Dispose()
        {
            _ctx.Level.StateChanged -= OnLevelState;
            _ctx.Board.Changed -= OnBoardChanged;
            _ctx.Level.Pests.Changed -= OnPestsChanged;
            _root.Localization.Changed -= OnLanguage;
        }

        public void Tick(float deltaTime)
        {
            var hint = CurrentHint(out var active);
            var visible = active && _ctx.Level.State == LevelState.Playing && !_root.AnyScreenOpen;
            if (_go.activeSelf != visible)
                _go.SetActive(visible);
            if (!visible)
                return;

            if (hint != _shown)
            {
                _shown = hint;
                _time = 0f;
                RefreshText();
            }

            _time += deltaTime;
            PlaceText();
            Animate(hint);
        }

        private TutorialHint CurrentHint(out bool active)
        {
            active = _data != null && _step < _data.hints.Length;
            if (active)
                return _data.hints[_step];

            // Первый червяк в жизни игрока: показать, что его тащат в ведро.
            active = !_ctx.Progress.wormTipDone && _ctx.Level.Pests.Count > 0;
            return active ? TutorialHint.BinWorm : TutorialHint.TapCrate;
        }

        private void OnPestsChanged(PestService pests)
        {
            var events = pests.Events;
            for (var i = 0; i < events.Count; i++)
                if (events[i].Type == PestEventType.Removed)
                    _ctx.Progress.wormTipDone = true;
        }

        /// <summary>Новая попытка (карточка уровня или продолжение из снимка) — подсказки с первого шага.</summary>
        private void OnLevelState(LevelState state)
        {
            var setup = _ctx.Level.Setup;
            if (state == LevelState.Menu || (state != LevelState.Intro && setup == _setup))
                return;
            _setup = setup;
            _data = setup != null ? setup.Tutorial : null;
            _step = 0;
            _shown = (TutorialHint)(-1);
        }

        /// <summary>Действие игрока закрывает шаг, если совпало с показанным.</summary>
        private void OnBoardChanged(BoardModel board)
        {
            if (_ctx.Level.State != LevelState.Playing)
                return;
            var hint = CurrentHint(out var active);
            if (!active)
                return;

            var events = board.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var type = events[i].Type;
                var done = hint == TutorialHint.TapCrate && type == BoardEventType.Spawned
                    || hint == TutorialHint.Merge && (type == BoardEventType.Merged || type == BoardEventType.TopMerged)
                    || hint == TutorialHint.Deliver && type == BoardEventType.Delivered;
                if (done)
                {
                    _step++;
                    return;
                }
            }
        }

        private void OnLanguage() => RefreshText();

        private void RefreshText()
        {
            string key;
            switch (_shown)
            {
                case TutorialHint.Merge:
                    key = LocKeys.TutorialMerge;
                    break;
                case TutorialHint.Deliver:
                    key = LocKeys.TutorialDeliver;
                    break;
                case TutorialHint.BinWorm:
                    key = LocKeys.TutorialWorm;
                    break;
                default:
                    key = LocKeys.TutorialTap;
                    break;
            }

            _text.text = _root.Localization.Get(key);
            _text.fontSize = TextHeight * PointsPerUnit;
            _naturalWidth = _text.GetPreferredValues(_text.text).x;
        }

        /// <summary>
        /// Плашка с текстом — на верхнем ряду поля (в обучающих раскладках он пуст). Длинная строка уменьшается,
        /// чтобы остаться одной строкой в ширину поля.
        /// </summary>
        private void PlaceText()
        {
            var layout = _ctx.Layout.Current;
            var top = layout.ScreenToWorld(new Vector2(layout.Board.center.x, layout.Board.yMax));
            _pill.transform.position = new Vector3(top.x, top.y - 0.5f, 0f);
            var maxText = layout.Columns - 0.2f - TextPadding;
            var scale = _naturalWidth > maxText ? maxText / _naturalWidth : 1f;
            _text.fontSize = TextHeight * PointsPerUnit * scale;
            var width = _naturalWidth * scale + TextPadding;
            _pill.size = new Vector2(width, PillHeight);
            _text.rectTransform.sizeDelta = new Vector2(width, PillHeight);
        }

        private void Animate(TutorialHint hint)
        {
            Vector2 from, to;
            if (!Targets(hint, out from, out to))
            {
                Pulse(CratePosition());
                return;
            }

            if (hint == TutorialHint.TapCrate)
            {
                Pulse(from);
                return;
            }

            // Перетаскивание: рука стоит, едет к цели, стоит, исчезает; петля.
            var cycle = HoldSec + DragSec + HoldSec;
            var t = _time % cycle;
            var k = Mathf.Clamp01((t - HoldSec) / DragSec);
            k = k * k * (3f - 2f * k);
            _hand.position = Vector2.Lerp(from, to, k) + FingerOffset;
            var pressed = t > HoldSec * 0.5f && t < HoldSec + DragSec + HoldSec * 0.5f;
            _hand.localScale = Vector3.one * HandSize * (pressed ? 0.85f : 1f);
            SetHandAlpha(t > cycle - 0.15f ? 0f : 1f);
        }

        private void Pulse(Vector2 at)
        {
            _hand.position = at + FingerOffset;
            var phase = (_time % TapSec) / TapSec;
            _hand.localScale = Vector3.one * HandSize * (phase < 0.25f ? 0.82f : 1f);
            SetHandAlpha(1f);
        }

        private void SetHandAlpha(float alpha)
        {
            var color = _handSprite.color;
            color.a = alpha;
            _handSprite.color = color;
        }

        /// <summary>Откуда и куда ведёт рука для шага. false — показать нечего.</summary>
        private bool Targets(TutorialHint hint, out Vector2 from, out Vector2 to)
        {
            from = to = default;
            switch (hint)
            {
                case TutorialHint.TapCrate:
                    from = to = CratePosition();
                    return true;
                case TutorialHint.Merge:
                    if (!FindPair(out var a, out var b))
                        return false;
                    from = CellPosition(a);
                    to = CellPosition(b);
                    return true;
                case TutorialHint.BinWorm:
                {
                    var worms = _ctx.Level.Pests.Worms;
                    if (worms.Count == 0)
                        return false;
                    from = CellPosition(worms[0].Cell);
                    var rig = _ctx.Layout.Current;
                    to = rig.ScreenToWorld(rig.Bucket.center);
                    return true;
                }
                case TutorialHint.Deliver:
                    if (!FindDelivery(out var cell, out var slot))
                        goto case TutorialHint.Merge; // сдать нечего — сначала слить
                    from = CellPosition(cell);
                    var layout = _ctx.Layout.Current;
                    to = layout.ScreenToWorld(layout.OrderSlotRect(slot, _ctx.Level.Orders.SlotCount).center);
                    return true;
            }

            return false;
        }

        /// <summary>Пара для слияния; сначала та, чей результат нужен заказу.</summary>
        private bool FindPair(out int from, out int to)
        {
            from = to = -1;
            var board = _ctx.Board;
            var orders = _ctx.Level.Orders;
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < board.Count; i++)
                {
                    if (!board[i].IsFruit)
                        continue;
                    if (pass == 0 && !orders.IsNeeded(board[i].Level + 1))
                        continue;
                    for (var j = i + 1; j < board.Count; j++)
                    {
                        if (!_ctx.MergeRules.CanMerge(board, i, j))
                            continue;
                        from = i;
                        to = j;
                        return true;
                    }
                }
            }

            return false;
        }

        private bool FindDelivery(out int cell, out int slot)
        {
            var board = _ctx.Board;
            var orders = _ctx.Level.Orders;
            for (cell = 0; cell < board.Count; cell++)
            {
                if (!board[cell].IsFruit)
                    continue;
                slot = orders.FindSlotNeeding(board[cell].Level);
                if (slot >= 0)
                    return true;
            }

            cell = slot = -1;
            return false;
        }

        private Vector2 CellPosition(int index)
        {
            var board = _ctx.Board;
            return _ctx.Layout.Current.CellToWorld(new Vector2Int(board.X(index), board.Y(index)));
        }

        private Vector2 CratePosition()
        {
            var layout = _ctx.Layout.Current;
            return layout.ScreenToWorld(layout.Crate.center);
        }

        private static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerName = SortingLayer;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
