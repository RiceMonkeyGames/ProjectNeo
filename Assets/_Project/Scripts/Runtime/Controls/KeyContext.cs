using System;

namespace ProjectNeo.Controls
{
    /// <summary>키가 살아 있는 상황(UI-11). 두 동작의 상황이 겹칠 때만 같은 키를 겹침으로 본다.</summary>
    [Flags]
    public enum KeyContext
    {
        None = 0,
        Exploration = 1,
        Construction = 2,
        Placement = 4,
        Battle = 8,
        Cannon = 16,
        Reward = 32,
    }
}
