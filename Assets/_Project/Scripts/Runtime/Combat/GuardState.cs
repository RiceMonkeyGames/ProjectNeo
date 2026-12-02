namespace ProjectNeo.Combat
{
    /// <summary>
    /// 방패를 들고 있는 상태(COMBAT-21). 부대를 고르지 않은 채 새로 눌러야 들기 시작하고, 누르는 동안 유지한다.
    /// 든 뒤 지난 시간으로 패리 시간을 잰다(COMBAT-22).
    /// </summary>
    public sealed class GuardState
    {
        bool held;

        public bool IsGuarding { get; private set; }
        public float BreakRemaining { get; private set; }
        public bool IsBroken => BreakRemaining > 0f;
        /// <summary>방패를 든 뒤 지난 시간(초). 들지 않았으면 0이다. 방패를 든 프레임은 0이다.</summary>
        public float RaisedSeconds { get; private set; }

        /// <param name="canGuard">방패·손에 든 무기·상태가 방어를 허용하는지.</param>
        /// <param name="selected">부대를 하나라도 골랐는지. 골랐으면 우클릭은 전열 끌기다.</param>
        public void Tick(float deltaTime, bool pressed, bool isHeld, bool selected, bool canGuard)
        {
            if (BreakRemaining > 0f) BreakRemaining -= deltaTime;
            if (BreakRemaining < 0f) BreakRemaining = 0f;
            if (pressed && !selected) held = true;
            if (!isHeld || selected) held = false;
            bool wasGuarding = IsGuarding;
            IsGuarding = held && canGuard && !IsBroken;
            RaisedSeconds = !IsGuarding ? 0f : wasGuarding ? RaisedSeconds + deltaTime : 0f;
        }

        /// <summary>방패를 든 지 <paramref name="windowSeconds"/>초 안인지(COMBAT-22 패리).</summary>
        public bool InParryWindow(float windowSeconds) => IsGuarding && RaisedSeconds <= windowSeconds;

        public void Break(float seconds)
        {
            IsGuarding = false;
            RaisedSeconds = 0f;
            BreakRemaining = seconds;
        }

        /// <summary>방패를 내린다. 다시 들려면 새로 눌러야 한다.</summary>
        public void Lower()
        {
            held = false;
            IsGuarding = false;
            RaisedSeconds = 0f;
        }

        public void Reset()
        {
            Lower();
            BreakRemaining = 0f;
        }
    }
}
