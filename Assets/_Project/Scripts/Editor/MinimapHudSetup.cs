using System;
using System.IO;
using System.Linq;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Squads;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>Authors the UI-14 scene wiring from Synty assets, leaving the licensed pack unchanged.</summary>
    public static class MinimapHudSetup
    {
        const string GameScene = "Assets/_Project/Scenes/Game.unity";
        const string DataPath = "Assets/_Project/Data/UI/MinimapSettings.asset";
        const string Pack = FantasyHudStyle.PackRoot + "/Prefabs/";

        [MenuItem("ProjectNeo/Setup/Minimap HUD (UI-14)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Minimap/HUD_FantasyWarrior_Minimap_Box01.prefab");
            if (source == null) throw new InvalidOperationException("Missing Synty minimap prefab.");
            Sprite[] icons = { Icon("Player"), Icon("Ally"), Icon("Enemy"), Icon("Flag"), Icon("Key") };
            Sprite[] stations = { Icon("Tavern"), Icon("Treasure"), Icon("Target"), Icon("ShopWeapons"), Icon("Home"), Icon("Star") };
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != GameScene)
            {
                if (scene.isDirty) throw new InvalidOperationException("Save the current scene before opening Game.");
                scene = EditorSceneManager.OpenScene(GameScene);
            }
            GamePhaseView view = Find<GamePhaseView>();
            CharacterActor actor = Find<PlayerInputController>()?.GetComponent<CharacterActor>();
            SquadCommandCenter center = Find<SquadCommandCenter>();
            GameBattleController battle = Find<GameBattleController>();
            ConstructionWorld world = Find<ConstructionWorld>();
            if (view == null || actor == null || center == null || battle == null || world == null)
                throw new InvalidOperationException("Game scene wiring is incomplete.");
            Directory.CreateDirectory("Temp/restore/UI-14");
            if (!File.Exists("Temp/restore/UI-14/Game.unity")) File.Copy(GameScene, "Temp/restore/UI-14/Game.unity");
            MinimapSettings settings = AssetDatabase.LoadAssetAtPath<MinimapSettings>(DataPath);
            if (settings == null)
            {
                settings = MinimapSettings.Create();
                AssetDatabase.CreateAsset(settings, DataPath);
            }
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "MinimapHUD");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            RectTransform canvas = HudPlate.OverlayCanvas(null, "MinimapHUD", 5);
            HudStyle style = HudPlate.FindStyle(scene);
            RectTransform panel = HudPlate.Node(canvas, "Visual");
            HudPlate.Place(panel, Vector2.one, new Vector2(-settings.CornerOffset.x, -settings.CornerOffset.y),
                Vector2.one * settings.Diameter, Vector2.one);
            var dial = (GameObject)PrefabUtility.InstantiatePrefab(source, panel);
            PrefabUtility.UnpackPrefabInstance(dial, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var dialRect = (RectTransform)dial.transform;
            HudPlate.Place(dialRect, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 300f, Vector2.one * 0.5f);
            dialRect.localScale = Vector3.one * (settings.Diameter / 300f);
            var steelBacking = HudPlate.Box(dialRect, "SteelBacking", new Color32(0x20, 0x2A, 0x2E, 0xFF));
            HudPlate.Stretch(steelBacking.rectTransform, Vector2.zero, Vector2.zero);
            steelBacking.transform.SetAsFirstSibling();
            foreach (Animator animator in dial.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(animator);
            Transform contents = dial.transform.Find("HUD_Minimap_Contents");
            if (contents == null || contents.GetComponent<UnityEngine.UI.Mask>() == null)
                throw new InvalidOperationException("Synty minimap mask is missing.");
            HudPlate.Stretch((RectTransform)contents, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            for (int i = contents.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(contents.GetChild(i).gameObject);
            Transform demoPlayer = dial.transform.Find("Map_Icon_Player");
            if (demoPlayer != null) UnityEngine.Object.DestroyImmediate(demoPlayer.gameObject);
            Transform tracery = dial.transform.Find("SPR_Tracery");
            if (tracery != null) tracery.gameObject.SetActive(false);
            var frame = dial.transform.Find("SPR_Frame").GetComponent<UnityEngine.UI.Image>();
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FantasyHudStyle.PackRoot + "/Sprites/HUD/SPR_HUD_FantasyWarrior_Frame_Box_Medium01.png");
            frame.color = settings.FrameColor;
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1f;
            HudPlate.Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
            var shadow = dial.transform.Find("SPR_Shadow").GetComponent<UnityEngine.UI.Image>();
            shadow.color = new Color(0f, 0f, 0f, 0.7f);
            var raw = HudPlate.Node(contents, "LiveMap").gameObject.AddComponent<UnityEngine.UI.RawImage>();
            HudPlate.Stretch(raw.rectTransform, Vector2.zero, Vector2.zero);
            raw.raycastTarget = false;
            RectTransform markers = HudPlate.Node(contents, "Markers");
            HudPlate.Stretch(markers, Vector2.zero, Vector2.zero);
            foreach (UnityEngine.UI.Graphic graphic in dial.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphic.raycastTarget = false;
            TMP_Text north = HudPlate.Label(panel, "North", style, 14f, HudPlate.Cream, TextAlignmentOptions.Center);
            north.text = "N";
            HudPlate.Place(north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(30f, 20f), new Vector2(0.5f, 0.5f));
            RectTransform zoomPlate = HudPlate.Node(panel, "ZoomPlate");
            HudPlate.Place(zoomPlate, new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(settings.Diameter - 8f, 18f), new Vector2(0.5f, 0.5f));
            var zoomBacking = HudPlate.Box(zoomPlate, "Background", HudPlate.PlateColor);
            HudPlate.Stretch(zoomBacking.rectTransform, Vector2.zero, Vector2.zero);
            TMP_Text zoom = HudPlate.Label(zoomPlate, "Zoom", style, 12f, HudPlate.Cream, TextAlignmentOptions.Center);
            HudPlate.Stretch(zoom.rectTransform, Vector2.zero, Vector2.zero);
            canvas.gameObject.AddComponent<MinimapHud>().Configure(settings, view, actor, center, battle, world,
                UnityEngine.Object.FindObjectsByType<PreparationStation>(FindObjectsInactive.Include)
                    .Where(s => s.gameObject.scene == scene && (s is FacilityStation || s is ConstructionStation)).ToArray(),
                panel, markers, raw, zoom, style, icons, stations);
            // User revision: intel below the squad panel, resources below the square map.
            EnemyIntelHud intel = Find<EnemyIntelHud>();
            if (intel != null)
            {
                intel.ConfigurePlacement(new Vector2(0f, 1f), new Vector2(9.6f, -462f), new Vector2(0f, 1f), new Vector2(9.6f, -462f));
                RectTransform squadPanel = Find<GameFlowHud>().GetComponentsInChildren<RectTransform>(true)
                    .FirstOrDefault(t => t.name == "Sidebar_Squads");
                intel.ConfigureBelow(squadPanel, settings.PanelGap);
                EditorUtility.SetDirty(intel);
            }
            Transform chip = Find<GameFlowHud>().transform.Find(PrepHudSetup.BarName + "/ResourceChip");
            if (chip is RectTransform chipRect)
            {
                chipRect.pivot = Vector2.one;
                chipRect.anchoredPosition = settings.ResourceOffset;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("UI-14 minimap HUD applied.");
        }

        static T Find<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include)
            .FirstOrDefault(c => c.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        static Sprite Icon(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Map_Compass_Icons/Map_FantasyWarrior_Icon_" + name + "01.prefab");
            if (prefab == null) throw new InvalidOperationException("Missing map icon: " + name);
            var image = prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .LastOrDefault(i => i.sprite != null && !i.name.Contains("Background") && !i.name.Contains("Pulse"));
            if (image == null) throw new InvalidOperationException("Missing map icon sprite: " + name);
            return image.sprite;
        }
    }
}
