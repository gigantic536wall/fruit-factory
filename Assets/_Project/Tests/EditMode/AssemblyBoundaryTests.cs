using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assemblies;

namespace FruitFactory.Tests.EditMode
{
    public class AssemblyBoundaryTests
    {
        private const string OurPrefix = "FruitFactory.";
        private const string TestsPrefix = "FruitFactory.Tests.";
        private const string GuidPrefix = "GUID:";

        // Разрешённые ссылки между нашими сборками (раздел 8 / TASK 0.2).
        private static readonly Dictionary<string, string[]> Allowed = new Dictionary<string, string[]>
        {
            { "FruitFactory.Core", new string[0] },
            { "FruitFactory.Gameplay", new[] { "FruitFactory.Core" } },
            { "FruitFactory.UI", new[] { "FruitFactory.Core", "FruitFactory.Gameplay" } },
            { "FruitFactory.Platform", new[] { "FruitFactory.Core" } },
            { "FruitFactory.App", new[] { "FruitFactory.Core", "FruitFactory.Gameplay", "FruitFactory.UI", "FruitFactory.Platform" } },
            { "FruitFactory.Editor", new[] { "FruitFactory.Core", "FruitFactory.Gameplay", "FruitFactory.UI", "FruitFactory.Platform", "FruitFactory.App" } },
            { "FruitFactory.Tests.EditMode", new[] { "FruitFactory.Core", "FruitFactory.Gameplay", "FruitFactory.UI" } },
            { "FruitFactory.Tests.PlayMode", new[] { "FruitFactory.Core", "FruitFactory.Gameplay" } },
        };

        [Serializable]
        private class AsmdefData
        {
            public string name;
            public string[] references;
        }

        [Test]
        public void AsmdefReferences_AreAllowed()
        {
            var guids = AssetDatabase.FindAssets("t:AssemblyDefinitionAsset", new[] { "Assets/_Project" });
            Assert.IsNotEmpty(guids, "В Assets/_Project не найдено ни одного .asmdef");

            var errors = new List<string>();
            foreach (var guid in guids)
            {
                var asmdef = ReadAsmdef(AssetDatabase.GUIDToAssetPath(guid));
                if (!asmdef.name.StartsWith(OurPrefix, StringComparison.Ordinal))
                    continue;

                foreach (var reference in asmdef.references ?? new string[0])
                {
                    var target = ResolveReferenceName(reference);
                    if (target.StartsWith(OurPrefix, StringComparison.Ordinal))
                        CheckReference(asmdef.name, target, errors);
                }
            }

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void CompiledReferences_AreAllowed()
        {
            var ours = CurrentAssemblies.GetLoadedAssemblies()
                .Select(a => a.GetName().Name)
                .Where(n => n.StartsWith(OurPrefix, StringComparison.Ordinal)
                            && !n.StartsWith(TestsPrefix, StringComparison.Ordinal))
                .ToArray();
            Assert.IsNotEmpty(ours, "Не загружено ни одной сборки FruitFactory.*");

            var errors = new List<string>();
            foreach (var assembly in CurrentAssemblies.GetLoadedAssemblies())
            {
                var name = assembly.GetName().Name;
                if (!ours.Contains(name))
                    continue;

                foreach (var reference in assembly.GetReferencedAssemblies())
                {
                    if (reference.Name.StartsWith(OurPrefix, StringComparison.Ordinal))
                        CheckReference(name, reference.Name, errors);
                }
            }

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private static void CheckReference(string from, string to, List<string> errors)
        {
            if (!Allowed.TryGetValue(from, out var allowed))
            {
                errors.Add($"{from} отсутствует в таблице разрешённых ссылок");
                return;
            }

            if (!allowed.Contains(to))
            {
                var list = allowed.Length == 0 ? "(ничего)" : string.Join(", ", allowed);
                errors.Add($"{from} не может ссылаться на {to}. Разрешено: {list}");
            }
        }

        private static string ResolveReferenceName(string reference)
        {
            if (!reference.StartsWith(GuidPrefix, StringComparison.Ordinal))
                return reference;

            var path = AssetDatabase.GUIDToAssetPath(reference.Substring(GuidPrefix.Length));
            return string.IsNullOrEmpty(path) ? reference : ReadAsmdef(path).name;
        }

        private static AsmdefData ReadAsmdef(string assetPath)
        {
            return JsonUtility.FromJson<AsmdefData>(File.ReadAllText(assetPath));
        }
    }
}
