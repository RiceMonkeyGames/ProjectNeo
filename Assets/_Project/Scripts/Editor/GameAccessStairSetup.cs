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
    /// 자리는 성벽 줄의 칸 번호로 약 8칸(40m) 간격이고, 성문(29칸)은 비켜 그 동쪽 30칸에 둔다(성벽 뒤 땅을 재어 고름, 2026-11-30).
    /// </summary>
    public static class GameAccessStairSetup
    {
        public const string SettingsPath = "Assets/_Project/Data/GameFlow/Build/WallAccessStairs.asset";
        public static readonly int[] Columns = { 5, 13, 21, 30, 38 };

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
