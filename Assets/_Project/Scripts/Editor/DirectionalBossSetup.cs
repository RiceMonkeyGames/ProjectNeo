using ProjectNeo.Stages;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// 근접 보스 4종(결투형 Duelist, 전쟁 대장, 군주, 트롤 돌격대장)에 방향 전투(COMBAT-24, 2026-12-04 사용자 결정)를 켠다.
    /// 준비 0.8초, 읽기 0.4초, 막을 확률 50%, 막은 피해 -80%(모두 임시값). 다른 보스는 건드리지 않는다. 여러 번 실행해도 같다.
    /// </summary>
    public static class DirectionalBossSetup
    {
        const string Folder = "Assets/_Project/Data/GameFlow/Stages/Bosses/";
        public static readonly string[] BossIds = { "boss_duelist", "boss_war_captain", "boss_warlord", "boss_troll_brute" };

        [MenuItem("ProjectNeo/Setup/Enable Boss Directional Combat (COMBAT-24)")]
        public static void Apply()
        {
            foreach (string id in BossIds)
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(Folder + id + ".asset");
                if (boss == null) { Debug.LogWarning($"COMBAT-24: boss asset not found: {id}"); continue; }
                boss.WithDirectionalCombat(true, 0.8f, 0.4f, 0.5f, 0.8f);
                EditorUtility.SetDirty(boss);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
