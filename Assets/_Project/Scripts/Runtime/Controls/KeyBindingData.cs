using System;
using System.Collections.Generic;

namespace ProjectNeo.Controls
{
    /// <summary>바꾼 키의 저장 모양(UI-11). 기본값 그대로인 동작은 적지 않는다.</summary>
    [Serializable]
    public sealed class KeyBindingData
    {
        public int version = 1;
        public List<KeyBindingEntry> entries = new List<KeyBindingEntry>();
    }
}
