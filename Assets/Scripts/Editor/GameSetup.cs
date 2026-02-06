using UnityEngine;
using UnityEditor;
using System.IO;

namespace ReactUI.Editor
{
    /// <summary>
    /// Editor script to set up the 2D platformer game.
    /// Creates prefabs, configures the scene, and sets up tags/layers.
    /// </summary>
    public static class GameSetup
    {
        private const string KENNEY_PATH = "Assets/Art/kenney_new-platformer-pack-1.1/Sprites";
        private const string PREFAB_PATH = "Assets/Prefabs";

        [MenuItem("React-UI/Setup Game %#g")]
        public static void SetupGame()
        {
            Debug.Log("[GameSetup] Starting game setup...");

            // Create required folders
            CreateFolders();

            // Set up tags and layers
            SetupTagsAndLayers();

            // Create prefabs
            CreatePlayerPrefab();
            CreateCoinPrefab();
            CreateGroundPrefab();

            // Set up the scene
            SetupScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[GameSetup] Game setup complete!");
        }

        [MenuItem("React-UI/Create Player Prefab")]
        public static void CreatePlayerPrefab()
        {
            CreateFolders();
            SetupTagsAndLayers();

            // Load the player sprite
            string spritePath = $"{KENNEY_PATH}/Characters/Default/character_beige_idle.png";
            Sprite playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            if (playerSprite == null)
            {
                Debug.LogError($"[GameSetup] Could not load player sprite at: {spritePath}");
                return;
            }

            // Create player GameObject
            GameObject player = new GameObject("Player");

            // Add SpriteRenderer
            SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = playerSprite;
            sr.sortingOrder = 10;

            // Add Rigidbody2D
            Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Add CapsuleCollider2D
            CapsuleCollider2D col = player.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 1.0f);
            col.offset = new Vector2(0, 0);

            // Add PlayerController script
            var playerControllerType = System.Type.GetType("ReactUI.Player.PlayerController, Assembly-CSharp");
            if (playerControllerType != null)
            {
                player.AddComponent(playerControllerType);
            }
            else
            {
                Debug.LogWarning("[GameSetup] PlayerController script not found. Make sure scripts are compiled.");
            }

            // Add CoinCollector script
            var coinCollectorType = System.Type.GetType("ReactUI.Player.CoinCollector, Assembly-CSharp");
            if (coinCollectorType != null)
            {
                player.AddComponent(coinCollectorType);
            }
            else
            {
                Debug.LogWarning("[GameSetup] CoinCollector script not found. Make sure scripts are compiled.");
            }

            // Add PlayerInput component
            var playerInputType = System.Type.GetType("UnityEngine.InputSystem.PlayerInput, Unity.InputSystem");
            if (playerInputType != null)
            {
                var playerInput = player.AddComponent(playerInputType);
                
                // Try to assign the input actions asset
                var actionsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(
                    "Assets/InputSystem_Actions.inputactions");
                if (actionsAsset != null && playerInput != null)
                {
                    var actionsProperty = playerInputType.GetProperty("actions");
                    actionsProperty?.SetValue(playerInput, actionsAsset);
                }
            }

            // Set tag
            player.tag = "Player";

            // Create GroundCheck child object
            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(player.transform);
            groundCheck.transform.localPosition = new Vector3(0, -0.55f, 0);

            // Save as prefab
            string prefabPath = $"{PREFAB_PATH}/Player.prefab";
            PrefabUtility.SaveAsPrefabAsset(player, prefabPath);
            Debug.Log($"[GameSetup] Created Player prefab at: {prefabPath}");

            // Destroy the temporary object
            Object.DestroyImmediate(player);
        }

        [MenuItem("React-UI/Create Coin Prefab")]
        public static void CreateCoinPrefab()
        {
            CreateFolders();
            SetupTagsAndLayers();

            // Load the coin sprite
            string spritePath = $"{KENNEY_PATH}/Tiles/Default/coin_gold.png";
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            if (coinSprite == null)
            {
                Debug.LogError($"[GameSetup] Could not load coin sprite at: {spritePath}");
                return;
            }

            // Create coin GameObject
            GameObject coin = new GameObject("Coin");

            // Add SpriteRenderer
            SpriteRenderer sr = coin.AddComponent<SpriteRenderer>();
            sr.sprite = coinSprite;
            sr.sortingOrder = 5;

            // Add CircleCollider2D as trigger
            CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            // Add Coin script
            var coinType = System.Type.GetType("ReactUI.Collectibles.Coin, Assembly-CSharp");
            if (coinType != null)
            {
                coin.AddComponent(coinType);
            }
            else
            {
                Debug.LogWarning("[GameSetup] Coin script not found. Make sure scripts are compiled.");
            }

            // Set tag
            coin.tag = "Coin";

            // Save as prefab
            string prefabPath = $"{PREFAB_PATH}/Coin.prefab";
            PrefabUtility.SaveAsPrefabAsset(coin, prefabPath);
            Debug.Log($"[GameSetup] Created Coin prefab at: {prefabPath}");

            // Destroy the temporary object
            Object.DestroyImmediate(coin);
        }

        [MenuItem("React-UI/Create Ground Prefab")]
        public static void CreateGroundPrefab()
        {
            CreateFolders();
            SetupTagsAndLayers();

            // Load the ground sprite - use terrain_grass_block_top for the top surface
            string spritePath = $"{KENNEY_PATH}/Tiles/Default/terrain_grass_block_top.png";
            Sprite groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            if (groundSprite == null)
            {
                // Try alternative paths
                spritePath = $"{KENNEY_PATH}/Tiles/Default/terrain_grass_block.png";
                groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            }

            if (groundSprite == null)
            {
                spritePath = $"{KENNEY_PATH}/Tiles/Default/terrain_grass_block_center.png";
                groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            }

            if (groundSprite == null)
            {
                Debug.LogError($"[GameSetup] Could not load ground sprite at any expected path");
                return;
            }

            // Create ground GameObject
            GameObject ground = new GameObject("Ground");

            // Add SpriteRenderer
            SpriteRenderer sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = groundSprite;
            sr.sortingOrder = 0;

            // Add BoxCollider2D
            BoxCollider2D col = ground.AddComponent<BoxCollider2D>();
            col.size = sr.sprite.bounds.size;

            // Set layer to Ground
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0)
            {
                ground.layer = groundLayer;
            }

            // Save as prefab
            string prefabPath = $"{PREFAB_PATH}/Ground.prefab";
            PrefabUtility.SaveAsPrefabAsset(ground, prefabPath);
            Debug.Log($"[GameSetup] Created Ground prefab at: {prefabPath}");

            // Destroy the temporary object
            Object.DestroyImmediate(ground);
        }

        [MenuItem("React-UI/Setup Scene")]
        public static void SetupScene()
        {
            SetupTagsAndLayers();

            // Load prefabs
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Player.prefab");
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Coin.prefab");
            GameObject groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Ground.prefab");

            // Find or create GameManager
            var gameManagerType = System.Type.GetType("ReactUI.GameManager, Assembly-CSharp");
            if (gameManagerType != null)
            {
                var existingGM = Object.FindFirstObjectByType(gameManagerType);
                if (existingGM == null)
                {
                    GameObject gmObj = new GameObject("GameManager");
                    gmObj.AddComponent(gameManagerType);
                    Debug.Log("[GameSetup] Created GameManager in scene");
                }
            }

            // Instantiate Player
            if (playerPrefab != null)
            {
                GameObject existingPlayer = GameObject.FindWithTag("Player");
                if (existingPlayer == null)
                {
                    GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                    player.transform.position = new Vector3(0, 2, 0);
                    Debug.Log("[GameSetup] Added Player to scene");
                }
            }
            else
            {
                Debug.LogWarning("[GameSetup] Player prefab not found. Run 'Create Player Prefab' first.");
            }

            // Create ground platform
            if (groundPrefab != null)
            {
                // Check if ground already exists
                GameObject existingGround = GameObject.Find("Ground_Platform");
                if (existingGround == null)
                {
                    // Create a parent for ground tiles
                    GameObject platform = new GameObject("Ground_Platform");
                    platform.transform.position = Vector3.zero;

                    // Create a long platform using multiple tiles
                    Sprite groundSprite = groundPrefab.GetComponent<SpriteRenderer>()?.sprite;
                    float tileWidth = groundSprite != null ? groundSprite.bounds.size.x : 1f;

                    for (int i = -5; i <= 5; i++)
                    {
                        GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(groundPrefab);
                        tile.transform.SetParent(platform.transform);
                        tile.transform.localPosition = new Vector3(i * tileWidth, -2, 0);
                        tile.name = $"Ground_{i + 6}";
                    }

                    Debug.Log("[GameSetup] Created ground platform in scene");
                }
            }
            else
            {
                Debug.LogWarning("[GameSetup] Ground prefab not found. Run 'Create Ground Prefab' first.");
            }

            // Place coins
            if (coinPrefab != null)
            {
                GameObject existingCoins = GameObject.Find("Coins");
                if (existingCoins == null)
                {
                    GameObject coinsParent = new GameObject("Coins");
                    coinsParent.transform.position = Vector3.zero;

                    // Place coins at various positions
                    Vector3[] coinPositions = new Vector3[]
                    {
                        new Vector3(-3, 0, 0),
                        new Vector3(-1, 0, 0),
                        new Vector3(1, 1, 0),
                        new Vector3(3, 0, 0),
                        new Vector3(0, 2, 0),
                    };

                    for (int i = 0; i < coinPositions.Length; i++)
                    {
                        GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
                        coin.transform.SetParent(coinsParent.transform);
                        coin.transform.localPosition = coinPositions[i];
                        coin.name = $"Coin_{i + 1}";
                    }

                    Debug.Log($"[GameSetup] Placed {coinPositions.Length} coins in scene");
                }
            }
            else
            {
                Debug.LogWarning("[GameSetup] Coin prefab not found. Run 'Create Coin Prefab' first.");
            }

            // Configure camera
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.position = new Vector3(0, 0, -10);
                mainCamera.orthographicSize = 5;
                mainCamera.backgroundColor = new Color(0.4f, 0.6f, 0.9f); // Sky blue
            }

            // Mark scene as dirty so changes are saved
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            Debug.Log("[GameSetup] Scene setup complete!");
        }

        private static void CreateFolders()
        {
            if (!AssetDatabase.IsValidFolder(PREFAB_PATH))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
                Debug.Log("[GameSetup] Created Prefabs folder");
            }
        }

        private static void SetupTagsAndLayers()
        {
            // Add "Coin" tag if it doesn't exist
            AddTag("Coin");

            // Add "Ground" layer if it doesn't exist
            AddLayer("Ground");
        }

        private static void AddTag(string tagName)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/TagManager.asset"));
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            // Check if tag already exists
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
                if (t.stringValue.Equals(tagName))
                {
                    return; // Tag already exists
                }
            }

            // Add new tag
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            SerializedProperty newTag = tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1);
            newTag.stringValue = tagName;
            tagManager.ApplyModifiedProperties();

            Debug.Log($"[GameSetup] Added tag: {tagName}");
        }

        private static void AddLayer(string layerName)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/TagManager.asset"));
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            // Check if layer already exists
            for (int i = 0; i < layersProp.arraySize; i++)
            {
                SerializedProperty layer = layersProp.GetArrayElementAtIndex(i);
                if (layer.stringValue.Equals(layerName))
                {
                    return; // Layer already exists
                }
            }

            // Find first empty layer slot (layers 0-7 are built-in)
            for (int i = 8; i < layersProp.arraySize; i++)
            {
                SerializedProperty layer = layersProp.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    Debug.Log($"[GameSetup] Added layer: {layerName} at index {i}");
                    return;
                }
            }

            Debug.LogWarning($"[GameSetup] Could not add layer '{layerName}'. All layer slots are full.");
        }
    }
}
