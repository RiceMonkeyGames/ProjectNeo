using System;
using ProjectNeo.Facilities;
using ProjectNeo.Flow;
using ProjectNeo.Run;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FW = ProjectNeo.Editor.FantasyHudStyle;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// SIEGE-28 성벽 등급. 방어 시설을 6레벨 등급 표로 맞추고(레벨 = 등급: 성벽 최대 층, 망루 높이, 보루 해금, 성벽·보루 체력,
    /// 업그레이드 비용, 성가퀴 모양), 망루 한 채 값을 120골드로 맞추고, Game 씬 건설 막대를 다시 짜 등급 버튼 툴팁을 단다.
    /// 여러 번 실행해도 결과가 같다(있는 에셋은 그 자리에서 고쳐 GUID를 지킨다). 값은 임시이고 에셋에서 조정한다.
    /// </summary>
    public static class CastleTierSetup
    {
        const string DefensePath = "Assets/_Project/Data/GameFlow/Facilities/Facility_Defense.asset";
        const string CostsPath = "Assets/_Project/Data/GameFlow/Build/BuildCosts.asset";

        // 사용자 결정 2026-11-30(임시 값, 플레이 시험 뒤 조정): 성벽 최대 층, 망루 층(0 = 못 지음), 보루, 체력 %, 비용, 성가퀴.
        static readonly (int wall, int tower, bool bastion, int health, int gold, BattlementStyle style)[] Tiers =
        {
            (1, 0, false, 100, 0, BattlementStyle.Parapet),
            (1, 2, true, 110, 60, BattlementStyle.Parapet),
            (2, 2, true, 120, 100, BattlementStyle.Crenellated),
            (2, 3, true, 130, 150, BattlementStyle.Crenellated),
            (3, 3, true, 140, 200, BattlementStyle.Crenellated),
            (3, 4, true, 150, 260, BattlementStyle.Crenellated),
        };

        [MenuItem("ProjectNeo/Setup/Castle Wall Tiers (SIEGE-28)")]
        public static void Apply()
        {
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene first.");
            ConfigureDefenseTiers();
            SetTowerCost();
            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            // 건설 막대 전체를 다시 짜지 않고 툴팁만 더한다(공유 씬 변경을 작게 둔다). 막대를 다시 짜도 툴팁은 함께 생긴다.
            ConstructionHud hud = GameFacilitySetup.Find<ConstructionHud>(scene);
            GameBattlements battlements = GameFacilitySetup.Find<GameBattlements>(scene);
            ConstructionBarLayout.AddTierTooltip(hud.transform, battlements, FW.Noto);
            EditorUtility.SetDirty(battlements);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("SIEGE-28 castle wall tiers applied.");
        }

        /// <summary>방어 시설 레벨 목록을 등급 표로 맞춘다. 레벨마다 다른 칸(효과 없는 기본값)은 건드리지 않는다.</summary>
        public static void ConfigureDefenseTiers()
        {
            var defense = AssetDatabase.LoadAssetAtPath<FacilityDefinition>(DefensePath)
                ?? throw new InvalidOperationException("Run Connect Facilities To Game Scene first: " + DefensePath);
            var data = new SerializedObject(defense);
            SerializedProperty levels = data.FindProperty("levels");
            levels.arraySize = Tiers.Length;
            for (int i = 0; i < Tiers.Length; i++)
            {
                var (wall, tower, bastion, health, gold, style) = Tiers[i];
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                SerializedProperty cost = level.FindPropertyRelative("upgradeCost");
                cost.FindPropertyRelative("gold").intValue = gold;
                cost.FindPropertyRelative("materials").arraySize = 0;
                level.FindPropertyRelative("battlementStyle").enumValueIndex = (int)style;
                SerializedProperty tier = level.FindPropertyRelative("castleTier");
                tier.FindPropertyRelative("wallStoreyCap").intValue = wall;
                tier.FindPropertyRelative("towerStoreys").intValue = tower;
                tier.FindPropertyRelative("bastionsUnlocked").boolValue = bastion;
                tier.FindPropertyRelative("wallHealthPercent").intValue = health;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(defense);
        }

        static void SetTowerCost()
        {
            var tower = AssetDatabase.LoadAssetAtPath<BuildPieceDefinition>(GameTowerSetup.TowerPath);
            var costs = AssetDatabase.LoadAssetAtPath<BuildCostTable>(CostsPath);
            if (tower == null || costs == null) { Debug.LogWarning("Tower piece or build cost table is missing."); return; }
            var data = new SerializedObject(costs);
            SerializedProperty pieces = data.FindProperty("pieces");
            for (int i = 0; i < pieces.arraySize; i++)
            {
                SerializedProperty entry = pieces.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("piece").objectReferenceValue != tower) continue;
                entry.FindPropertyRelative("gold").intValue = GameTowerSetup.Gold;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(costs);
        }
    }
}
