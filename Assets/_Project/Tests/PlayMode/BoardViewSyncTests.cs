using System.Collections;
using System.Reflection;
using FruitFactory.Core.Random;
using FruitFactory.Gameplay;
using FruitFactory.Gameplay.Board;
using FruitFactory.Gameplay.Commands;
using FruitFactory.Gameplay.Input;
using FruitFactory.Gameplay.Level;
using FruitFactory.Gameplay.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FruitFactory.Tests.PlayMode
{
    /// <summary>
    /// Сцена Main целиком: 200 быстрых перетаскиваний по кадру на каждое, затем вид обязан совпасть с моделью —
    /// ни одного потерянного или лишнего фрукта, все на своих клетках и в обычном масштабе.
    /// Ввод подаётся прямо в обработчики DragController, как будто его прислал PointerInput.
    /// </summary>
    public class BoardViewSyncTests
    {
        private const int Drags = 200;
        private const float SettleSeconds = 1f;
        private const float DragInterval = 0.08f;

        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator FastDrags_ViewMatchesModel()
        {
            Application.runInBackground = true;
            SceneManager.LoadScene("Main");
            yield return null;

            var view = Object.FindAnyObjectByType<BoardView>();
            Assert.IsNotNull(view, "в сцене нет BoardView");
            var ctx = view.Context;
            Assert.IsNotNull(ctx, "BoardView не инициализирован");
            var drag = Object.FindAnyObjectByType<DragController>();
            var press = Handler(drag, "OnPressed");
            var move = Handler(drag, "OnMoved");
            var release = Handler(drag, "OnReleased");

            var board = ctx.Board;
            var rng = new SeededRandom(2026);
            for (var i = 0; i < board.Count; i++)
                if (rng.NextFloat() < 0.7f)
                    board.Apply(new SpawnCommand(i, rng.Range(1, 4)));
            yield return null;

            var applied = 0;
            for (var n = 0; n < Drags; n++)
            {
                KeepPlaying(ctx);
                var from = RandomFruit(board, rng);
                if (from < 0)
                    break;
                var to = rng.Range(0, board.Count);
                var layout = ctx.Layout.Current;
                var fromScreen = layout.CellToScreen(new Vector2Int(board.X(from), board.Y(from)));
                // Фрукт висит над пальцем на dragOffsetCells — палец ведём ниже цели на столько же.
                var toScreen = layout.CellToScreen(new Vector2Int(board.X(to), board.Y(to))) -
                               new Vector2(0f, ctx.Config.Anim.dragOffsetCells * layout.CellSize);

                var before = BoardSnapshot.Encode(board[to]) * 1000 + BoardSnapshot.Encode(board[from]);
                press.Invoke(drag, new object[] { fromScreen });
                move.Invoke(drag, new object[] { Vector2.Lerp(fromScreen, toScreen, 0.5f) });
                move.Invoke(drag, new object[] { toScreen });
                release.Invoke(drag, new object[] { toScreen });
                if (BoardSnapshot.Encode(board[to]) * 1000 + BoardSnapshot.Encode(board[from]) != before)
                    applied++;

                // Быстрее человека: слияние длится 0,18 с, так что анимации перекрываются.
                yield return new WaitForSecondsRealtime(DragInterval);
            }

            Assert.Greater(applied, Drags / 4, "слишком мало перетаскиваний дошло до команды");

            var settleUntil = Time.realtimeSinceStartup + SettleSeconds;
            while (Time.realtimeSinceStartup < settleUntil)
                yield return null;

            AssertViewMatchesModel(ctx, view);
        }

        /// <summary>Перетаскивания работают только в Playing: начинаем уровень, после победы берём следующий.</summary>
        private static void KeepPlaying(GameContext ctx)
        {
            switch (ctx.Level.State)
            {
                case LevelState.Won:
                    ctx.Level.NextLevel();
                    ctx.Level.Begin();
                    break;
                case LevelState.OutOfMoves:
                    ctx.Level.AddMoves(5);
                    break;
                case LevelState.Menu:
                    ctx.Level.StartNext();
                    ctx.Level.Begin();
                    break;
                case LevelState.Intro:
                    ctx.Level.Begin();
                    break;
            }
        }

        private static MethodInfo Handler(DragController drag, string name)
        {
            var method = typeof(DragController).GetMethod(name, Private);
            Assert.IsNotNull(method, name);
            return method;
        }

        private static int RandomFruit(BoardModel board, SeededRandom rng)
        {
            var start = rng.Range(0, board.Count);
            for (var k = 0; k < board.Count; k++)
            {
                var i = (start + k) % board.Count;
                if (board[i].IsFruit)
                    return i;
            }

            return -1;
        }

        private static void AssertViewMatchesModel(GameContext ctx, BoardView view)
        {
            var board = ctx.Board;
            var activeFruits = 0;
            foreach (Transform child in view.transform.Find("Fruits"))
                if (child.gameObject.activeSelf)
                    activeFruits++;

            Assert.AreEqual(board.CountFruits(), activeFruits, "число фруктов на экране ≠ в модели");

            for (var i = 0; i < board.Count; i++)
            {
                var cell = board[i];
                var fruit = view.ViewAt(i);
                if (!cell.IsFruit)
                {
                    Assert.IsNull(fruit, $"клетка {i}: в модели пусто, а на экране фрукт");
                    continue;
                }

                Assert.IsNotNull(fruit, $"клетка {i}: фрукт потерян");
                Assert.AreEqual(cell.Level, fruit.Level, $"клетка {i}: ступень");
                Assert.Less(Vector3.Distance(view.CellPosition(i), fruit.transform.localPosition), 1e-3f, $"клетка {i}: позиция");
                Assert.Less(Vector3.Distance(fruit.BaseScale, fruit.transform.localScale), 1e-3f, $"клетка {i}: масштаб");
                Assert.IsFalse(view.IsBusy(i), $"клетка {i}: анимация не закончилась");
            }
        }
    }
}
