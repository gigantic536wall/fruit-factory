using FruitFactory.Gameplay.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FruitFactory.Tests.EditMode
{
    /// <summary>Данные проекта проходят валидатор; валидатор ловит типичные ошибки.</summary>
    public class DataValidationTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        [Test]
        public void ProjectData_HasNoErrors()
        {
            var report = DataValidation.Validate(AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath));

            Assert.IsEmpty(report.Errors, string.Join("\n", report.Errors));
        }

        [Test]
        public void Validator_CatchesBrokenPricesCurveAndDuplicateIds()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var factory = config.Factory;
            var curve = config.LevelCurve;
            var prices = factory.prices;
            var max = curve.bands[0].orderMaxLevel;
            var fruitId = config.Chain.fruits[1].id;
            try
            {
                factory.prices = new[] { 10, 5 };
                curve.bands[0].orderMaxLevel = 11;
                config.Chain.fruits[1].id = config.Chain.fruits[0].id;

                var report = DataValidation.Validate(config);

                Assert.IsTrue(report.Errors.Exists(e => e.Contains("цен 2")), "число цен");
                Assert.IsTrue(report.Errors.Exists(e => e.Contains("не больше предыдущей")), "рост цен");
                Assert.IsTrue(report.Errors.Exists(e => e.Contains("заказы")), "orderMax > 10");
                Assert.IsTrue(report.Errors.Exists(e => e.Contains("уже занят")), "дубль id");
            }
            finally
            {
                factory.prices = prices;
                curve.bands[0].orderMaxLevel = max;
                config.Chain.fruits[1].id = fruitId;
            }
        }
    }
}
