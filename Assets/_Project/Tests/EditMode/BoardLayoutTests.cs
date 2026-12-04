using FruitFactory.Gameplay.Layout;
using NUnit.Framework;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    public class BoardLayoutTests
    {
        private const float Eps = 0.01f;

        private static readonly LayoutSpec Spec = new LayoutSpec();

        private static BoardLayout Full(float w, float h) =>
            BoardLayout.Compute(Spec, new Vector2(w, h), new Rect(0, 0, w, h));

        private static void AssertInside(Rect inner, Rect outer, string name)
        {
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - Eps, name + " слева за зоной");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - Eps, name + " снизу за зоной");
            Assert.LessOrEqual(inner.xMax, outer.xMax + Eps, name + " справа за зоной");
            Assert.LessOrEqual(inner.yMax, outer.yMax + Eps, name + " сверху за зоной");
        }

        private static void AssertNoOverlap(Rect a, Rect b, string name)
        {
            var overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            Assert.IsTrue(overlapX <= Eps || overlapY <= Eps, name + " перекрываются");
        }

        private static void AssertWholeLayoutFits(BoardLayout layout)
        {
            AssertInside(layout.Board, layout.SafeArea, "Поле");
            AssertInside(layout.Crate, layout.SafeArea, "Ящик");
            AssertInside(layout.Orders, layout.SafeArea, "Заказы");
            AssertInside(layout.TopBar, layout.SafeArea, "Верхняя полоса");
            AssertNoOverlap(layout.Board, layout.Crate, "Поле и ящик");
            AssertNoOverlap(layout.Board, layout.Orders, "Поле и заказы");
            AssertNoOverlap(layout.Board, layout.TopBar, "Поле и верхняя полоса");
            AssertNoOverlap(layout.Crate, layout.Orders, "Ящик и заказы");
            Assert.AreEqual(layout.Columns * layout.CellSize, layout.Board.width, Eps);
            Assert.AreEqual(layout.Rows * layout.CellSize, layout.Board.height, Eps);
        }

        [Test]
        public void Portrait_9x19_5_CellIsAtLeast180px_AndStackIsOrdersBoardCrate()
        {
            var layout = Full(1080, 2340);

            Assert.IsTrue(layout.IsPortrait);
            Assert.GreaterOrEqual(layout.CellSize, 180f);
            AssertWholeLayoutFits(layout);
            Assert.LessOrEqual(layout.Crate.yMax, layout.Board.yMin + Eps, "ящик под полем");
            Assert.GreaterOrEqual(layout.Orders.yMin, layout.Board.yMax - Eps, "заказы над полем");
            Assert.AreEqual(540f, layout.Board.center.x, Eps, "поле по центру");
        }

        [Test]
        public void Landscape_16x9_CrateLeft_OrdersRight_BoardCentered()
        {
            var layout = Full(1920, 1080);

            Assert.IsFalse(layout.IsPortrait);
            AssertWholeLayoutFits(layout);
            Assert.LessOrEqual(layout.Crate.xMax, layout.Board.xMin + Eps, "ящик слева");
            Assert.GreaterOrEqual(layout.Orders.xMin, layout.Board.xMax - Eps, "заказы справа");
            Assert.AreEqual(960f, layout.Board.center.x, Eps);
        }

        [TestCase(1080, 1440)] // 3:4
        [TestCase(1080, 2520)] // 9:21
        [TestCase(1440, 1080)] // 4:3
        [TestCase(2520, 1080)] // 21:9
        [TestCase(720, 1280)]
        [TestCase(1366, 768)]
        public void ExtremeAspects_Fit(int w, int h)
        {
            AssertWholeLayoutFits(Full(w, h));
        }

        [Test]
        public void SafeArea_WithNotch_IsRespected()
        {
            var safe = new Rect(0, 80, 1080, 2340 - 80 - 120);
            var layout = BoardLayout.Compute(Spec, new Vector2(1080, 2340), safe);

            AssertWholeLayoutFits(layout);
            // Критерий плана «≥ 180 px» — для полного экрана 1080 × 2340; вырез съедает 200 px высоты.
            Assert.GreaterOrEqual(layout.CellSize, 175f);
        }

        [Test]
        public void ScreenToCell_RoundTripsEveryCellCenter()
        {
            var layout = Full(1080, 2340);
            for (var x = 0; x < layout.Columns; x++)
            for (var y = 0; y < layout.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                Assert.IsTrue(layout.TryScreenToCell(layout.CellToScreen(cell), out var back));
                Assert.AreEqual(cell, back);
            }
        }

        [Test]
        public void ScreenToCell_Edges()
        {
            var layout = Full(1080, 2340);
            var board = layout.Board;

            Assert.IsTrue(layout.TryScreenToCell(board.min + new Vector2(0.5f, 0.5f), out var bottomLeft));
            Assert.AreEqual(new Vector2Int(0, 0), bottomLeft);

            Assert.IsTrue(layout.TryScreenToCell(board.max - new Vector2(0.5f, 0.5f), out var topRight));
            Assert.AreEqual(new Vector2Int(4, 6), topRight);

            // Граница между клетками (0,0) и (1,0): чуть левее — 0, чуть правее — 1.
            var border = board.xMin + layout.CellSize;
            layout.TryScreenToCell(new Vector2(border - 0.5f, board.yMin + 1f), out var left);
            layout.TryScreenToCell(new Vector2(border + 0.5f, board.yMin + 1f), out var right);
            Assert.AreEqual(0, left.x);
            Assert.AreEqual(1, right.x);

            Assert.IsFalse(layout.TryScreenToCell(board.min - new Vector2(0.5f, 0f), out _));
            Assert.IsFalse(layout.TryScreenToCell(new Vector2(board.xMax + 0.5f, board.center.y), out _));
            Assert.IsFalse(layout.TryScreenToCell(new Vector2(board.center.x, board.yMax + 0.5f), out _));
        }

        [Test]
        public void World_ScreenAndCell_Agree()
        {
            var layout = Full(1920, 1080);
            for (var x = 0; x < layout.Columns; x++)
            for (var y = 0; y < layout.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                var fromScreen = layout.ScreenToWorld(layout.CellToScreen(cell));
                Assert.AreEqual(layout.CellToWorld(cell).x, fromScreen.x, 1e-3f);
                Assert.AreEqual(layout.CellToWorld(cell).y, fromScreen.y, 1e-3f);
            }

            var p = new Vector2(123f, 456f);
            Assert.AreEqual(p.x, layout.WorldToScreen(layout.ScreenToWorld(p)).x, 1e-2f);
        }

        [Test]
        public void Camera_ShowsBoardWherePlanned()
        {
            // Экран → мир по формуле ортографической камеры должен совпасть с раскладкой.
            var layout = Full(1080, 2340);
            var halfHeight = layout.OrthographicSize;
            var halfWidth = halfHeight * 1080f / 2340f;
            var cam = layout.CameraPosition;

            Vector2 CameraScreenToWorld(Vector2 s) => new Vector2(
                cam.x + (s.x / 1080f - 0.5f) * 2f * halfWidth,
                cam.y + (s.y / 2340f - 0.5f) * 2f * halfHeight);

            var corner = layout.Board.min;
            var expected = layout.ScreenToWorld(corner);
            var actual = CameraScreenToWorld(corner);
            Assert.AreEqual(expected.x, actual.x, 1e-3f);
            Assert.AreEqual(expected.y, actual.y, 1e-3f);
            Assert.AreEqual(-2.5f, expected.x, 1e-3f, "левый край поля — x = -2,5");
            Assert.AreEqual(-3.5f, expected.y, 1e-3f, "нижний край поля — y = -3,5");
        }

        [Test]
        public void LayoutRig_AppliesCameraAndAnchors()
        {
            var root = new GameObject("Rig");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.transform.position = new Vector3(0f, 0f, -10f);
                var crate = new GameObject("Crate").transform;
                crate.SetParent(root.transform);
                var orders = new GameObject("Orders").transform;
                orders.SetParent(root.transform);

                var rig = root.AddComponent<LayoutRig>();
                SetPrivate(rig, "_camera", camera);
                SetPrivate(rig, "_crateAnchor", crate);
                SetPrivate(rig, "_ordersAnchor", orders);
                rig.Init(Spec);

                BoardLayout received = null;
                rig.LayoutChanged += l => received = l;
                rig.Apply(new Vector2(1080, 2340), new Rect(0, 0, 1080, 2340));

                Assert.AreSame(rig.Current, received);
                Assert.IsTrue(camera.orthographic);
                Assert.AreEqual(rig.Current.OrthographicSize, camera.orthographicSize, 1e-3f);
                Assert.AreEqual(-10f, camera.transform.position.z, 1e-3f);
                Assert.Less(crate.position.y, -3.5f, "якорь ящика под полем");
                Assert.Greater(orders.position.y, 3.5f, "якорь заказов над полем");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetPrivate(object target, string field, object value) =>
            target.GetType()
                .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(target, value);
    }
}
