using FruitFactory.Gameplay.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Ассеты конфигов на месте и совпадают со стартовыми значениями плана (раздел 11).</summary>
    public class ConfigDefaultsTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        [Test]
        public void GameConfig_Exists_AndAllReferencesAreSet()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            Assert.IsNotNull(config, ConfigPath);
            Assert.IsEmpty(config.FindMissingReferences());
            Assert.Greater(config.TweenCapacity, 0);
        }

        [Test]
        public void BoardConfig_Is5x7()
        {
            var board = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath).Board;

            Assert.AreEqual(5, board.Columns);
            Assert.AreEqual(7, board.Rows);
            Assert.AreEqual(35, board.CellCount);
        }

        [Test]
        public void AnimConfig_MatchesPlan()
        {
            var anim = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath).Anim;

            Assert.AreEqual(0.15f, anim.spawnSec, 1e-6f);
            Assert.AreEqual(0.12f, anim.moveSec, 1e-6f);
            Assert.AreEqual(0.18f, anim.mergeSec, 1e-6f);
            Assert.AreEqual(0.35f, anim.deliverSec, 1e-6f);
            Assert.AreEqual(1.15f, anim.liftScale, 1e-6f);
            Assert.AreEqual(0.4f, anim.dragOffsetCells, 1e-6f);
            Assert.AreEqual(0.6f, anim.dropRadiusCells, 1e-6f);
        }

        [Test]
        public void MainScene_IsTheOnlyBuildScene()
        {
            var scenes = EditorBuildSettings.scenes;

            Assert.AreEqual(1, scenes.Length);
            Assert.AreEqual("Assets/_Project/Scenes/Main.unity", scenes[0].path);
        }
    }
}
