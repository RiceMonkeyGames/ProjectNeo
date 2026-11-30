namespace ProjectNeo.Controls
{
    /// <summary>키를 바꿀 수 있는지 살핀 결과(UI-11).</summary>
    public enum KeyBindCheck
    {
        Ok = 0,
        /// <summary>같은 상황의 다른 동작이 쓰고 있어, 확인을 받고 서로 바꾼다.</summary>
        NeedsSwap = 1,
        /// <summary>Esc처럼 바꿀 수 없는 키다.</summary>
        Reserved = 2,
        /// <summary>이 동작에는 마우스 버튼을 쓸 수 없다.</summary>
        MouseNotAllowed = 3,
        /// <summary>서로 바꾸면 또 다른 동작과 겹치거나, 마우스를 쓸 수 없는 동작이 마우스를 받는다.</summary>
        SwapBlocked = 4,
    }
}
