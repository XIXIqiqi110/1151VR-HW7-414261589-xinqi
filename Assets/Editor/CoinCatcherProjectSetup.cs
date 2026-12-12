#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using CoinCatcher3D;

namespace CoinCatcher3D.EditorTools
{
    /// <summary>
    /// 自動建置工具 v2：在 Unity 開啟專案或匯入 .unitypackage 後，
    /// 自動生成精緻 3D 貼圖材質、金/銀/銅幣 Prefab、18 部件可動 3D 主角、
    /// 山丘小鎮與雲朵背景場景、CoinFactory、GameDirector 與完整 UI，並儲存 MainGame.unity。
    /// 也可隨時從上方選單 Tools -> Coin Catcher -> 建立完整場景與 Prefab 重新產生。
    /// </summary>
    [InitializeOnLoad]
    public static class CoinCatcherProjectSetup
    {
        private const string SetupSessionKey = "CoinCatcher3D_AutoSetupDone_v2";
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string GoldPrefabPath = "Assets/Prefabs/GoldCoin.prefab";
        private const string SilverPrefabPath = "Assets/Prefabs/SilverCoin.prefab";
        private const string CopperPrefabPath = "Assets/Prefabs/CopperCoin.prefab";
        private const string MarkerTexturePath = "Assets/Textures/GoldCoinFace.png";

        static CoinCatcherProjectSetup()
        {
            EditorApplication.delayCall += RunAutoSetupIfNeeded;
        }

        private static void RunAutoSetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SetupSessionKey, false)) return;

            bool needsBuild = !File.Exists(GoldPrefabPath)
                || !File.Exists(SilverPrefabPath)
                || !File.Exists(CopperPrefabPath)
                || !File.Exists(MarkerTexturePath);

            SessionState.SetBool(SetupSessionKey, true);

            if (needsBuild)
            {
                BuildCompleteProject();
            }
        }

        [MenuItem("Tools/Coin Catcher/建立完整場景與 Prefab (Build Complete Scene)")]
        public static void BuildCompleteProject()
        {
            EnsureFolder("Assets", "Textures");
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Scenes");

            // 1. 程序化產生高質感 PNG 貼圖（金/銀/銅幣浮雕紋理、廣場石磚、編織提籃）
            Texture2D goldFaceTex = SaveProceduralTexture("Assets/Textures/GoldCoinFace.png", BuildCoinTexture(
                new Color(1.00f, 0.90f, 0.45f), new Color(0.95f, 0.72f, 0.15f), new Color(0.62f, 0.40f, 0.05f), 3));
            Texture2D silverFaceTex = SaveProceduralTexture("Assets/Textures/SilverCoinFace.png", BuildCoinTexture(
                new Color(0.98f, 0.99f, 1.00f), new Color(0.82f, 0.86f, 0.92f), new Color(0.45f, 0.51f, 0.60f), 2));
            Texture2D copperFaceTex = SaveProceduralTexture("Assets/Textures/CopperCoinFace.png", BuildCoinTexture(
                new Color(0.98f, 0.76f, 0.56f), new Color(0.84f, 0.47f, 0.24f), new Color(0.48f, 0.22f, 0.08f), 1));
            Texture2D plazaTex = SaveProceduralTexture("Assets/Textures/PlazaStone.png", BuildPlazaTexture());
            Texture2D basketTex = SaveProceduralTexture("Assets/Textures/BasketWeave.png", BuildBasketTexture());
            AssetDatabase.Refresh();

            // 2. 建立 3D PBR 材質 (自動相容 Unity 6 URP 與 Built-in RP，絕不破圖變粉紅)
            Material goldMat = CreateOrUpdateMaterial("Assets/Materials/GoldCoinMat.mat", new Color(0.98f, 0.78f, 0.20f), 0.92f, 0.86f, null, new Color(0.28f, 0.18f, 0.02f));
            Material goldFaceMat = CreateOrUpdateMaterial("Assets/Materials/GoldCoinFaceMat.mat", Color.white, 0.85f, 0.82f, goldFaceTex, new Color(0.24f, 0.15f, 0.02f));
            Material silverMat = CreateOrUpdateMaterial("Assets/Materials/SilverCoinMat.mat", new Color(0.86f, 0.90f, 0.95f), 0.94f, 0.88f, null, new Color(0.10f, 0.12f, 0.16f));
            Material silverFaceMat = CreateOrUpdateMaterial("Assets/Materials/SilverCoinFaceMat.mat", Color.white, 0.86f, 0.84f, silverFaceTex, new Color(0.08f, 0.10f, 0.14f));
            Material copperMat = CreateOrUpdateMaterial("Assets/Materials/CopperCoinMat.mat", new Color(0.86f, 0.50f, 0.26f), 0.85f, 0.76f, null, new Color(0.18f, 0.08f, 0.02f));
            Material copperFaceMat = CreateOrUpdateMaterial("Assets/Materials/CopperCoinFaceMat.mat", Color.white, 0.78f, 0.74f, copperFaceTex, new Color(0.14f, 0.06f, 0.02f));

            Material coatMat = CreateOrUpdateMaterial("Assets/Materials/PlayerCoatMat.mat", new Color(0.15f, 0.31f, 0.54f), 0.06f, 0.35f);
            Material scarfMat = CreateOrUpdateMaterial("Assets/Materials/PlayerScarfMat.mat", new Color(0.82f, 0.24f, 0.22f), 0.04f, 0.30f);
            Material leatherMat = CreateOrUpdateMaterial("Assets/Materials/PlayerLeatherMat.mat", new Color(0.32f, 0.20f, 0.12f), 0.08f, 0.42f);
            Material skinMat = CreateOrUpdateMaterial("Assets/Materials/PlayerSkinMat.mat", new Color(0.96f, 0.79f, 0.66f), 0.0f, 0.25f);
            Material cheekMat = CreateOrUpdateMaterial("Assets/Materials/PlayerCheekMat.mat", new Color(0.95f, 0.60f, 0.58f), 0.0f, 0.20f);
            Material eyeMat = CreateOrUpdateMaterial("Assets/Materials/PlayerEyeMat.mat", new Color(0.09f, 0.11f, 0.16f), 0.10f, 0.90f);
            Material whiteMat = CreateOrUpdateMaterial("Assets/Materials/PureWhiteMat.mat", new Color(0.98f, 0.98f, 0.99f), 0.0f, 0.35f);
            Material hairMat = CreateOrUpdateMaterial("Assets/Materials/PlayerHairMat.mat", new Color(0.24f, 0.15f, 0.09f), 0.04f, 0.28f);
            Material basketMat = CreateOrUpdateMaterial("Assets/Materials/BasketMat.mat", Color.white, 0.05f, 0.28f, basketTex);
            Material basketInnerMat = CreateOrUpdateMaterial("Assets/Materials/BasketInnerMat.mat", new Color(0.36f, 0.22f, 0.10f), 0.04f, 0.15f);

            Material plazaMat = CreateOrUpdateMaterial("Assets/Materials/PlazaFloorMat.mat", Color.white, 0.04f, 0.24f, plazaTex);
            plazaMat.mainTextureScale = new Vector2(8f, 3f);
            if (plazaMat.HasProperty("_BaseMap")) plazaMat.SetTextureScale("_BaseMap", new Vector2(8f, 3f));

            Material stoneMat = CreateOrUpdateMaterial("Assets/Materials/StoneBalustradeMat.mat", new Color(0.88f, 0.85f, 0.79f), 0.03f, 0.25f);
            Material stoneTrimMat = CreateOrUpdateMaterial("Assets/Materials/StoneTrimMat.mat", new Color(0.76f, 0.72f, 0.65f), 0.05f, 0.30f);
            Material lanternMat = CreateOrUpdateMaterial("Assets/Materials/LanternGlowMat.mat", new Color(1.0f, 0.92f, 0.62f), 0.10f, 0.85f, null, new Color(0.95f, 0.65f, 0.15f));
            Material meadowMat = CreateOrUpdateMaterial("Assets/Materials/MeadowGroundMat.mat", new Color(0.42f, 0.60f, 0.37f), 0.0f, 0.14f);
            Material hillMidMat = CreateOrUpdateMaterial("Assets/Materials/HillMidMat.mat", new Color(0.36f, 0.56f, 0.36f), 0.0f, 0.12f);
            Material hillFarMat = CreateOrUpdateMaterial("Assets/Materials/HillFarMat.mat", new Color(0.48f, 0.64f, 0.54f), 0.0f, 0.10f);
            Material trunkMat = CreateOrUpdateMaterial("Assets/Materials/TreeTrunkMat.mat", new Color(0.42f, 0.29f, 0.19f), 0.0f, 0.15f);
            Material foliageDarkMat = CreateOrUpdateMaterial("Assets/Materials/FoliageDarkMat.mat", new Color(0.20f, 0.45f, 0.27f), 0.0f, 0.18f);
            Material foliageLightMat = CreateOrUpdateMaterial("Assets/Materials/FoliageLightMat.mat", new Color(0.29f, 0.56f, 0.33f), 0.0f, 0.20f);
            Material houseWallMat = CreateOrUpdateMaterial("Assets/Materials/HouseWallMat.mat", new Color(0.94f, 0.90f, 0.82f), 0.0f, 0.18f);
            Material roofMat = CreateOrUpdateMaterial("Assets/Materials/TerracottaRoofMat.mat", new Color(0.76f, 0.35f, 0.24f), 0.04f, 0.25f);
            Material cloudMat = CreateOrUpdateMaterial("Assets/Materials/CloudMat.mat", new Color(0.98f, 0.99f, 1.0f), 0.0f, 0.15f, null, new Color(0.22f, 0.25f, 0.30f));
            Material skyBackdropMat = CreateOrUpdateMaterial("Assets/Materials/SkyBackdropMat.mat", new Color(0.68f, 0.85f, 0.98f), 0.0f, 0.0f, null, new Color(0.38f, 0.54f, 0.72f));

            AssetDatabase.SaveAssets();

            // 3. 建立三種高質感立體硬幣 Prefab (金幣1000元、銀幣100元、銅幣10元)
            CreateCoinPrefab(GoldPrefabPath, "GoldCoin", "金幣", 1000, 1.18f, goldMat, goldFaceMat, new Color(1.0f, 0.82f, 0.22f));
            CreateCoinPrefab(SilverPrefabPath, "SilverCoin", "銀幣", 100, 1.02f, silverMat, silverFaceMat, new Color(0.88f, 0.93f, 0.99f));
            CreateCoinPrefab(CopperPrefabPath, "CopperCoin", "銅幣", 10, 0.88f, copperMat, copperFaceMat, new Color(0.95f, 0.56f, 0.28f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 重新從 AssetDatabase 載入持久化 Prefab 資產，確保 CoinFactory 100% 綁定成功
            GameObject goldPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GoldPrefabPath);
            GameObject silverPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SilverPrefabPath);
            GameObject copperPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CopperPrefabPath);

            // 4. 建立完整 3D 主場景與大氣光照
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.74f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.40f, 0.44f, 0.35f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.74f, 0.86f, 0.96f);
            RenderSettings.fogDensity = 0.011f;

            // 主攝影機（取景涵蓋整個廣場、背景山丘小鎮、雲朵與硬幣掉落區）
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.67f, 0.83f, 0.96f);
            cam.fieldOfView = 44f;
            cam.farClipPlane = 160f;
            camObj.AddComponent<AudioListener>();
            camObj.transform.position = new Vector3(0f, 5.8f, -16.8f);
            camObj.transform.LookAt(new Vector3(0f, 4.1f, 0f));

            // 三點立體光照：溫暖主太陽光 + 冷色補光
            GameObject keyLightObj = new GameObject("SunKeyLight");
            Light keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.95f, 0.85f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyLightObj.transform.rotation = Quaternion.Euler(42f, -34f, 0f);

            GameObject rimLightObj = new GameObject("SkyRimLight");
            Light rimLight = rimLightObj.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.72f, 0.86f, 1.0f);
            rimLight.intensity = 0.55f;
            rimLight.shadows = LightShadows.None;
            rimLightObj.transform.rotation = Quaternion.Euler(24f, 150f, 0f);

            // 5. 建立精緻 3D 廣場與多層次背景世界（草原、遠山、松樹林、山丘小鎮、漂浮雲朵）
            Transform[] clouds = BuildRichStageAndBackground(
                plazaMat, stoneMat, stoneTrimMat, goldMat, lanternMat,
                meadowMat, hillMidMat, hillFarMat, trunkMat, foliageDarkMat,
                foliageLightMat, houseWallMat, roofMat, cloudMat, skyBackdropMat
            );

            // 6. 建立精緻 18 部件可動 3D 主角 (Player)
            PlayerController player = CreateOptimized3DPlayer(
                coatMat, scarfMat, leatherMat, skinMat, cheekMat, eyeMat,
                whiteMat, hairMat, basketMat, basketInnerMat, goldMat
            );

            // 7. 建立掉落物產生器 (CoinFactory) 並確實綁定三種 Prefab 與參數
            GameObject factoryObj = new GameObject("CoinFactory");
            CoinFactory factory = factoryObj.AddComponent<CoinFactory>();
            factory.goldCoinPrefab = goldPrefabAsset;
            factory.silverCoinPrefab = silverPrefabAsset;
            factory.copperCoinPrefab = copperPrefabAsset;
            factory.spawnInterval = 0.7f;
            factory.fallSpeed = 5.8f;
            factory.goldRate = 15f;
            factory.silverRate = 35f;
            factory.copperRate = 50f;
            EditorUtility.SetDirty(factory);

            // 8. 建立 UI Canvas (Money + Timer + 接幣即時跳字 + Game Over 結算視窗)
            Font uiFont = GetBuiltinFont();
            GameObject canvasObj = new GameObject("GameUI_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // 頂部 HUD 背景條
            GameObject hudBar = CreateUIImage(canvasObj.transform, "TopHUD", new Color(0.06f, 0.10f, 0.18f, 0.88f));
            RectTransform hudRect = hudBar.GetComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0.5f, 1f);
            hudRect.anchorMax = new Vector2(0.5f, 1f);
            hudRect.pivot = new Vector2(0.5f, 1f);
            hudRect.anchoredPosition = new Vector2(0f, -24f);
            hudRect.sizeDelta = new Vector2(780f, 84f);

            Text moneyText = CreateUIText(hudBar.transform, "MoneyText", "Money: $0", uiFont, 36, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.30f));
            RectTransform moneyRect = moneyText.GetComponent<RectTransform>();
            moneyRect.anchorMin = new Vector2(0f, 0f);
            moneyRect.anchorMax = new Vector2(0.56f, 1f);
            moneyRect.offsetMin = new Vector2(36f, 0f);
            moneyRect.offsetMax = Vector2.zero;

            Text timerText = CreateUIText(hudBar.transform, "TimerText", "Timer: 60.0s", uiFont, 36, TextAnchor.MiddleRight, Color.white);
            RectTransform timerRect = timerText.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0.56f, 0f);
            timerRect.anchorMax = new Vector2(1f, 1f);
            timerRect.offsetMin = Vector2.zero;
            timerRect.offsetMax = new Vector2(-36f, 0f);

            // 接幣即時加分提示字
            Text catchPopupText = CreateUIText(canvasObj.transform, "CatchPopupText", "", uiFont, 40, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.30f));
            RectTransform popRect = catchPopupText.GetComponent<RectTransform>();
            popRect.anchorMin = new Vector2(0.5f, 1f);
            popRect.anchorMax = new Vector2(0.5f, 1f);
            popRect.anchoredPosition = new Vector2(0f, -148f);
            popRect.sizeDelta = new Vector2(520f, 64f);
            catchPopupText.gameObject.SetActive(false);

            // 結算視窗 GameOverPanel
            GameObject gameOverPanel = CreateUIImage(canvasObj.transform, "GameOverPanel", new Color(0.06f, 0.09f, 0.16f, 0.94f));
            RectTransform panelRect = gameOverPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(620f, 390f);

            Text titleText = CreateUIText(gameOverPanel.transform, "TitleText", "時間結束！", uiFont, 46, TextAnchor.MiddleCenter, Color.white);
            titleText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 120f);
            titleText.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 64f);

            Text finalMoneyText = CreateUIText(gameOverPanel.transform, "FinalMoneyText", "最終所持金錢：$0", uiFont, 36, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.30f));
            finalMoneyText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 44f);
            finalMoneyText.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 56f);

            Text statsDetailText = CreateUIText(gameOverPanel.transform, "StatsDetailText", "金幣 0 枚 · 銀幣 0 枚 · 銅幣 0 枚", uiFont, 24, TextAnchor.MiddleCenter, new Color(0.82f, 0.87f, 0.94f));
            statsDetailText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);
            statsDetailText.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 44f);

            GameObject btnObj = CreateUIImage(gameOverPanel.transform, "RestartButton", new Color(0.96f, 0.64f, 0.08f, 1f));
            RectTransform btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.anchoredPosition = new Vector2(0f, -108f);
            btnRect.sizeDelta = new Vector2(260f, 66f);
            Button restartBtn = btnObj.AddComponent<Button>();
            Text btnLabel = CreateUIText(btnObj.transform, "Label", "再玩一次", uiFont, 30, TextAnchor.MiddleCenter, new Color(0.08f, 0.10f, 0.15f));
            btnLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 56f);
            gameOverPanel.SetActive(false);

            // 9. 建立導演 (GameDirector) 並完成所有參照連結
            GameObject directorObj = new GameObject("GameDirector");
            GameDirector director = directorObj.AddComponent<GameDirector>();
            SerializedObject dirSO = new SerializedObject(director);
            dirSO.FindProperty("gameDuration").floatValue = 60f;
            dirSO.FindProperty("player").objectReferenceValue = player;
            dirSO.FindProperty("coinFactory").objectReferenceValue = factory;
            dirSO.FindProperty("moneyText").objectReferenceValue = moneyText;
            dirSO.FindProperty("timerText").objectReferenceValue = timerText;
            dirSO.FindProperty("catchPopupText").objectReferenceValue = catchPopupText;
            dirSO.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            dirSO.FindProperty("finalMoneyText").objectReferenceValue = finalMoneyText;
            dirSO.FindProperty("statsDetailText").objectReferenceValue = statsDetailText;
            dirSO.FindProperty("restartButton").objectReferenceValue = restartBtn;

            SerializedProperty cloudsProp = dirSO.FindProperty("driftingClouds");
            cloudsProp.arraySize = clouds.Length;
            for (int i = 0; i < clouds.Length; i++)
            {
                cloudsProp.GetArrayElementAtIndex(i).objectReferenceValue = clouds[i];
            }
            dirSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);

            // 10. 儲存場景並加入 Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CoinCatcher3D] 已完成高質感 3D 場景、山丘小鎮背景、18 部件主角與金/銀/銅幣 Prefab 建置！請直接按下 ▶ Play 開始遊玩。");
        }

        private static Transform[] BuildRichStageAndBackground(
            Material plazaMat, Material stoneMat, Material stoneTrimMat, Material goldMat, Material lanternMat,
            Material meadowMat, Material hillMidMat, Material hillFarMat, Material trunkMat,
            Material foliageDarkMat, Material foliageLightMat, Material houseWallMat, Material roofMat,
            Material cloudMat, Material skyBackdropMat)
        {
            GameObject envRoot = new GameObject("StageAndBackground");

            // 1. 廣闊草地延伸至遠方
            GameObject meadow = CreatePart(PrimitiveType.Cylinder, "MeadowGround", envRoot.transform,
                new Vector3(0f, -0.55f, 8f), Vector3.zero, new Vector3(130f, 0.2f, 130f), meadowMat, false);

            // 2. 石磚廣場主舞台 (Y = 0 為地面)
            CreatePart(PrimitiveType.Cube, "PlazaFloor", envRoot.transform,
                new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(19.6f, 0.44f, 6.2f), plazaMat, true);

            // 廣場前緣石階飾邊（靠近攝影機 -Z 側）
            CreatePart(PrimitiveType.Cube, "PlazaFrontTrim", envRoot.transform,
                new Vector3(0f, -0.24f, -3.18f), Vector3.zero, new Vector3(20.2f, 0.40f, 0.35f), stoneTrimMat, false);

            // 金屬鑲嵌掉落動線指示條
            CreatePart(PrimitiveType.Cube, "CoinDropLaneStrip", envRoot.transform,
                new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(14.8f, 0.02f, 0.28f), goldMat, false);

            // 3. 後方歐式石雕欄杆（不遮擋後方山丘小鎮美景）
            GameObject railGroup = new GameObject("RearBalustrade");
            railGroup.transform.SetParent(envRoot.transform);
            CreatePart(PrimitiveType.Cube, "RailTop", railGroup.transform,
                new Vector3(0f, 0.94f, 2.85f), Vector3.zero, new Vector3(19.2f, 0.16f, 0.36f), stoneTrimMat, false);
            CreatePart(PrimitiveType.Cube, "RailBase", railGroup.transform,
                new Vector3(0f, 0.12f, 2.85f), Vector3.zero, new Vector3(19.2f, 0.24f, 0.44f), stoneTrimMat, false);

            for (int i = 0; i < 17; i++)
            {
                float bx = Mathf.Lerp(-8.8f, 8.8f, i / 16f);
                CreatePart(PrimitiveType.Cylinder, $"Baluster_{i}", railGroup.transform,
                    new Vector3(bx, 0.54f, 2.85f), Vector3.zero, new Vector3(0.18f, 0.34f, 0.18f), stoneMat, false);
            }

            // 4. 左右邊界石柱與溫暖發光燈籠
            BuildLanternPillar(envRoot.transform, "LeftBoundaryPillar", -8.25f, stoneMat, stoneTrimMat, goldMat, lanternMat);
            BuildLanternPillar(envRoot.transform, "RightBoundaryPillar", 8.25f, stoneMat, stoneTrimMat, goldMat, lanternMat);

            // 5. 多層次背景山丘
            GameObject hillsGroup = new GameObject("BackgroundHills");
            hillsGroup.transform.SetParent(envRoot.transform);
            CreatePart(PrimitiveType.Sphere, "HillLeftMid", hillsGroup.transform,
                new Vector3(-16f, -2.5f, 15f), Vector3.zero, new Vector3(24f, 9.5f, 16f), hillMidMat, false);
            CreatePart(PrimitiveType.Sphere, "HillRightMid", hillsGroup.transform,
                new Vector3(17f, -2.8f, 16f), Vector3.zero, new Vector3(26f, 10.5f, 16f), hillMidMat, false);
            CreatePart(PrimitiveType.Sphere, "HillCenterFar", hillsGroup.transform,
                new Vector3(2f, -4.5f, 34f), Vector3.zero, new Vector3(48f, 19f, 24f), hillFarMat, false);
            CreatePart(PrimitiveType.Sphere, "HillLeftFar", hillsGroup.transform,
                new Vector3(-28f, -3.5f, 28f), Vector3.zero, new Vector3(36f, 16f, 20f), hillFarMat, false);
            CreatePart(PrimitiveType.Sphere, "HillRightFar", hillsGroup.transform,
                new Vector3(30f, -3.8f, 27f), Vector3.zero, new Vector3(36f, 15f, 20f), hillFarMat, false);

            // 6. 背景山丘歐式小屋與鐘塔（增加畫面故事感與景深）
            GameObject villageGroup = new GameObject("HillsideVillage");
            villageGroup.transform.SetParent(envRoot.transform);
            BuildCottage(villageGroup.transform, "CottageLeft", new Vector3(-9.8f, 0.9f, 11.8f), 22f, 1.15f, houseWallMat, roofMat, lanternMat);
            BuildCottage(villageGroup.transform, "CottageRight", new Vector3(10.6f, 0.7f, 12.6f), -26f, 1.05f, houseWallMat, roofMat, lanternMat);
            BuildWatchTower(villageGroup.transform, "HillWatchTower", new Vector3(5.2f, 1.6f, 19.5f), houseWallMat, roofMat, stoneTrimMat, lanternMat);

            // 7. 風格化多層松樹林
            GameObject treesGroup = new GameObject("ForestTrees");
            treesGroup.transform.SetParent(envRoot.transform);
            Vector4[] treeSpecs = new[]
            {
                new Vector4(-12.2f, -0.3f, 6.2f, 1.25f),
                new Vector4(-9.2f, -0.2f, 8.2f, 1.05f),
                new Vector4(-15.0f, -0.3f, 4.8f, 1.35f),
                new Vector4(-5.4f, 0.0f, 10.6f, 0.95f),
                new Vector4(-1.8f, 0.2f, 13.0f, 1.10f),
                new Vector4(3.2f, 0.1f, 12.2f, 0.92f),
                new Vector4(8.4f, -0.2f, 8.6f, 1.12f),
                new Vector4(12.2f, -0.3f, 6.4f, 1.28f),
                new Vector4(15.4f, -0.3f, 4.4f, 1.18f),
                new Vector4(-13.8f, 0.6f, 14.5f, 1.20f),
                new Vector4(14.5f, 0.5f, 14.8f, 1.22f),
            };
            for (int i = 0; i < treeSpecs.Length; i++)
            {
                Vector4 t = treeSpecs[i];
                BuildStylizedTree(treesGroup.transform, $"Tree_{i}",
                    new Vector3(t.x, t.y, t.z), t.w, trunkMat, i % 2 == 0 ? foliageDarkMat : foliageLightMat);
            }

            // 8. 遠景天空柔和背景幕布與漂浮立體雲朵
            CreatePart(PrimitiveType.Quad, "SkyHorizonBackdrop", envRoot.transform,
                new Vector3(0f, 18f, 62f), Vector3.zero, new Vector3(140f, 58f, 1f), skyBackdropMat, false);

            GameObject cloudsGroup = new GameObject("SkyClouds");
            cloudsGroup.transform.SetParent(envRoot.transform);
            Transform[] cloudTransforms = new Transform[5];
            Vector4[] cloudSpecs = new[]
            {
                new Vector4(-16f, 12.2f, 22f, 1.3f),
                new Vector4(-5f, 13.8f, 27f, 1.5f),
                new Vector4(7f, 11.6f, 20f, 1.15f),
                new Vector4(18f, 13.2f, 25f, 1.4f),
                new Vector4(-24f, 10.8f, 24f, 1.1f),
            };
            for (int i = 0; i < cloudSpecs.Length; i++)
            {
                Vector4 c = cloudSpecs[i];
                cloudTransforms[i] = BuildFluffyCloud(cloudsGroup.transform, $"Cloud_{i}",
                    new Vector3(c.x, c.y, c.z), c.w, cloudMat);
            }

            return cloudTransforms;
        }

        private static void BuildLanternPillar(Transform parent, string name, float posX,
            Material stoneMat, Material trimMat, Material goldMat, Material lanternMat)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent);
            p.transform.position = new Vector3(posX, 0f, 0.25f);

            CreatePart(PrimitiveType.Cube, "Base", p.transform, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(1.1f, 0.32f, 1.1f), trimMat, false);
            CreatePart(PrimitiveType.Cube, "Shaft", p.transform, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(0.76f, 1.65f, 0.76f), stoneMat, false);
            CreatePart(PrimitiveType.Cube, "Cap", p.transform, new Vector3(0f, 2.02f, 0f), Vector3.zero, new Vector3(1.02f, 0.18f, 1.02f), trimMat, false);
            CreatePart(PrimitiveType.Sphere, "LanternCore", p.transform, new Vector3(0f, 2.38f, 0f), Vector3.zero, new Vector3(0.46f, 0.46f, 0.46f), lanternMat, false);
            CreatePart(PrimitiveType.Cylinder, "LanternRoof", p.transform, new Vector3(0f, 2.68f, 0f), Vector3.zero, new Vector3(0.58f, 0.12f, 0.58f), goldMat, false);
        }

        private static void BuildStylizedTree(Transform parent, string name, Vector3 pos, float scale,
            Material trunkMat, Material foliageMat)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            CreatePart(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.42f, 0.95f, 0.42f), trunkMat, false);
            CreatePart(PrimitiveType.Sphere, "FoliageTier1", tree.transform, new Vector3(0f, 2.15f, 0f), Vector3.zero, new Vector3(2.2f, 1.65f, 2.2f), foliageMat, false);
            CreatePart(PrimitiveType.Sphere, "FoliageTier2", tree.transform, new Vector3(0f, 3.25f, 0f), Vector3.zero, new Vector3(1.7f, 1.45f, 1.7f), foliageMat, false);
            CreatePart(PrimitiveType.Sphere, "FoliageTier3", tree.transform, new Vector3(0f, 4.20f, 0f), Vector3.zero, new Vector3(1.1f, 1.15f, 1.1f), foliageMat, false);
        }

        private static void BuildCottage(Transform parent, string name, Vector3 pos, float yaw, float scale,
            Material wallMat, Material roofMat, Material windowGlowMat)
        {
            GameObject house = new GameObject(name);
            house.transform.SetParent(parent);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            house.transform.localScale = Vector3.one * scale;

            CreatePart(PrimitiveType.Cube, "Walls", house.transform, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(2.6f, 2.3f, 2.2f), wallMat, false);
            CreatePart(PrimitiveType.Cube, "RoofLeft", house.transform, new Vector3(-0.72f, 2.75f, 0f), new Vector3(0f, 0f, 32f), new Vector3(1.85f, 0.18f, 2.55f), roofMat, false);
            CreatePart(PrimitiveType.Cube, "RoofRight", house.transform, new Vector3(0.72f, 2.75f, 0f), new Vector3(0f, 0f, -32f), new Vector3(1.85f, 0.18f, 2.55f), roofMat, false);
            CreatePart(PrimitiveType.Cube, "Window1", house.transform, new Vector3(-0.6f, 1.35f, -1.12f), Vector3.zero, new Vector3(0.55f, 0.65f, 0.08f), windowGlowMat, false);
            CreatePart(PrimitiveType.Cube, "Window2", house.transform, new Vector3(0.6f, 1.35f, -1.12f), Vector3.zero, new Vector3(0.55f, 0.65f, 0.08f), windowGlowMat, false);
        }

        private static void BuildWatchTower(Transform parent, string name, Vector3 pos,
            Material wallMat, Material roofMat, Material trimMat, Material windowGlowMat)
        {
            GameObject tower = new GameObject(name);
            tower.transform.SetParent(parent);
            tower.transform.position = pos;

            CreatePart(PrimitiveType.Cylinder, "TowerBody", tower.transform, new Vector3(0f, 2.8f, 0f), Vector3.zero, new Vector3(2.1f, 2.8f, 2.1f), wallMat, false);
            CreatePart(PrimitiveType.Cylinder, "TowerBalcony", tower.transform, new Vector3(0f, 5.4f, 0f), Vector3.zero, new Vector3(2.55f, 0.32f, 2.55f), trimMat, false);
            CreatePart(PrimitiveType.Sphere, "TowerDomeRoof", tower.transform, new Vector3(0f, 6.2f, 0f), Vector3.zero, new Vector3(2.35f, 2.1f, 2.35f), roofMat, false);
            CreatePart(PrimitiveType.Cube, "TowerWindow", tower.transform, new Vector3(0f, 4.1f, -1.06f), Vector3.zero, new Vector3(0.45f, 0.85f, 0.12f), windowGlowMat, false);
        }

        private static Transform BuildFluffyCloud(Transform parent, string name, Vector3 pos, float scale, Material cloudMat)
        {
            GameObject cloud = new GameObject(name);
            cloud.transform.SetParent(parent);
            cloud.transform.position = pos;
            cloud.transform.localScale = Vector3.one * scale;

            CreatePart(PrimitiveType.Sphere, "PuffCenter", cloud.transform, Vector3.zero, Vector3.zero, new Vector3(3.2f, 1.45f, 1.6f), cloudMat, false);
            CreatePart(PrimitiveType.Sphere, "PuffLeft", cloud.transform, new Vector3(-1.35f, -0.18f, 0.1f), Vector3.zero, new Vector3(2.1f, 1.15f, 1.35f), cloudMat, false);
            CreatePart(PrimitiveType.Sphere, "PuffRight", cloud.transform, new Vector3(1.45f, -0.15f, -0.05f), Vector3.zero, new Vector3(2.2f, 1.2f, 1.4f), cloudMat, false);
            CreatePart(PrimitiveType.Sphere, "PuffTop", cloud.transform, new Vector3(0.2f, 0.55f, 0f), Vector3.zero, new Vector3(1.9f, 1.1f, 1.25f), cloudMat, false);
            return cloud.transform;
        }

        private static void CreateCoinPrefab(
            string prefabPath,
            string objName,
            string displayName,
            int value,
            float scale,
            Material rimMat,
            Material faceMat,
            Color sparkColor)
        {
            GameObject coinObj = new GameObject(objName);

            // 金屬立體幣身
            CreatePart(PrimitiveType.Cylinder, "CoinRimBody", coinObj.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1.06f * scale, 0.11f, 1.06f * scale), rimMat, false);

            // 正反兩面浮雕貼圖幣面（雙面外凸 0.015 防止 Z-fighting，旋轉 360 度正反皆清晰）
            CreatePart(PrimitiveType.Cylinder, "CoinFaces", coinObj.transform,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.92f * scale, 0.125f, 0.92f * scale), faceMat, false);

            // Trigger 碰撞球 + Kinematic 剛體
            SphereCollider col = coinObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.66f * scale;

            Rigidbody rb = coinObj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            CoinItem item = coinObj.AddComponent<CoinItem>();
            SerializedObject itemSO = new SerializedObject(item);
            itemSO.FindProperty("coinName").stringValue = displayName;
            itemSO.FindProperty("coinValue").intValue = value;
            itemSO.FindProperty("sparkColor").colorValue = sparkColor;
            itemSO.FindProperty("fallSpeed").floatValue = 5.8f;
            itemSO.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(coinObj, prefabPath);
            Object.DestroyImmediate(coinObj);
        }

        private static PlayerController CreateOptimized3DPlayer(
            Material coatMat, Material scarfMat, Material leatherMat, Material skinMat, Material cheekMat,
            Material eyeMat, Material whiteMat, Material hairMat, Material basketMat, Material basketInnerMat,
            Material goldMat)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.tag = "Player";
            playerObj.transform.position = Vector3.zero;

            // 精準接幣碰撞盒（涵蓋頭頂接幣籃與角色上半身）
            BoxCollider col = playerObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 2.25f, 0f);
            col.size = new Vector3(2.15f, 1.35f, 1.6f);

            Rigidbody rb = playerObj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            // 角色身體動畫根節點
            GameObject bodyRoot = new GameObject("CharacterVisual");
            bodyRoot.transform.SetParent(playerObj.transform);
            bodyRoot.transform.localPosition = Vector3.zero;

            // 1. 可動左右腿與靴子
            Transform leftLeg = CreateLegPart(bodyRoot.transform, "LeftLegPivot", -0.24f, leatherMat, coatMat);
            Transform rightLeg = CreateLegPart(bodyRoot.transform, "RightLegPivot", 0.24f, leatherMat, coatMat);

            // 2. 冒險者大衣軀幹、領巾、皮帶與黃金皮帶扣
            CreatePart(PrimitiveType.Capsule, "CoatTorso", bodyRoot.transform, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.86f, 0.56f, 0.72f), coatMat, false);
            CreatePart(PrimitiveType.Cylinder, "ScarfCollar", bodyRoot.transform, new Vector3(0f, 1.56f, 0f), Vector3.zero, new Vector3(0.66f, 0.11f, 0.62f), scarfMat, false);
            CreatePart(PrimitiveType.Cube, "ScarfTail", bodyRoot.transform, new Vector3(0.18f, 1.32f, -0.38f), new Vector3(8f, 0f, -12f), new Vector3(0.22f, 0.44f, 0.08f), scarfMat, false);
            CreatePart(PrimitiveType.Cylinder, "LeatherBelt", bodyRoot.transform, new Vector3(0f, 0.92f, 0f), Vector3.zero, new Vector3(0.90f, 0.09f, 0.76f), leatherMat, false);
            CreatePart(PrimitiveType.Cube, "GoldBuckle", bodyRoot.transform, new Vector3(0f, 0.92f, -0.39f), Vector3.zero, new Vector3(0.24f, 0.18f, 0.08f), goldMat, false);

            // 3. 頭部、頭髮、眼睛高光與腮紅（面向攝影機 -Z 方向）
            CreatePart(PrimitiveType.Sphere, "Head", bodyRoot.transform, new Vector3(0f, 1.94f, 0f), Vector3.zero, new Vector3(0.74f, 0.72f, 0.72f), skinMat, false);
            CreatePart(PrimitiveType.Sphere, "HairBack", bodyRoot.transform, new Vector3(0f, 2.02f, 0.10f), Vector3.zero, new Vector3(0.76f, 0.64f, 0.68f), hairMat, false);
            CreatePart(PrimitiveType.Sphere, "LeftEye", bodyRoot.transform, new Vector3(-0.15f, 1.97f, -0.33f), Vector3.zero, new Vector3(0.11f, 0.13f, 0.08f), eyeMat, false);
            CreatePart(PrimitiveType.Sphere, "RightEye", bodyRoot.transform, new Vector3(0.15f, 1.97f, -0.33f), Vector3.zero, new Vector3(0.11f, 0.13f, 0.08f), eyeMat, false);
            CreatePart(PrimitiveType.Sphere, "LeftEyeShine", bodyRoot.transform, new Vector3(-0.12f, 2.00f, -0.37f), Vector3.zero, new Vector3(0.035f, 0.035f, 0.03f), whiteMat, false);
            CreatePart(PrimitiveType.Sphere, "RightEyeShine", bodyRoot.transform, new Vector3(0.18f, 2.00f, -0.37f), Vector3.zero, new Vector3(0.035f, 0.035f, 0.03f), whiteMat, false);
            CreatePart(PrimitiveType.Sphere, "LeftCheek", bodyRoot.transform, new Vector3(-0.24f, 1.88f, -0.29f), Vector3.zero, new Vector3(0.11f, 0.07f, 0.06f), cheekMat, false);
            CreatePart(PrimitiveType.Sphere, "RightCheek", bodyRoot.transform, new Vector3(0.24f, 1.88f, -0.29f), Vector3.zero, new Vector3(0.11f, 0.07f, 0.06f), cheekMat, false);

            // 4. 冒險家寬沿帽 + 金色帽帶 + 紅羽飾
            CreatePart(PrimitiveType.Cylinder, "HatBrim", bodyRoot.transform, new Vector3(0f, 2.24f, 0f), Vector3.zero, new Vector3(1.16f, 0.045f, 1.12f), coatMat, false);
            CreatePart(PrimitiveType.Cylinder, "HatCrown", bodyRoot.transform, new Vector3(0f, 2.40f, 0f), Vector3.zero, new Vector3(0.70f, 0.17f, 0.68f), coatMat, false);
            CreatePart(PrimitiveType.Cylinder, "HatGoldBand", bodyRoot.transform, new Vector3(0f, 2.30f, 0f), Vector3.zero, new Vector3(0.73f, 0.045f, 0.71f), goldMat, false);
            CreatePart(PrimitiveType.Capsule, "HatFeather", bodyRoot.transform, new Vector3(0.38f, 2.50f, 0.04f), new Vector3(0f, 0f, -28f), new Vector3(0.10f, 0.22f, 0.06f), scarfMat, false);

            // 5. 高舉雙臂捧住接幣籃
            CreateArmPart(bodyRoot.transform, "LeftArm", -0.52f, 24f, coatMat, skinMat);
            CreateArmPart(bodyRoot.transform, "RightArm", 0.52f, -24f, coatMat, skinMat);

            // 6. 頭頂精緻編織鑲金接幣籃
            GameObject basket = new GameObject("CoinBasket");
            basket.transform.SetParent(bodyRoot.transform);
            basket.transform.localPosition = new Vector3(0f, 2.66f, 0f);

            CreatePart(PrimitiveType.Cylinder, "BasketBody", basket.transform, Vector3.zero, Vector3.zero, new Vector3(1.88f, 0.32f, 1.48f), basketMat, false);
            CreatePart(PrimitiveType.Cylinder, "BasketHollowTop", basket.transform, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(1.66f, 0.08f, 1.28f), basketInnerMat, false);
            CreatePart(PrimitiveType.Cylinder, "BasketTopGoldRim", basket.transform, new Vector3(0f, 0.32f, 0f), Vector3.zero, new Vector3(1.98f, 0.055f, 1.56f), goldMat, false);
            CreatePart(PrimitiveType.Cylinder, "BasketBottomBand", basket.transform, new Vector3(0f, -0.28f, 0f), Vector3.zero, new Vector3(1.70f, 0.045f, 1.34f), goldMat, false);

            // 7. 接幣粒子火花系統
            GameObject fxObj = new GameObject("CatchSparkParticles");
            fxObj.transform.SetParent(basket.transform);
            fxObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 4.5f;
            main.startSize = 0.24f;
            main.gravityModifier = 1.4f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.55f;
            ParticleSystemRenderer psr = fxObj.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = goldMat;

            PlayerController ctrl = playerObj.AddComponent<PlayerController>();
            SerializedObject ctrlSO = new SerializedObject(ctrl);
            ctrlSO.FindProperty("moveSpeed").floatValue = 10.5f;
            ctrlSO.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
            ctrlSO.FindProperty("leftLegPivot").objectReferenceValue = leftLeg;
            ctrlSO.FindProperty("rightLegPivot").objectReferenceValue = rightLeg;
            ctrlSO.FindProperty("basketVisual").objectReferenceValue = basket.transform;
            ctrlSO.FindProperty("catchSparkParticles").objectReferenceValue = ps;
            ctrlSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);

            return ctrl;
        }

        private static Transform CreateLegPart(Transform parent, string name, float offsetX, Material bootMat, Material pantsMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent);
            pivot.transform.localPosition = new Vector3(offsetX, 0.68f, 0f);

            CreatePart(PrimitiveType.Capsule, "Leg", pivot.transform, new Vector3(0f, -0.28f, 0f), Vector3.zero, new Vector3(0.28f, 0.30f, 0.28f), pantsMat, false);
            CreatePart(PrimitiveType.Cube, "Boot", pivot.transform, new Vector3(0f, -0.56f, -0.06f), Vector3.zero, new Vector3(0.30f, 0.22f, 0.44f), bootMat, false);
            return pivot.transform;
        }

        private static void CreateArmPart(Transform parent, string name, float offsetX, float zAngle, Material sleeveMat, Material skinMat)
        {
            GameObject arm = new GameObject(name);
            arm.transform.SetParent(parent);
            arm.transform.localPosition = new Vector3(offsetX, 1.44f, 0f);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);

            CreatePart(PrimitiveType.Capsule, "Sleeve", arm.transform, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.22f, 0.44f, 0.22f), sleeveMat, false);
            CreatePart(PrimitiveType.Sphere, "Hand", arm.transform, new Vector3(0f, 0.88f, 0f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), skinMat, false);
        }

        private static GameObject CreatePart(
            PrimitiveType primitive, string name, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale,
            Material mat, bool keepCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(primitive);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = localPos;
            obj.transform.localEulerAngles = localEuler;
            obj.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider col = obj.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return obj;
        }

        // --- 程序化 PNG 貼圖產生器（金/銀/銅幣紋理、石磚廣場、編織籃）---

        private static Texture2D SaveProceduralTexture(string assetPath, Texture2D tex)
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(assetPath, png);
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D BuildCoinTexture(Color highlight, Color mid, Color dark, int innerRings)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / (size * 0.5f);
                    float dy = (y - cy) / (size * 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // 徑向金屬漸層
                    float sheen = Mathf.Clamp01(1f - Mathf.Sqrt((dx + 0.25f) * (dx + 0.25f) + (dy - 0.25f) * (dy - 0.25f)) * 0.72f);
                    Color c = Color.Lerp(dark, mid, Mathf.Clamp01(1f - dist * 0.55f));
                    c = Color.Lerp(c, highlight, sheen * 0.65f);

                    // 外圍齒紋邊框
                    if (dist > 0.84f && dist < 0.93f) c = Color.Lerp(c, highlight, 0.55f);
                    else if (dist > 0.79f && dist <= 0.84f) c = Color.Lerp(c, dark, 0.55f);

                    // 中央星徽 / 階層紋章（金幣3星環、銀幣2環、銅幣1環）
                    float angle = Mathf.Atan2(dy, dx);
                    float starRadius = 0.26f + 0.14f * Mathf.Cos(angle * (innerRings + 3));
                    if (dist < starRadius)
                    {
                        c = Color.Lerp(c, highlight, 0.45f);
                    }
                    else if (dist < starRadius + 0.045f)
                    {
                        c = Color.Lerp(c, dark, 0.45f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildPlazaTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int tile = 64;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x / tile;
                    int gy = y / tile;
                    int lx = x % tile;
                    int ly = y % tile;
                    bool mortar = lx < 3 || ly < 3;
                    float tint = ((gx * 7 + gy * 13) % 5) * 0.014f;
                    Color c = mortar
                        ? new Color(0.64f, 0.60f, 0.54f)
                        : new Color(0.84f + tint, 0.80f + tint, 0.73f + tint);
                    if (!mortar && (lx == 3 || ly == 3)) c = Color.Lerp(c, Color.white, 0.25f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBasketTexture()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int strip = 16;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool alt = ((x / strip) + (y / strip)) % 2 == 0;
                    int lx = x % strip;
                    int ly = y % strip;
                    bool gap = lx == 0 || ly == 0;
                    Color c = gap
                        ? new Color(0.36f, 0.21f, 0.09f)
                        : (alt ? new Color(0.74f, 0.50f, 0.25f) : new Color(0.62f, 0.39f, 0.18f));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Material CreateOrUpdateMaterial(
            string assetPath, Color color, float metallic, float smoothness,
            Texture2D mainTex = null, Color? emissionColor = null)
        {
            bool isUrp =
#if UNITY_6000_0_OR_NEWER
                GraphicsSettings.defaultRenderPipeline != null || QualitySettings.renderPipeline != null;
#else
                GraphicsSettings.currentRenderPipeline != null;
#endif
            Shader shader = isUrp
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emissionColor.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateUIImage(Transform parent, string name, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private static Text CreateUIText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = FontStyle.Bold;
            return txt;
        }

        private static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{folderName}"))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
#endif
