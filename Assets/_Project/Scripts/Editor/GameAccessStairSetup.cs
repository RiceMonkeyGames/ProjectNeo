using System;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// SIEGE-44: Game 북쪽 성벽 뒤(성 안쪽) 고정 계단 설정 에셋을 만들고 Game 성의 킷 꾸밈에 연결한다. 여러 번 실행해도 결과가 같다.
    /// 자리는 성벽 줄의 칸 번호로 약 40m 간격이고, 성문 칸은 비켜 그 바로 동쪽 칸에 둔다(성벽 뒤 땅을 재어 고름, 2026-11-30).
    /// FLOW-05: 7.5m 칸(28칸)에서는 5m 칸 시절 자리(5, 13, 21, 30, 38칸 가운데)와 같은 미터가 드는 칸으로 옮겼다(약 5~6칸 간격, 성문 19칸 동쪽 20칸).
    /// BUG-merge-regressions: SIEGE-41의 원본 비율 U자 계단으로는 14칸·23칸 입구가 앞 마을 땅보다 3~6m 높아 길이 끊겨
    /// 15칸·25칸으로 옮겼다(후보 12·13·15·16, 22·24·25·26칸을 길찾기 시험으로 잼).
    /// </summary>
    public static class GameAccessStairSetup
    {
        public const string SettingsPath = "Assets/_Project/Data/GameFlow/Build/WallAccessStairs.asset";
        public static readonly int[] Columns = { 3, 9, 15, 20, 25 };

        [MenuItem("ProjectNeo/Setup/Apply Wall Access Stairs To Game Scene (SIEGE-44)")]
        public static string ApplyToGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            string result = Apply(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>열린 Game 씬에 고정 계단을 연결한다. 저장은 부르는 쪽이 한다.</summary>
        internal static string Apply(Scene game)
        {
            WallAccessStairSettings stairs = EnsureSettings();
            CastleKitDresser dresser = null;
            foreach (GameObject root in game.GetRootGameObjects())
            {
                var world = root.GetComponentInChildren<ConstructionWorld>(true);
                if (world != null && world.GetComponent<CastleKitDresser>() != null) { dresser = world.GetComponent<CastleKitDresser>(); break; }
            }
            if (dresser == null) throw new InvalidOperationException("Game scene has no CastleKitDresser.");
            var data = new SerializedObject(dresser);
            data.FindProperty("accessStairs").objectReferenceValue = stairs;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dresser);
            return "Wall access stairs at columns " + string.Join(", ", Columns);
        }

        static WallAccessStairSettings EnsureSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WallAccessStairSettings>(SettingsPath);
            var fresh = WallAccessStairSettings.Create(Columns, GameBasinSetup.WallRow, 2);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, SettingsPath);
                return fresh;
            }
            EditorUtility.CopySerialized(fresh, existing);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
