using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HW8SceneBuilder
{
    private const string SpritesDir = "Assets/Sprites";
    private const string AnimationsDir = "Assets/Animations";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string ScenesDir = "Assets/Scenes";

    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string ClearScenePath = "Assets/Scenes/ClearScene.unity";

    [MenuItem("HW8/Rebuild ClimbCloud Scenes")]
    public static void BuildAll()
    {
        EnsureFolder(SpritesDir);
        EnsureFolder(AnimationsDir);
        EnsureFolder(PrefabsDir);
        EnsureFolder(ScenesDir);

        // 1. 確保所有 PNG 皆以 2D Sprite 格式匯入
        ConfigureSprites();

        // 2. 載入所有 Sprite 資源
        Sprite catWalk1 = LoadSprite("cat_walk1.png");
        Sprite catWalk2 = LoadSprite("cat_walk2.png");
        Sprite catWalk3 = LoadSprite("cat_walk3.png");
        Sprite catJump1 = LoadSprite("cat_jump1.png");
        Sprite catJump2 = LoadSprite("cat_jump2.png");
        Sprite catJump3 = LoadSprite("cat_jump3.png");
        Sprite cloudSprite = LoadSprite("cloud.png");
        Sprite flagSprite = LoadSprite("flag.png");
        Sprite bgSprite = LoadSprite("background.png");
        Sprite bgClearSprite = LoadSprite("background_clear.png");

        // 3. 建立走路 / 跳躍動畫與 Animator Controller
        AnimationClip walkClip = CreateSpriteAnimation(
            $"{AnimationsDir}/Walk.anim",
            new[] { catWalk1, catWalk2, catWalk3, catWalk2, catWalk1 },
            new[] { 0.0f, 0.12f, 0.24f, 0.36f, 0.48f },
            true
        );

        AnimationClip jumpClip = CreateSpriteAnimation(
            $"{AnimationsDir}/Jump.anim",
            new[] { catJump1, catJump2, catJump3, catWalk1 },
            new[] { 0.0f, 0.10f, 0.24f, 0.42f },
            false
        );

        AnimatorController catController = CreateCatAnimatorController(walkClip, jumpClip);

        // 4. 建立雲朵 Prefab（BoxCollider2D + Kinematic Rigidbody2D）
        GameObject cloudPrefab = CreateCloudPrefab(cloudSprite);

        // 5. 建立 GameScene
        BuildGameScene(catWalk1, catController, cloudPrefab, flagSprite, bgSprite);

        // 6. 建立 ClearScene
        BuildClearScene(bgClearSprite);

        // 7. 設定 Build Settings 場景順序（0: GameScene, 1: ClearScene）
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(GameScenePath, true),
            new EditorBuildSettingsScene(ClearScenePath, true)
        };

        // 預設開啟 GameScene 方便立即 Play 測試
        EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HW8SceneBuilder] BuildAll completed successfully.");
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static void ConfigureSprites()
    {
        string[] files = Directory.GetFiles(SpritesDir, "*.png");
        foreach (string file in files)
        {
            string assetPath = file.Replace("\\", "/");
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            float targetPpu = assetPath.EndsWith("/cloud.png") ? 170f : 100f;
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, targetPpu))
            {
                importer.spritePixelsPerUnit = targetPpu;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
        AssetDatabase.Refresh();
    }

    private static Sprite LoadSprite(string fileName)
    {
        string path = $"{SpritesDir}/{fileName}";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            throw new System.Exception($"[HW8SceneBuilder] Failed to load sprite at {path}");
        }
        return sprite;
    }

    private static AnimationClip CreateSpriteAnimation(string assetPath, Sprite[] sprites, float[] times, bool loop)
    {
        AnimationClip clip = new AnimationClip
        {
            frameRate = 60f
        };

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyFrames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyFrames[i] = new ObjectReferenceKeyframe
            {
                time = times[i],
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyFrames);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }

        AssetDatabase.CreateAsset(clip, assetPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
    }

    private static AnimatorController CreateCatAnimatorController(AnimationClip walkClip, AnimationClip jumpClip)
    {
        string controllerPath = $"{AnimationsDir}/cat.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
        {
            AssetDatabase.DeleteAsset(controllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("JumpTrigger", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;
        AnimatorState walkState = rootStateMachine.AddState("Walk");
        walkState.motion = walkClip;
        rootStateMachine.defaultState = walkState;

        AnimatorState jumpState = rootStateMachine.AddState("Jump");
        jumpState.motion = jumpClip;

        AnimatorStateTransition walkToJump = walkState.AddTransition(jumpState);
        walkToJump.AddCondition(AnimatorConditionMode.If, 0f, "JumpTrigger");
        walkToJump.hasExitTime = false;
        walkToJump.duration = 0f;

        AnimatorStateTransition jumpToWalk = jumpState.AddTransition(walkState);
        jumpToWalk.hasExitTime = true;
        jumpToWalk.exitTime = 1.0f;
        jumpToWalk.duration = 0f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject CreateCloudPrefab(Sprite cloudSprite)
    {
        GameObject cloud = new GameObject("cloud");
        SpriteRenderer sr = cloud.AddComponent<SpriteRenderer>();
        sr.sprite = cloudSprite;
        sr.sortingOrder = 0;

        // 雲朵平台物理設定：BoxCollider2D + PlatformEffector2D（單向平台，可由下往上穿過、上方穩固踩踏）+ Kinematic Rigidbody2D
        BoxCollider2D box = cloud.AddComponent<BoxCollider2D>();
        box.offset = new Vector2(0f, -0.02f);
        box.size = new Vector2(1.35f, 0.34f);
        box.usedByEffector = true;

        PlatformEffector2D effector = cloud.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;

        Rigidbody2D rb = cloud.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;

        string prefabPath = $"{PrefabsDir}/cloudPrefab.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(cloud, prefabPath);
        Object.DestroyImmediate(cloud);
        return prefab;
    }

    private static void BuildGameScene(
        Sprite catSprite,
        AnimatorController catController,
        GameObject cloudPrefab,
        Sprite flagSprite,
        Sprite bgSprite)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Main Camera（2D Orthographic + CameraController）
        GameObject cameraObj = new GameObject("Main Camera");
        cameraObj.tag = "MainCamera";
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.12f, 0.28f);
        cameraObj.AddComponent<AudioListener>();
        cameraObj.transform.position = new Vector3(0f, 0f, -10f);
        CameraController camCtrl = cameraObj.AddComponent<CameraController>();

        // 延伸夜空背景（涵蓋整個起點到終點旗高度）
        GameObject bgObj = new GameObject("background");
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgSprite;
        bgSr.sortingOrder = -10;
        bgObj.transform.position = new Vector3(0f, 7.5f, 0f);
        bgObj.transform.localScale = new Vector3(3.2f, 3.4f, 1f);

        // 玩家角色 cat（依簡報 Fig.6-66 置於 (-0.2, 0.2, 0) 中央雲朵上方）
        GameObject catObj = new GameObject("cat");
        catObj.transform.position = new Vector3(-0.2f, 0.2f, 0f);
        SpriteRenderer catSr = catObj.AddComponent<SpriteRenderer>();
        catSr.sprite = catSprite;
        catSr.sortingOrder = 10;

        Rigidbody2D catRb = catObj.AddComponent<Rigidbody2D>();
        catRb.bodyType = RigidbodyType2D.Dynamic;
        catRb.gravityScale = 3f;
        catRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // 依 CH09 頁 39~44 組合碰撞體：腳底 CircleCollider2D + 身體 BoxCollider2D
        CircleCollider2D footCol = catObj.AddComponent<CircleCollider2D>();
        footCol.offset = new Vector2(0f, -0.34f);
        footCol.radius = 0.18f;

        BoxCollider2D bodyCol = catObj.AddComponent<BoxCollider2D>();
        bodyCol.offset = new Vector2(0f, 0.05f);
        bodyCol.size = new Vector2(0.38f, 0.56f);

        Animator catAnim = catObj.AddComponent<Animator>();
        catAnim.runtimeAnimatorController = catController;

        PlayerController playerCtrl = catObj.AddComponent<PlayerController>();
        playerCtrl.jumpForce = 14.5f;
        playerCtrl.walkForce = 45.0f;
        playerCtrl.maxWalkSpeed = 3.2f;

        camCtrl.player = catObj;

        // 雲朵平台關卡配置（完全對照簡報 CH09 頁 97 Fig.6-66 座標與縮放）
        (Vector3 pos, Vector3 scale)[] cloudLayout =
        {
            // 底部安全雲朵地板（三朵並排）
            (new Vector3(-1.8f, -5.1f, 0f), new Vector3(1.2f, 1f, 1f)),
            (new Vector3( 0.0f, -5.1f, 0f), new Vector3(1.2f, 1f, 1f)),
            (new Vector3( 1.8f, -5.1f, 0f), new Vector3(1.2f, 1f, 1f)),
            // 攀升雲朵階梯
            (new Vector3(-2.0f, -2.8f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3( 2.1f, -2.1f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3(-0.2f, -0.7f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3(-1.8f,  1.8f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3( 1.7f,  2.5f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3(-0.1f,  4.2f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3( 2.2f,  6.4f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3(-2.1f,  7.7f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3( 1.2f,  9.0f, 0f), new Vector3(0.9f, 1f, 1f)),
            (new Vector3(-1.0f, 11.0f, 0f), new Vector3(0.8f, 1f, 1f)),
            (new Vector3(-2.0f, 13.0f, 0f), new Vector3(0.7f, 1f, 1f)),
            (new Vector3( 1.4f, 13.2f, 0f), new Vector3(1.0f, 1f, 1f)),
            (new Vector3(-1.1f, 15.5f, 0f), new Vector3(0.6f, 1f, 1f)),
            (new Vector3( 1.0f, 16.6f, 0f), new Vector3(1.0f, 1f, 1f))  // 終點平台
        };

        GameObject cloudsRoot = new GameObject("Clouds");
        for (int i = 0; i < cloudLayout.Length; i++)
        {
            GameObject c = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab);
            c.name = i < 3 ? $"cloud_floor_{i + 1}" : (i == cloudLayout.Length - 1 ? "cloud_goal" : $"cloud_{i - 2}");
            c.transform.SetParent(cloudsRoot.transform, false);
            c.transform.position = cloudLayout[i].pos;
            c.transform.localScale = cloudLayout[i].scale;
        }

        // 終點旗 flag（對照簡報頁 98 Fig.6-67 座標，設定 Is Trigger）
        GameObject flagObj = new GameObject("flag");
        flagObj.transform.position = new Vector3(0.9f, 17.4f, 0f);
        SpriteRenderer flagSr = flagObj.AddComponent<SpriteRenderer>();
        flagSr.sprite = flagSprite;
        flagSr.sortingOrder = 5;

        BoxCollider2D flagCol = flagObj.AddComponent<BoxCollider2D>();
        flagCol.isTrigger = true;
        flagCol.size = new Vector2(0.9f, 1.3f);

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    private static void BuildClearScene(Sprite bgClearSprite)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Main Camera
        GameObject cameraObj = new GameObject("Main Camera");
        cameraObj.tag = "MainCamera";
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.07f, 0.18f);
        cameraObj.AddComponent<AudioListener>();
        cameraObj.transform.position = new Vector3(0f, 0f, -10f);

        // 過關背景圖
        GameObject bgObj = new GameObject("background_clear");
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgClearSprite;
        bgSr.sortingOrder = 0;
        bgObj.transform.position = new Vector3(0f, 0f, 0f);

        // ClearDirector（點擊畫面任意處切回 GameScene）
        GameObject directorObj = new GameObject("ClearDirector");
        directorObj.AddComponent<ClearDirector>();

        EditorSceneManager.SaveScene(scene, ClearScenePath);
    }
}
