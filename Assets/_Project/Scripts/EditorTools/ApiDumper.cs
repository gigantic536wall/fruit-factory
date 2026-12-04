using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assemblies;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Dump API: публичные сигнатуры runtime-сборок FruitFactory.* в Docs/API.md.
    /// Этот файл вставляется в задачи для Implementer вместо пересказа кода.
    /// </summary>
    internal static class ApiDumper
    {
        private const BindingFlags Declared =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly string[] RuntimeAssemblies =
        {
            "FruitFactory.Core", "FruitFactory.Gameplay", "FruitFactory.UI", "FruitFactory.Platform", "FruitFactory.App",
        };

        [MenuItem("Tools/Dump API")]
        public static void Dump()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "API.md"));
            File.WriteAllText(path, Build(), new UTF8Encoding(false));
            Debug.Log($"[ApiDumper] Публичное API записано в {path}");
        }

        internal static string Build()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Публичное API");
            sb.AppendLine();
            sb.AppendLine("> Генерируется командой Tools → Dump API. Не редактировать вручную.");

            var assemblies = CurrentAssemblies.GetLoadedAssemblies()
                .Where(a => RuntimeAssemblies.Contains(a.GetName().Name))
                .OrderBy(a => Array.IndexOf(RuntimeAssemblies, a.GetName().Name));

            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes()
                    .Where(t => t.IsPublic || t.IsNestedPublic)
                    .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false))
                    .OrderBy(t => t.FullName)
                    .ToList();
                if (types.Count == 0)
                    continue;

                sb.AppendLine();
                sb.AppendLine($"## {assembly.GetName().Name}");
                foreach (var type in types)
                    AppendType(sb, type);
            }

            return sb.ToString();
        }

        private static void AppendType(StringBuilder sb, Type type)
        {
            sb.AppendLine();
            sb.AppendLine($"### {type.FullName?.Replace('+', '.')}");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            sb.AppendLine(TypeHeader(type));

            if (type.IsEnum)
            {
                foreach (var name in Enum.GetNames(type))
                    sb.AppendLine($"    {name} = {Convert.ToInt64(Enum.Parse(type, name))},");
                sb.AppendLine("}");
                sb.AppendLine("```");
                return;
            }

            foreach (var line in Members(type))
                sb.AppendLine("    " + line);
            sb.AppendLine("}");
            sb.AppendLine("```");
        }

        private static IEnumerable<string> Members(Type type)
        {
            foreach (var c in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
                yield return $"public {Short(type)}({Params(c.GetParameters())});";

            foreach (var e in type.GetEvents(Declared))
                yield return $"public event {Name(e.EventHandlerType)} {e.Name};";

            foreach (var f in type.GetFields(Declared).Where(f => !f.IsSpecialName))
                yield return $"public {(f.IsLiteral ? "const " : f.IsStatic ? "static " : "")}{(f.IsInitOnly ? "readonly " : "")}{Name(f.FieldType)} {f.Name};";

            foreach (var p in type.GetProperties(Declared))
            {
                var getter = p.GetMethod != null && p.GetMethod.IsPublic ? " get;" : "";
                var setter = p.SetMethod != null && p.SetMethod.IsPublic ? " set;" : "";
                var isStatic = (p.GetMethod ?? p.SetMethod).IsStatic ? "static " : "";
                yield return $"public {isStatic}{Name(p.PropertyType)} {p.Name} {{{getter}{setter} }}";
            }

            foreach (var m in type.GetMethods(Declared).Where(m => !m.IsSpecialName).OrderBy(m => m.Name))
            {
                var isStatic = m.IsStatic ? "static " : "";
                var generic = m.IsGenericMethodDefinition
                    ? "<" + string.Join(", ", m.GetGenericArguments().Select(a => a.Name)) + ">"
                    : "";
                yield return $"public {isStatic}{Name(m.ReturnType)} {m.Name}{generic}({Params(m.GetParameters())});";
            }
        }

        private static string TypeHeader(Type type)
        {
            string kind;
            if (type.IsEnum)
                kind = "enum";
            else if (type.IsInterface)
                kind = "interface";
            else if (type.IsValueType)
                kind = "struct";
            else if (type.IsAbstract && type.IsSealed)
                kind = "static class";
            else
                kind = (type.IsSealed ? "sealed " : type.IsAbstract ? "abstract " : "") + "class";

            var bases = new List<string>();
            if (type.BaseType != null && type.BaseType != typeof(object) && !type.IsValueType && !type.IsEnum)
                bases.Add(Name(type.BaseType));
            if (!type.IsEnum)
                bases.AddRange(type.GetInterfaces().Where(i => i.IsPublic).Select(Name));
            var inheritance = bases.Count > 0 ? " : " + string.Join(", ", bases) : "";
            return $"public {kind} {Short(type)}{inheritance}\n{{";
        }

        private static string Params(ParameterInfo[] parameters) =>
            string.Join(", ", parameters.Select(p =>
            {
                var prefix = p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : "";
                var type = p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType;
                var def = p.HasDefaultValue ? " = " + (p.DefaultValue == null ? "null" : FormatDefault(p.DefaultValue)) : "";
                return $"{prefix}{Name(type)} {p.Name}{def}";
            }));

        private static string FormatDefault(object value) => value switch
        {
            bool b => b ? "true" : "false",
            string s => "\"" + s + "\"",
            float f => f.ToString(System.Globalization.CultureInfo.InvariantCulture) + "f",
            Enum e => e.GetType().Name + "." + e,
            _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
        };

        private static string Short(Type type) =>
            type.IsGenericType ? type.Name.Substring(0, type.Name.IndexOf('`')) + "<" +
                                 string.Join(", ", type.GetGenericArguments().Select(a => a.Name)) + ">"
                : type.Name;

        private static string Name(Type type)
        {
            if (type == typeof(void)) return "void";
            if (type == typeof(int)) return "int";
            if (type == typeof(uint)) return "uint";
            if (type == typeof(long)) return "long";
            if (type == typeof(ulong)) return "ulong";
            if (type == typeof(float)) return "float";
            if (type == typeof(double)) return "double";
            if (type == typeof(bool)) return "bool";
            if (type == typeof(string)) return "string";
            if (type == typeof(object)) return "object";
            if (type.IsArray) return Name(type.GetElementType()) + "[]";
            if (type.IsGenericParameter) return type.Name;
            if (!type.IsGenericType) return type.Name;

            var name = type.Name.Substring(0, type.Name.IndexOf('`'));
            return name + "<" + string.Join(", ", type.GetGenericArguments().Select(Name)) + ">";
        }
    }
}
