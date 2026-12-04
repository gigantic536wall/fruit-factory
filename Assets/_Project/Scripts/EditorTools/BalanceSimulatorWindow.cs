using System.Text;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.Simulation;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Balance Simulator: отчёт по уровням и Recalibrate — пересчёт LevelCurve.rows[].moves
    /// под целевые доли побед раздела 6 для «среднего» игрока.
    /// </summary>
    internal sealed class BalanceSimulatorWindow : EditorWindow
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        private int _runs = 300;
        private int _juiceTier = 1;
        private const int MaxPasses = 6;

        private ulong _seed = BalanceSimulator.CalibrationSeed;

        private Vector2 _scroll;
        private string _report = string.Empty;

        [MenuItem("Tools/Balance Simulator")]
        public static void Open() => GetWindow<BalanceSimulatorWindow>("Balance Simulator");

        private void OnGUI()
        {
            _runs = EditorGUILayout.IntSlider("Прогонов на уровень", _runs, 50, 3000);
            _juiceTier = EditorGUILayout.IntSlider("Соковый цех", _juiceTier, 0, 3);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Отчёт"))
                    _report = string.Join("\n", new BalanceSimulator(LoadConfig(), _juiceTier).Report(_runs, PlayerProfile.Average, _seed));
                if (GUILayout.Button("Recalibrate"))
                    _report = Recalibrate(LoadConfig(), _runs, _juiceTier, _seed);
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.TextArea(_report, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Пересчитать ходы всех строк LevelCurve: медиана покупок фабрики к уровню (прохождения «среднего» игрока),
        /// ходы = квантиль тапов под целевую долю побед − бонус Склада; проходы повторяются до неподвижной точки.
        /// </summary>
        public static string Recalibrate(GameConfig config, int runs, int juiceTier, ulong seed)
        {
            var simulator = new BalanceSimulator(config, juiceTier);
            var curve = config.LevelCurve;
            var sb = new StringBuilder();
            var before = new int[curve.rows.Length];
            for (var i = 0; i < before.Length; i++)
                before[i] = curve.rows[i].moves;

            Undo.RecordObject(curve, "Recalibrate LevelCurve");
            // Неподвижная точка: ходы меняют монеты и покупки, покупки — нужные ходы. Повторяем, пока медианы
            // покупок не перестанут меняться (обычно 2–4 прохода).
            int[] medians = null;
            for (var pass = 0; pass < MaxPasses; pass++)
            {
                var next = simulator.MedianPurchases(curve.rows.Length, BalanceSimulator.CalibrationPlaythroughs, seed);
                if (medians != null && System.Linq.Enumerable.SequenceEqual(medians, next))
                    break;
                medians = next;
                for (var level = 1; level <= curve.rows.Length; level++)
                {
                    var taps = simulator.Distribution(level, runs, PlayerProfile.Average, seed, medians[level - 1]);
                    var store = simulator.CurrentEffects.ExtraMoves;
                    var target = BalanceSimulator.TargetWinRate(level);
                    curve.rows[level - 1].moves = System.Math.Max(1, BalanceSimulator.MovesForWinRate(taps, target) - store);
                }
            }

            for (var level = 1; level <= curve.rows.Length; level++)
                sb.AppendLine($"{level,2}: {before[level - 1],3} → {curve.rows[level - 1].moves,3}  покупок к уровню {medians[level - 1],2}  цель {BalanceSimulator.TargetWinRate(level):P0}");

            EditorUtility.SetDirty(curve);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        private static GameConfig LoadConfig() => AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
    }
}
