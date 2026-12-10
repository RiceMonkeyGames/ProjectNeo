using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Core;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// TOOL-runtime-layering(Q-79): Runtime 모듈(네임스페이스 <c>ProjectNeo.&lt;모듈&gt;</c>)은 같은 계층이나 아래 계층만 참조한다.
    /// 계층(아래→위): 1 Core·Stats·Controls·Audio·Vfx, 2 Meta·Morale, 3 Economy·Characters·Combat·Squads·Skills(전투 핵심),
    /// 4 Walls·Stages·Facilities, 5 Siege, 6 Run, 7 Flow·UI·Town(앱 최상위). 같은 계층 안에서는 서로 참조해도 된다.
    /// 위 계층이 필요하면 공용 타입을 아래로 내리거나 아래 계층에 인터페이스·훅을 둔다(예: Combat의 IUnitTraversal).
    /// </summary>
    public class RuntimeLayeringTests
    {
        static readonly Dictionary<string, int> Layers = new Dictionary<string, int>
        {
            ["Core"] = 1, ["Stats"] = 1, ["Controls"] = 1, ["Audio"] = 1, ["Vfx"] = 1,
            ["Meta"] = 2, ["Morale"] = 2,
            ["Economy"] = 3, ["Characters"] = 3, ["Combat"] = 3, ["Squads"] = 3, ["Skills"] = 3,
            ["Walls"] = 4, ["Stages"] = 4, ["Facilities"] = 4,
            ["Siege"] = 5,
            ["Run"] = 6,
            ["Flow"] = 7, ["UI"] = 7, ["Town"] = 7,
        };

        static IEnumerable<Type> RuntimeTypes() =>
            typeof(IRandomSource).Assembly.GetTypes().Where(t => t.Namespace != null && t.Namespace.StartsWith("ProjectNeo."));

        static string ModuleOf(Type type) => type.Namespace.Split('.')[1];

        [Test]
        public void EveryRuntimeModule_HasALayer()
        {
            string[] unmapped = RuntimeTypes().Select(ModuleOf).Distinct().Where(m => !Layers.ContainsKey(m)).OrderBy(m => m).ToArray();
            Assert.IsEmpty(unmapped, "Add new Runtime modules to the layer map: " + string.Join(", ", unmapped));
        }

        [Test]
        public void RuntimeModules_ReferenceOnlySameOrLowerLayers()
        {
            var violations = new SortedSet<string>();
            var used = new HashSet<Type>();
            foreach (Type type in RuntimeTypes())
            {
                if (!Layers.TryGetValue(ModuleOf(type), out int layer)) continue;
                used.Clear();
                IlTypeReferences.Collect(type, used);
                foreach (Type target in used)
                {
                    if (target.Assembly != type.Assembly || target.Namespace == null || !target.Namespace.StartsWith("ProjectNeo.")) continue;
                    if (Layers.TryGetValue(ModuleOf(target), out int targetLayer) && targetLayer > layer)
                        violations.Add(Describe(type) + " -> " + Describe(target));
                }
            }
            Assert.IsEmpty(violations, "Upward references (see TOOL-runtime-layering):\n" + string.Join("\n", violations));
        }

        static string Describe(Type type)
        {
            while (type.DeclaringType != null) type = type.DeclaringType;
            return ModuleOf(type) + "." + type.Name;
        }
    }
}
