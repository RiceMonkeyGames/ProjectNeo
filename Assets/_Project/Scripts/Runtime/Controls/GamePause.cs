using UnityEngine;

namespace ProjectNeo.Controls
{
    /// <summary>전투 중 메뉴가 열린 동안의 시간 정지(UI-11). 입력 부품은 멈춘 동안 키를 받지 않는다.</summary>
    public static class GamePause
    {
        static float previousScale = 1f;

        public static bool IsPaused { get; private set; }
        /// <summary>옵션 창이 열려 있다. 이때는 다른 창이 Esc와 키를 받지 않는다.</summary>
        public static bool OptionsOpen { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPaused = false;
            OptionsOpen = false;
            previousScale = 1f;
        }

        public static void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        public static void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = previousScale;
        }
    }
}
