using System.IO;
using UnityEngine;

namespace ProjectNeo.Characters
{
    /// <summary>플레이어가 고른 시점(COMBAT-26). 처음에는 3인칭이고 바꾸면 저장한다.</summary>
    public static class PlayerViewPreference
    {
        static PlayerViewStore store;
        static PlayerViewMode? mode;

        static PlayerViewStore Store =>
            store ??= new PlayerViewStore(Path.Combine(Application.persistentDataPath, "Settings"));

        public static PlayerViewMode Mode
        {
            get
            {
                if (mode.HasValue) return mode.Value;
                mode = Store.Load();
                if (Store.LastError.Length > 0) Debug.LogWarning("View settings could not be read, using third person: " + Store.LastError);
                return mode.Value;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => UseStore(null);

        /// <summary>저장 위치를 바꾸고 다시 읽는다(테스트용). null이면 기본 위치.</summary>
        public static void UseStore(PlayerViewStore value)
        {
            store = value;
            mode = null;
        }

        public static void Set(PlayerViewMode value)
        {
            if (Mode == value) return;
            mode = value;
            if (!Store.Save(value)) Debug.LogWarning("View settings could not be saved: " + Store.LastError);
        }
    }
}
