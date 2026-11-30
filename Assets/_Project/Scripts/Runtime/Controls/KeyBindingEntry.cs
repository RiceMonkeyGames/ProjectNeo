using System;

namespace ProjectNeo.Controls
{
    /// <summary>저장 파일의 바꾼 키 하나(UI-11).</summary>
    [Serializable]
    public sealed class KeyBindingEntry
    {
        public int action;
        public string path;
    }
}
