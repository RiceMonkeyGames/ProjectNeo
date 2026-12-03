using ProjectNeo.Economy;
using ProjectNeo.Stages;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// 새 보스 3종(CONTENT-02, 2026-12-03 사용자 승인)을 만들고 2·4·6스테이지 마지막 웨이브의 두 번째 보스 후보로 넣는다.
    /// 런 시작 때 두 후보 중 하나를 50:50으로 고른다. 씬 파일은 바꾸지 않는다. 이미 있는 보스 에셋과 이미 두 번째 후보가
    /// 들어간 웨이브는 그대로 두므로 여러 번 실행해도 같다. 수치는 조정용 임시값이다.
    /// </summary>
    public static class AlternateBossSetup
    {
        const string Materials = "Assets/_Project/Data/GameFlow/Rewards/";

        [MenuItem("ProjectNeo/Setup/Create Alternate Stage Bosses (CONTENT-02)")]
        public static void Apply()
        {
            // 첫 후보(SIEGE-09)가 먼저 있어야 한다. 없으면 만든다.
            BossSetup.Apply();
            EnemyDefinition ladder = EnemySetup.Load("enemy_ladder"), archer = EnemySetup.Load("enemy_archer");
            MaterialDefinition bone = Material("mat_bone"), hide = Material("mat_hide");

            BossDefinition troll = Save(BossDefinition.Create("boss_troll_brute", "트롤 돌격대장", BossRole.Charger, ladder, 1.5f,
                    500f, 26f, 5f, rewardGold: 40, rewardMaterials: new[] { Pair(bone, 2) })
                .WithCharge(6f, 12f, 1f, 14f, 12f, 1.5f, 3f, 0.25f, 0.8f, 10f));
            BossDefinition shaman = Save(BossDefinition.Create("boss_goblin_shaman_king", "고블린 주술왕", BossRole.Summoner, ladder, 1.5f,
                    550f, 21f, 5f, rewardGold: 60, rewardMaterials: new[] { Pair(hide, 3) })
                .WithSummon(ladder, 15f, 1.5f, 3, 4f, 6));
            BossDefinition medusa = Save(BossDefinition.Create("boss_medusa", "메두사", BossRole.Controller, archer, 1.4f,
                    550f, 24f, 3f, rewardGold: 80, rewardMaterials: new[] { Pair(bone, 2), Pair(hide, 2) })
                .WithFreeze(25f, 4f, 1.5f, 2.5f, 14f, 0.5f));

            AssignAlternate(2, troll);
            AssignAlternate(4, shaman);
            AssignAlternate(6, medusa);
            AssetDatabase.SaveAssets();
        }

        // 마지막 웨이브의 두 번째 후보가 비어 있을 때만 넣는다. 이미 있으면 사람이 바꾼 것으로 보고 그대로 둔다.
        static void AssignAlternate(int stageNumber, BossDefinition boss)
        {
            string path = StageSetup.Folder + "/Stage" + stageNumber.ToString("00") + ".asset";
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>(path);
            if (stage == null) throw new System.InvalidOperationException("Missing stage (run Create Stage Data first): " + path);
            var data = new SerializedObject(stage);
            SerializedProperty waves = data.FindProperty("waves");
            if (waves.arraySize == 0) throw new System.InvalidOperationException("Stage has no waves: " + path);
            SerializedProperty field = waves.GetArrayElementAtIndex(waves.arraySize - 1).FindPropertyRelative("alternateBoss");
            if (field.objectReferenceValue != null) return;
            field.objectReferenceValue = boss;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stage);
        }

        static BossDefinition Save(BossDefinition boss) => CombatPrototypeSetup.Save(boss, BossSetup.Folder + "/" + boss.Id + ".asset");

        static BossMaterialReward Pair(MaterialDefinition material, int amount) => new BossMaterialReward(material, amount);

        static MaterialDefinition Material(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<MaterialDefinition>(Materials + name + ".asset");
            if (material == null) throw new System.InvalidOperationException("Missing material: " + name);
            return material;
        }
    }
}
