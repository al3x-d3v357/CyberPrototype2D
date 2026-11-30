using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CyberPrototype.DragonBones;
using CyberPrototype.Gameplay;

namespace CyberPrototype.Editor
{
    public static class CyberPrototypeSceneBuilder
    {
        private static readonly Dictionary<string, Sprite> _tileCache = new Dictionary<string, Sprite>();

        [MenuItem("CyberPrototype/Build Prototype Scene")]
        public static void BuildScene()
        {
            _tileCache.Clear();
            PrepareTileSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Zero-friction PhysicsMaterial2D so characters never snag on walls or edges
            var noFrictionMat = new PhysicsMaterial2D("NoFriction")
            {
                friction = 0f,
                bounciness = 0f
            };

            // 1. Camera with dark sci-fi backdrop
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 4.2f;
                cam.transform.position = new Vector3(0f, 1.9f, -10f);
                cam.backgroundColor = new Color(0.06f, 0.07f, 0.12f, 1f);
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            // 2. Sci-Fi Lab Level Layout from Tileset (grid-snapped, zero overlap)
            var levelRoot = new GameObject("Level_SciFiLab");

            // 2a. Background Panels, Lab Windows (row y=2.5) & Symmetric Pillars
            var bgRoot = new GameObject("BackgroundLayer");
            bgRoot.transform.SetParent(levelRoot.transform, false);
            for (int x = -10; x <= 10; x++)
            {
                for (int y = 0; y <= 4; y++)
                {
                    bool isWindow = (y == 2) && (Mathf.Abs(x) == 3 || Mathf.Abs(x) == 4 || Mathf.Abs(x) == 8);
                    PlaceTile(bgRoot.transform, isWindow ? "bg_lab_window" : "bg_wall_panel", new Vector3(x, y + 0.5f, 0f), 1);
                }

                if (x == -6 || x == 6)
                {
                    for (int y = 0; y <= 4; y++)
                    {
                        PlaceTile(bgRoot.transform, "pillar_mid", new Vector3(x, y + 0.5f, 0f), 3);
                    }
                }
            }

            // 2b. Solid Ground & Fill with ONE continuous BoxCollider2D (zero tile-seam snagging)
            var groundRoot = new GameObject("GroundLayer");
            groundRoot.transform.SetParent(levelRoot.transform, false);
            for (int x = -11; x <= 11; x++)
            {
                string topTile = x == -11 ? "ground_top_left" : (x == 11 ? "ground_top_right" : "ground_top_mid");
                PlaceTile(groundRoot.transform, topTile, new Vector3(x, -0.5f, 0f), 10);

                string fillTile = (Mathf.Abs(x) % 2 == 0) ? "ground_fill_a" : "ground_fill_b";
                PlaceTile(groundRoot.transform, fillTile, new Vector3(x, -1.5f, 0f), 10);
            }
            var groundCol = groundRoot.AddComponent<BoxCollider2D>();
            groundCol.offset = new Vector2(0f, -0.5f);
            groundCol.size = new Vector2(23f, 1.0f);
            groundCol.sharedMaterial = noFrictionMat;

            // 2c. Side Arena Walls & Ceiling (flush on grid, ONE continuous collider per wall)
            for (int y = 0; y <= 4; y++)
            {
                PlaceTile(groundRoot.transform, "wall_left", new Vector3(-11f, y + 0.5f, 0f), 11);
                PlaceTile(groundRoot.transform, "wall_right", new Vector3(11f, y + 0.5f, 0f), 11);
            }
            for (int x = -11; x <= 11; x++)
            {
                string ceilTile = x == -11 ? "ceiling_left" : (x == 11 ? "ceiling_right" : "ceiling_mid");
                PlaceTile(groundRoot.transform, ceilTile, new Vector3(x, 5.5f, 0f), 11);
            }
            CreateWallCollider(groundRoot.transform, "WallColliderLeft", new Vector2(-11f, 3f), new Vector2(1f, 8f), noFrictionMat);
            CreateWallCollider(groundRoot.transform, "WallColliderRight", new Vector2(11f, 3f), new Vector2(1f, 8f), noFrictionMat);

            // 2d. One-Way Elevated Platforms (continuous collider + PlatformEffector2D)
            var platRoot = new GameObject("PlatformsLayer");
            platRoot.transform.SetParent(levelRoot.transform, false);
            PlaceContinuousPlatform(platRoot.transform, -7, -4, 1.5f, isBridge: false);
            PlaceContinuousPlatform(platRoot.transform, 4, 7, 1.5f, isBridge: false);
            PlaceContinuousPlatform(platRoot.transform, -2, 2, 2.7f, isBridge: true);

            // 2e. Sci-Fi Props (decorative background props so players never get stuck)
            var propsRoot = new GameObject("PropsLayer");
            propsRoot.transform.SetParent(levelRoot.transform, false);
            PlaceTile(propsRoot.transform, "crate_tech", new Vector3(-8.5f, 0.5f, 0f), 6);
            PlaceTile(propsRoot.transform, "terminal_holo", new Vector3(0.0f, 0.5f, 0f), 6);
            PlaceTile(propsRoot.transform, "crate_tech", new Vector3(8.5f, 0.5f, 0f), 6);

            // 3. Player: Personagem Cibernetica (Purple Robot)
            var playerGo = new GameObject("Player_PersonagemCibernetica");
            playerGo.transform.position = new Vector3(-3.5f, 0.0f, 0f);
            var pDb = playerGo.AddComponent<DragonBonesArmaturePlayer>();
            pDb.resourceFolder = "DragonBones/PersonagemCibernetica";
            pDb.characterName = "PersonagemCibernetica";
            pDb.pixelsPerUnit = 360f;
            pDb.sortingOrderBase = 100;
            pDb.defaultAnimation = "idle";

            var pRb = playerGo.AddComponent<Rigidbody2D>();
            pRb.freezeRotation = true;
            pRb.gravityScale = 2.8f;

            var pCol = playerGo.AddComponent<BoxCollider2D>();
            pCol.offset = new Vector2(0f, 0.675f);
            pCol.size = new Vector2(0.36f, 1.35f);
            pCol.sharedMaterial = noFrictionMat;

            playerGo.AddComponent<CyberPlayerController>();

            // 4. Enemies: Androide Branco (coming from both directions)
            CreateEnemy("Enemy_AndroideBranco_Right", new Vector3(3.5f, 0.0f, 0f), -1f, 50, noFrictionMat);
            CreateEnemy("Enemy_AndroideBranco_Left", new Vector3(-8.5f, 0.0f, 0f), 1f, 55, noFrictionMat);

            // 5. Enemy Spawner (disabled autoSpawn by default)
            var spawnerGo = new GameObject("EnemySpawner");
            spawnerGo.AddComponent<EnemySpawner>();

            // 6. Sci-Fi HUD Controller (4-layer bars + damage trail)
            var hudGo = new GameObject("SciFiHUD");
            hudGo.AddComponent<SciFiHUDController>();

            // Save scene & set Build Settings
            string scenesDir = "Assets/Scenes";
            if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);
            string scenePath = "Assets/Scenes/MainPrototype.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            Debug.Log("[CyberPrototype] Scene built successfully with continuous colliders: " + scenePath);
        }

        private static void PrepareTileSprites()
        {
            string tilesFolder = "Assets/Resources/Tilesets";
            if (!Directory.Exists(tilesFolder)) return;

            foreach (string file in Directory.GetFiles(tilesFolder, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || Mathf.Abs(importer.spritePixelsPerUnit - 128f) > 0.1f))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = 128f;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite != null)
                {
                    _tileCache[Path.GetFileNameWithoutExtension(assetPath)] = sprite;
                }
            }
        }

        private static void CreateWallCollider(Transform parent, string name, Vector2 offset, Vector2 size, PhysicsMaterial2D mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var col = go.AddComponent<BoxCollider2D>();
            col.offset = offset;
            col.size = size;
            col.sharedMaterial = mat;
        }

        private static void PlaceContinuousPlatform(Transform parent, int startX, int endX, float y, bool isBridge)
        {
            var platGo = new GameObject($"Platform_{startX}_{endX}");
            platGo.transform.SetParent(parent, false);
            float centerX = (startX + endX) * 0.5f;
            float width = (endX - startX) + 1f;

            for (int x = startX; x <= endX; x++)
            {
                string tile = isBridge
                    ? "bridge_grate"
                    : (x == startX ? "plat_left" : (x == endX ? "plat_right" : "plat_mid"));
                PlaceTile(platGo.transform, tile, new Vector3(x, y, 0f), 12);
            }

            var col = platGo.AddComponent<BoxCollider2D>();
            col.usedByEffector = true;
            col.offset = new Vector2(centerX, y + 0.35f);
            col.size = new Vector2(width, 0.25f);

            var eff = platGo.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 140f;
        }

        private static void PlaceTile(Transform parent, string tileName, Vector3 pos, int sortingOrder)
        {
            if (!_tileCache.TryGetValue(tileName, out var sprite)) return;
            var go = new GameObject(tileName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        private static void CreateEnemy(string name, Vector3 pos, float facingX, int sortingBase, PhysicsMaterial2D mat)
        {
            var enemyGo = new GameObject(name);
            enemyGo.transform.position = pos;
            enemyGo.transform.localScale = new Vector3(facingX, 1f, 1f);
            var eDb = enemyGo.AddComponent<DragonBonesArmaturePlayer>();
            eDb.resourceFolder = "DragonBones/AndroideBranco";
            eDb.characterName = "AndroideBranco";
            eDb.pixelsPerUnit = 360f;
            eDb.sortingOrderBase = sortingBase;
            eDb.defaultAnimation = "idle";

            var eRb = enemyGo.AddComponent<Rigidbody2D>();
            eRb.freezeRotation = true;
            eRb.gravityScale = 2.8f;

            var eCol = enemyGo.AddComponent<BoxCollider2D>();
            eCol.offset = new Vector2(0f, 0.675f);
            eCol.size = new Vector2(0.36f, 1.35f);
            eCol.sharedMaterial = mat;

            enemyGo.AddComponent<AndroidEnemyAI>();
        }
    }
}
