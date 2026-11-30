using System;
using System.Collections.Generic;

namespace ProjectNeo.Controls
{
    /// <summary>바꿀 수 있는 키 동작 하나: 이름, 탭, 살아 있는 상황, 기본 키(첫 번째가 대표 키).</summary>
    public sealed class KeyActionDefinition
    {
        readonly string[] defaults;

        public KeyActionId Id { get; }
        public string Name { get; }
        public KeyTab Tab { get; }
        public KeyContext Context { get; }
        public IReadOnlyList<string> Defaults => defaults;
        public string DefaultPath => defaults[0];

        /// <summary>마우스 버튼은 전투 동작에만 쓴다. 클릭을 화면 조작에 쓰는 건설·배치 화면의 동작은 안 된다.</summary>
        public bool AllowsMouse => (Context & (KeyContext.Battle | KeyContext.Cannon)) != 0
            && (Context & (KeyContext.Construction | KeyContext.Placement)) == 0;

        public KeyActionDefinition(KeyActionId id, string name, KeyTab tab, KeyContext context, params string[] defaultPaths)
        {
            if (defaultPaths == null || defaultPaths.Length == 0) throw new ArgumentException("A default key is required.", nameof(defaultPaths));
            Id = id; Name = name; Tab = tab; Context = context; defaults = defaultPaths;
        }
    }
}
