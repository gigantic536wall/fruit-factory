using FruitFactory.Core.Random;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.View;
using UnityEngine;

namespace FruitFactory.Gameplay.DebugTools
{
    /// <summary>
    /// «Модель поверх вида»: номер ступени из BoardModel над каждой клеткой; красный — вид расходится с моделью.
    /// Надписи латиницей: встроенный шрифт WebGL без кириллицы. Кнопки «Заполнить поле», «Очистить», «+5 ходов», «Уровень +1», переключатель «сочного слияния». Показывается в редакторе, development-сборках, с галкой _showInBuilds
    /// или в WebGL с «debug» в адресе. Папка названа DebugTools, чтобы namespace не прятал UnityEngine.Debug.
    /// </summary>
    public sealed class BoardDebugOverlay : MonoBehaviour
    {
        [SerializeField] private bool _showInBuilds;
        [Tooltip("Максимальная ступень при «Заполнить поле».")]
        [Range(1, 10)] [SerializeField] private int _fillMaxLevel = 3;

        private const int ExtraMoves = 5;

        private GameContext _ctx;
        private BoardView _view;
        private SeededRandom _rng;
        private bool _showModel = true;
        private GUIStyle _ok;
        private GUIStyle _bad;
        private ulong _fillSeed = 1;

        /// <summary>Сколько клеток расходятся с видом на последнем кадре.</summary>
        public int Mismatches { get; private set; }

        public void Init(GameContext ctx, BoardView view)
        {
            _ctx = ctx;
            _view = view;
        }

        private bool Visible => _ctx != null &&
                                (Application.isEditor || UnityEngine.Debug.isDebugBuild || _showInBuilds || _urlDebug);

        private bool _urlDebug;

        private void Awake() =>
            // В WebGL оверлей можно включить без пересборки: …/index.html?debug
            _urlDebug = Application.platform == RuntimePlatform.WebGLPlayer &&
                        Application.absoluteURL.IndexOf("debug", System.StringComparison.OrdinalIgnoreCase) >= 0;

        private void OnGUI()
        {
            if (!Visible)
                return;

            EnsureStyles();
            var scale = Mathf.Max(1f, Screen.height / 1080f);
            var buttonSize = new Vector2(220f, 56f) * scale;
            GUI.skin.button.fontSize = Mathf.RoundToInt(22 * scale);

            var row = 0;
            if (Button(ref row, buttonSize, "Fill board"))
                Fill();
            if (Button(ref row, buttonSize, "Clear"))
                Clear();
            if (Button(ref row, buttonSize, "+5 moves"))
                _ctx.Level.AddMoves(ExtraMoves);
            if (Button(ref row, buttonSize, "Level +1"))
                _ctx.Level.NextLevel();
            if (Button(ref row, buttonSize, "+1000 coins"))
                _ctx.Economy.Add(1000);
            var factory = _ctx.Factory;
            for (var s = 0; s < factory.StationCount; s++)
            {
                var station = factory.Station(s);
                if (Button(ref row, buttonSize, $"{station.id} {factory.LevelOf(s)}/{station.MaxLevel} ({factory.NextPrice})"))
                    factory.TryUpgrade(s);
            }
            _ctx.MergeRules.JuicyMerge = GUI.Toggle(NextRect(ref row, buttonSize), _ctx.MergeRules.JuicyMerge, " Juicy merge");
            _showModel = GUI.Toggle(NextRect(ref row, buttonSize), _showModel, " Model");

            Mismatches = CountMismatches();
            GUI.Label(NextRect(ref row, new Vector2(buttonSize.x * 2, buttonSize.y)),
                Mismatches == 0 ? "View = model" : $"Mismatches: {Mismatches}", Mismatches == 0 ? _ok : _bad);
            // Состояние для отладки в браузере: пауза, уровень, ходы, ввод.
            GUI.Label(NextRect(ref row, new Vector2(buttonSize.x * 3, buttonSize.y)),
                $"pause {_ctx.Pause.Reasons}  {_ctx.Level.State}  moves {_ctx.Moves.Left}", _ok);
            GUI.Label(NextRect(ref row, new Vector2(buttonSize.x * 3, buttonSize.y)),
                $"ptr {(_ctx.Input.IsPressed ? "down" : "up")} {_ctx.Input.Position:F0}  touches {UnityEngine.Input.touchCount}", _ok);

            if (_showModel)
                DrawModel(scale);
        }

        private static Rect NextRect(ref int row, Vector2 size)
        {
            var rect = new Rect(10, 10 + row * (size.y + 8), size.x, size.y);
            row++;
            return rect;
        }

        private static bool Button(ref int row, Vector2 size, string text) => GUI.Button(NextRect(ref row, size), text);

        private void DrawModel(float scale)
        {
            var board = _ctx.Board;
            var layout = _ctx.Layout.Current;
            var size = 48f * scale;
            for (var i = 0; i < board.Count; i++)
            {
                var cell = board[i];
                if (cell.IsEmpty)
                    continue;
                var screen = layout.CellToScreen(new Vector2Int(board.X(i), board.Y(i)));
                var rect = new Rect(screen.x - layout.CellSize * 0.45f, Screen.height - screen.y - layout.CellSize * 0.45f, size, size);
                GUI.Label(rect, cell.ToString(), Matches(i) ? _ok : _bad);
            }
        }

        private int CountMismatches()
        {
            var count = 0;
            for (var i = 0; i < _ctx.Board.Count; i++)
                if (!Matches(i))
                    count++;
            return count;
        }

        private bool Matches(int index)
        {
            var cell = _ctx.Board[index];
            var view = _view.ViewAt(index);
            if (!cell.IsFruit)
                return view == null;
            return view != null && view.Level == cell.Level;
        }

        private void Fill()
        {
            _rng ??= new SeededRandom(_fillSeed);
            var board = _ctx.Board;
            for (var i = 0; i < board.Count; i++)
                if (board[i].IsEmpty)
                    board.Apply(new SpawnCommand(i, _rng.Range(1, _fillMaxLevel + 1)));
        }

        private void Clear()
        {
            var board = _ctx.Board;
            board.Restore(new BoardSnapshot { columns = board.Columns, rows = board.Rows, cells = new int[board.Count] });
            _fillSeed++;
            _rng = new SeededRandom(_fillSeed);
        }

        private void EnsureStyles()
        {
            if (_ok != null)
                return;
            _ok = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 28 };
            _ok.normal.textColor = Color.white;
            _bad = new GUIStyle(_ok);
            _bad.normal.textColor = Color.red;
        }
    }
}
