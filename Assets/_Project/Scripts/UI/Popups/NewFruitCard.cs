using FruitFactory.Core.Tweening;
using FruitFactory.UI.Localization;
using FruitFactory.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.UI.Popups
{
    /// <summary>
    /// «Новый фрукт!»: карточка с фруктом, названием и бонусом коллекции выпрыгивает над полем и уходит сама.
    /// Касания не перехватывает; несколько открытий подряд показываются по очереди.
    /// </summary>
    public sealed class NewFruitCard
    {
        private const float ShowSeconds = 1.7f;
        private const float PopSeconds = 0.22f;
        private const float HideSeconds = 0.18f;
        private const int QueueCapacity = 10;

        private readonly UIRoot _root;
        private readonly RectTransform _rect;
        private readonly Image _icon;
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _name;
        private readonly TextMeshProUGUI _bonus;
        private readonly int[] _queueLevels = new int[QueueCapacity];
        private readonly int[] _queueBonuses = new int[QueueCapacity];
        private int _queued;
        private float _age = -1f;

        public NewFruitCard(UIRoot root, RectTransform parent)
        {
            _root = root;
            var theme = root.Theme;
            var card = Ui.Image(parent, "NewFruitCard", theme.Rounded, theme.CardColor);
            _rect = Ui.Place(card.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(720f, 260f));

            _icon = Ui.Image(_rect, "Icon", null, Color.white);
            Ui.Place(_icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(190f, 190f), new Vector2(130f, 0f));
            _icon.preserveAspect = true;

            _title = Ui.Text(_rect, "Title", theme.Heavy, 52f, theme.PrimaryColor, TextAlignmentOptions.Left);
            Ui.Stretch(_title.rectTransform, 250f, 150f, 24f, 20f);
            _name = Ui.Text(_rect, "Name", theme.Font, 46f, theme.DarkText, TextAlignmentOptions.Left);
            Ui.Stretch(_name.rectTransform, 250f, 80f, 24f, 100f);
            _bonus = Ui.Text(_rect, "Bonus", theme.Font, 42f, theme.SecondaryColor, TextAlignmentOptions.Left);
            Ui.Stretch(_bonus.rectTransform, 250f, 20f, 24f, 170f);

            _rect.gameObject.SetActive(false);
            root.Context.Collection.Discovered += OnDiscovered;
        }

        public void Dispose() => _root.Context.Collection.Discovered -= OnDiscovered;

        public bool IsShowing => _age >= 0f;

        public void Tick(float deltaTime)
        {
            if (_age < 0f)
            {
                if (_queued > 0)
                    ShowNext();
                return;
            }

            _age += deltaTime;
            float scale;
            if (_age < PopSeconds)
                scale = Easing.Evaluate(Ease.OutBack, _age / PopSeconds);
            else if (_age > ShowSeconds - HideSeconds)
                scale = Mathf.Clamp01((ShowSeconds - _age) / HideSeconds);
            else
                scale = 1f;
            _rect.localScale = Vector3.one * scale;

            if (_age >= ShowSeconds)
            {
                _age = -1f;
                _rect.gameObject.SetActive(false);
            }
        }

        private void OnDiscovered(int level, int bonus)
        {
            if (_queued >= QueueCapacity)
                return;
            _queueLevels[_queued] = level;
            _queueBonuses[_queued] = bonus;
            _queued++;
        }

        private void ShowNext()
        {
            var level = _queueLevels[0];
            var bonus = _queueBonuses[0];
            _queued--;
            for (var i = 0; i < _queued; i++)
            {
                _queueLevels[i] = _queueLevels[i + 1];
                _queueBonuses[i] = _queueBonuses[i + 1];
            }

            var fruit = _root.Context.Config.Chain.Get(level);
            if (fruit == null)
                return;
            var loc = _root.Localization;
            _icon.sprite = fruit.sprite;
            _title.text = loc.Get(LocKeys.CollectionNew);
            _name.text = loc.Get(LocKeys.Fruit(fruit.id));
            _bonus.text = bonus > 0 ? "+" + bonus : string.Empty;
            _age = 0f;
            _rect.localScale = Vector3.zero;
            _rect.SetAsLastSibling();
            _rect.gameObject.SetActive(true);
        }
    }
}
