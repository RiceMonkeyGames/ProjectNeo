using System;
using ProjectNeo.Run;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// SIEGE-25: 북쪽 성벽 격자의 조각 밸런스(사용자 결정 2026-11-30)를 공용 조각 정의와 Game 건설 비용 표에 쓴다.
    /// 성벽은 더 튼튼하게, 계단은 무너진 곳을 막아도 쉽게 뚫리도록 약하고 싸게, 수리는 새로 짓기보다 싸게 둔다.
    /// FLOW-05(사용자 결정 2026-12-01): 7.5m 칸으로 돌아가며 성벽·계단·보루의 한 칸 체력·비용을 5m 칸 값의 1.5배로 올려
    /// 미터당 튼튼함과 값을 그대로 둔다. 성문·탑·대포 값과 체력당 수리비는 바꾸지 않는다. 여러 번 실행해도 결과가 같다. 값은 플레이 시험 뒤 다시 조정한다.
    /// </summary>
    public static class PieceBalanceSetup
    {
        public const float WallHealth = 225f;
        public const int WallGold = 23;
        public const float StairsHealth = 75f;
        public const int StairsGold = 15;
        public const float BastionHealth = 338f;
        public const int BastionGold = 60;
        public const float RepairGoldPerHealth = 0.05f;

        const string Construction = "Assets/_Project/Data/ConstructionPrototype/";
        const string CostsPath = "Assets/_Project/Data/GameFlow/Build/BuildCosts.asset";

        [MenuItem("ProjectNeo/Setup/Apply Piece Balance (SIEGE-25)")]
        public static void Apply()
        {
            BuildPieceDefinition wall = Required<BuildPieceDefinition>(Construction + "Wall.asset");
            BuildPieceDefinition stairs = Required<BuildPieceDefinition>(Construction + "Stairs.asset");
            BuildPieceDefinition bastion = Required<BuildPieceDefinition>(Construction + "Bastion.asset");
            SetHealth(wall, WallHealth);
            SetHealth(stairs, StairsHealth);
            SetHealth(bastion, BastionHealth);

            var costs = Required<BuildCostTable>(CostsPath);
            var data = new SerializedObject(costs);
            SerializedProperty pieces = data.FindProperty("pieces");
            for (int i = 0; i < pieces.arraySize; i++)
            {
                SerializedProperty entry = pieces.GetArrayElementAtIndex(i);
                Object piece = entry.FindPropertyRelative("piece").objectReferenceValue;
                SerializedProperty gold = entry.FindPropertyRelative("gold");
                if (piece == wall) gold.intValue = WallGold;
                else if (piece == stairs) gold.intValue = StairsGold;
                else if (piece == bastion) gold.intValue = BastionGold;
            }
            data.FindProperty("repairGoldPerHealth").floatValue = RepairGoldPerHealth;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(costs);
            AssetDatabase.SaveAssets();
            Debug.Log("SIEGE-25 piece balance applied.");
        }

        static void SetHealth(BuildPieceDefinition piece, float health)
        {
            var data = new SerializedObject(piece);
            data.FindProperty("maxHealth").floatValue = health;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(piece);
        }

        static T Required<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing asset: " + path);
    }
}
