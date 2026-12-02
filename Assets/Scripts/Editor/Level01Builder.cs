using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;
using CyberPrototype.DragonBones;
using CyberPrototype.Gameplay;

namespace CyberPrototype.Editor
{
    public static class Level01Builder
    {
        private static readonly string[] MAP_ROWS_TOP_TO_BOTTOM = new[]
        {
            // Y = 09 (Ceiling)
            "#__________________________________________________________________#",
            // Y = 08
            "|.....P....P......P....P....P......P....P...P.....P.....P...P....P.|",
            // Y = 07
            "|.WWW.P.WWW.P.WW..W.P.WWW.P.WW.P.WW.WW.P.WW.P.WW.P..P.WWWW.P.WW.P.WWWW.P.|".Replace(" ", ""),
            // Let's use exact 68-char rows matching Zones 1-4:
            // Actually let's define exact 68-char strings per row below!
        };

        // Exact 68 columns (00..67) for Y = 09 down to Y = 00
        private static readonly string[] LEVEL_GRID = new[]
        {
            // Y = 09
            "#__________________________________________________________________#",
            // Y = 08
            "|.....P....P......P....P....P......P....P...P.....P.....P...P....P.|",
            // Y = 07
            "|.WWW.P.WWWP.WW..WP.WWWP.WW.P.WW.WW.P.WWP.WW.P....P.WWWW.P.WW.P.WWWW.|",
            // Y = 06
            "|.WWW.P.WWWP.WW..WP.WWWP.WW.P.WW.WW.P.WWP.WW.P....P.WWWW.P.WW.P.WWWW.|",
            // Y = 05
            "|.....P<-->P......P....P.<->P......P..E.P...P.....P.<->.P...P.<->P.|",
            // Y = 04
            "|.....P....P..~~~.P....P....P..../====].P...P.B...B.....P...P....B.|",
            // Y = 03
            "|.....P....P......P....P....P.../######\\P...P.B...B.....P...P....B.|",
            // Y = 02
            "|.S..CP....P..E...P....C..E.P.E.........\\TP.E.B...B....CP...C..K.BT|",
            // Y = 01
            "#=================]^^^[==========########=====#===#================#",
            // Y = 00
            "####################################################################",
        };

        private static readonly Dictionary<string, Tile> _tiles = new Dictionary<string, Tile>();
        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        [MenuItem("CyberPrototype/Build Level 01 (Setor 01 - Lab)")]
        public static void BuildLevel01()
        {
            _tiles.Clear();
            _sprites.Clear();
            PrepareTiles();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var noFriction = new PhysicsMaterial2D("LevelNoFriction") { friction = 0f, bounciness = 0f };

            // 1. Camera (Orthographic Size 5.0 = 10 tiles high x ~18 tiles wide)
            var cam = Camera.main;
            CameraFollow2D camFollow = null;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.0f;
                cam.transform.position = new Vector3(9.0f, 4.5f, -10f);
                cam.backgroundColor = new Color(0.05f, 0.06f, 0.11f, 1f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                camFollow = cam.gameObject.AddComponent<CameraFollow2D>();
            }

            // 2. Grid + 5 Tilemaps
            var gridGo = new GameObject("Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            var tmBgWall = CreateTilemap(gridGo.transform, "TM_BG_Wall", 0);
            var tmBgProps = CreateTilemap(gridGo.transform, "TM_BG_Props", 1);
            var tmGround = CreateTilemap(gridGo.transform, "TM_Ground_Solid", 10);
            var tmPlats = CreateTilemap(gridGo.transform, "TM_Platforms_1Way", 12);
            var tmHazards = CreateTilemap(gridGo.transform, "TM_Hazards", 15);

            // Solid Ground CompositeCollider2D
            var gRb = tmGround.gameObject.AddComponent<Rigidbody2D>();
            gRb.bodyType = RigidbodyType2D.Static;
            var gTc = tmGround.gameObject.AddComponent<TilemapCollider2D>();
            var gCc = tmGround.gameObject.AddComponent<CompositeCollider2D>();
            gCc.generationType = CompositeCollider2D.GenerationType.Synchronous;
            gCc.sharedMaterial = noFriction;
            gTc.compositeOperation = Collider2D.CompositeOperation.Merge;

            // One-Way Platforms CompositeCollider2D + PlatformEffector2D
            var pRb = tmPlats.gameObject.AddComponent<Rigidbody2D>();
            pRb.bodyType = RigidbodyType2D.Static;
            var pTc = tmPlats.gameObject.AddComponent<TilemapCollider2D>();
            var pCc = tmPlats.gameObject.AddComponent<CompositeCollider2D>();
            pCc.generationType = CompositeCollider2D.GenerationType.Synchronous;
            pCc.usedByEffector = true;
            pTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var pEff = tmPlats.gameObject.AddComponent<PlatformEffector2D>();
            pEff.useOneWay = true;
            pEff.surfaceArc = 170f;

            // Hazards Trigger Collider
            var hTc = tmHazards.gameObject.AddComponent<TilemapCollider2D>();
            hTc.isTrigger = true;
            tmHazards.gameObject.AddComponent<HazardDamage>();

            // Interactables & Entities containers
            var interactablesRoot = new GameObject("Interactables");
            var entitiesRoot = new GameObject("Entities");

            GameObject zone3Barrier = new GameObject("Barrier_Zone3");
            zone3Barrier.transform.SetParent(interactablesRoot.transform, false);
            GameObject bossEntranceBarrier = new GameObject("Barrier_BossEntrance");
            bossEntranceBarrier.transform.SetParent(interactablesRoot.transform, false);
            GameObject bossExitBarrier = new GameObject("Barrier_BossExit");
            bossExitBarrier.transform.SetParent(interactablesRoot.transform, false);

            GameObject playerGo = null;
            AndroidEnemyAI bossAi = null;
            CheckpointTerminal zone3Checkpoint = null;

            // 3. Parse 68 x 10 Grid
            for (int rowIdx = 0; rowIdx < 10; rowIdx++)
            {
                int y = 9 - rowIdx;
                string line = LEVEL_GRID[rowIdx];
                if (line.Length < 68) line = line.PadRight(68, '.');

                for (int x = 0; x < 68; x++)
                {
                    char c = line[x];
                    var cell = new Vector3Int(x, y, 0);

                    // Background wall everywhere inside arena
                    if (y >= 1 && y <= 8 && x >= 1 && x <= 66)
                    {
                        string bgName = (c == 'W') ? "bg_lab_window" : "bg_wall_panel";
                        tmBgWall.SetTile(cell, GetTile(bgName));
                    }

                    switch (c)
                    {
                        case '#':
                            tmGround.SetTile(cell, GetTile((x + y) % 2 == 0 ? "ground_fill_a" : "ground_fill_b"));
                            break;
                        case '=':
                            tmGround.SetTile(cell, GetTile("ground_top_mid"));
                            break;
                        case '[':
                            tmGround.SetTile(cell, GetTile("ground_top_left"));
                            break;
                        case ']':
                            tmGround.SetTile(cell, GetTile("ground_top_right"));
                            break;
                        case '|':
                            tmGround.SetTile(cell, GetTile(x == 0 ? "wall_left" : "wall_right"));
                            break;
                        case '_':
                            tmGround.SetTile(cell, GetTile("ceiling_mid"));
                            break;
                        case '/':
                            tmGround.SetTile(cell, GetTile("slope_up_45"));
                            break;
                        case '\\':
                            tmGround.SetTile(cell, GetTile("slope_down_45"));
                            break;
                        case 'C':
                            CreatePushableCrate(interactablesRoot.transform, $"PushableCrate_{x}_{y}", new Vector3(x + 0.5f, y + 0.5f, 0f));
                            break;
                        case '<':
                            tmPlats.SetTile(cell, GetTile("plat_left"));
                            break;
                        case '-':
                            tmPlats.SetTile(cell, GetTile("plat_mid"));
                            break;
                        case '>':
                            tmPlats.SetTile(cell, GetTile("plat_right"));
                            break;
                        case '~':
                            tmPlats.SetTile(cell, GetTile("bridge_grate"));
                            break;
                        case '^':
                            tmHazards.SetTile(cell, GetTile("hazard_plasma"));
                            break;
                        case 'P':
                            tmBgProps.SetTile(cell, GetTile("pillar_mid"));
                            break;
                        case 'B':
                            Transform parentBar = x < 48
                                ? zone3Barrier.transform
                                : (x < 55 ? bossEntranceBarrier.transform : bossExitBarrier.transform);
                            CreateBarrierTile(parentBar, new Vector3(x + 0.5f, y + 0.5f, 0f));
                            break;
                        case 'T':
                            var term = CreateTerminal(interactablesRoot.transform, new Vector3(x + 0.5f, y + 0.5f, 0f));
                            if (x < 50) zone3Checkpoint = term;
                            break;
                        case 'S':
                            playerGo = CreatePlayer(entitiesRoot.transform, new Vector3(x + 0.5f, y, 0f), noFriction);
                            break;
                        case 'E':
                            CreateEnemy(entitiesRoot.transform, $"Enemy_{x}_{y}", new Vector3(x + 0.5f, y, 0f), -1f, 50, noFriction, isBoss: false);
                            break;
                        case 'K':
                            bossAi = CreateEnemy(entitiesRoot.transform, "Boss_AndroideElite", new Vector3(x + 0.5f, y, 0f), -1f, 60, noFriction, isBoss: true);
                            break;
                    }
                }
            }

            if (zone3Checkpoint != null) zone3Checkpoint.barrierToDisable = zone3Barrier;

            // Force Tilemaps & CompositeCollider2D to bake collision geometry
            tmGround.RefreshAllTiles();
            tmPlats.RefreshAllTiles();
            tmHazards.RefreshAllTiles();
            gTc.ProcessTilemapChanges();
            pTc.ProcessTilemapChanges();
            hTc.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
            gCc.GenerateGeometry();
            pCc.GenerateGeometry();
            Debug.Log($"[CyberPrototype] Ground paths={gCc.pathCount}, Plat paths={pCc.pathCount}");

            if (camFollow != null && playerGo != null)
                camFollow.target = playerGo.transform;

            // 4. Sci-Fi HUD
            var hudGo = new GameObject("SciFiHUD");
            var hud = hudGo.AddComponent<SciFiHUDController>();
            hud.bossTarget = bossAi;

            // 5. Boss Arena Trigger at X = 50
            var arenaTrigger = new GameObject("BossArenaTrigger");
            arenaTrigger.transform.position = new Vector3(50.5f, 4.5f, 0f);
            var trigCol = arenaTrigger.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(1.0f, 8.0f);
            var bossCtrl = arenaTrigger.AddComponent<BossArenaController>();
            bossCtrl.entranceBarrier = bossEntranceBarrier;
            bossCtrl.exitBarrier = bossExitBarrier;
            bossCtrl.bossEnemy = bossAi;
            bossCtrl.bossHudPanel = hud.BossHudPanel;
            bossCtrl.cameraFollow = camFollow;

            // 6. Save Tile assets & Level_01_Lab.unity & set Build Settings
            AssetDatabase.SaveAssets();
            string scenesDir = "Assets/Scenes";
            if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);
            string scenePath = "Assets/Scenes/Level_01_Lab.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            Debug.Log("[CyberPrototype] Level 01 (68x10) built successfully: " + scenePath);
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            return tm;
        }

        private static Tile GetTile(string name)
        {
            return _tiles.TryGetValue(name, out var t) ? t : null;
        }

        private static void PrepareTiles()
        {
            string tilesFolder = "Assets/Resources/Tilesets";
            if (!Directory.Exists(tilesFolder)) return;

            foreach (string file in Directory.GetFiles(tilesFolder, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                string name = Path.GetFileNameWithoutExtension(assetPath);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    bool changed = false;
                    if (importer.textureType != TextureImporterType.Sprite || Mathf.Abs(importer.spritePixelsPerUnit - 128f) > 0.1f)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spritePixelsPerUnit = 128f;
                        importer.filterMode = FilterMode.Bilinear;
                        changed = true;
                    }
                    if (changed) importer.SaveAndReimport();

                    if (name == "slope_up_45" || name == "slope_down_45")
                    {
                        SetupSlopePhysicsShape(importer, name == "slope_up_45");
                    }
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite != null)
                {
                    _sprites[name] = sprite;
                    if (!Directory.Exists("Assets/Tiles")) Directory.CreateDirectory("Assets/Tiles");
                    string tilePath = $"Assets/Tiles/{name}.asset";
                    var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                    bool isSlope = (name == "slope_up_45" || name == "slope_down_45");
                    var colType = isSlope ? Tile.ColliderType.Sprite : Tile.ColliderType.Grid;
                    if (tile == null)
                    {
                        tile = ScriptableObject.CreateInstance<Tile>();
                        tile.sprite = sprite;
                        tile.colliderType = colType;
                        AssetDatabase.CreateAsset(tile, tilePath);
                    }
                    else
                    {
                        tile.sprite = sprite;
                        tile.colliderType = colType;
                        EditorUtility.SetDirty(tile);
                    }
                    _tiles[name] = tile;
                }
            }
        }

        private static void SetupSlopePhysicsShape(TextureImporter importer, bool up)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            var physicsOutline = dataProvider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            var rects = dataProvider.GetSpriteRects();
            if (physicsOutline != null && rects != null && rects.Length > 0)
            {
                var tri = up
                    ? new Vector2[] { new Vector2(-64, -64), new Vector2(64, -64), new Vector2(64, 64) }
                    : new Vector2[] { new Vector2(-64, -64), new Vector2(64, -64), new Vector2(-64, 64) };
                physicsOutline.SetOutlines(rects[0].spriteID, new List<Vector2[]> { tri });
                dataProvider.Apply();
                importer.SaveAndReimport();
            }
        }

        private static void CreatePushableCrate(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("crate_tech", out var sp)) sr.sprite = sp;
            sr.sortingOrder = 14;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 2.0f;
            rb.linearDamping = 6.0f;
            rb.gravityScale = 2.8f;
            rb.freezeRotation = true;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.96f, 0.96f);
            col.sharedMaterial = new PhysicsMaterial2D("CrateSlide") { friction = 0.25f, bounciness = 0f };
        }

        private static void CreateBarrierTile(Transform parent, Vector3 pos)
        {
            var go = new GameObject("energy_barrier");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("energy_barrier", out var sp)) sr.sprite = sp;
            sr.sortingOrder = 16;
            go.AddComponent<BoxCollider2D>();
        }

        private static CheckpointTerminal CreateTerminal(Transform parent, Vector3 pos)
        {
            var go = new GameObject("terminal_holo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("terminal_holo", out var sp)) sr.sprite = sp;
            sr.sortingOrder = 14;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            return go.AddComponent<CheckpointTerminal>();
        }

        private static GameObject CreatePlayer(Transform parent, Vector3 pos, PhysicsMaterial2D mat)
        {
            var go = new GameObject("Player_PersonagemCibernetica");
            go.tag = "Player";
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var db = go.AddComponent<DragonBonesArmaturePlayer>();
            db.resourceFolder = "DragonBones/PersonagemCibernetica";
            db.characterName = "PersonagemCibernetica";
            db.pixelsPerUnit = 240f;
            db.sortingOrderBase = 100;
            db.defaultAnimation = "idle";

            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.8f;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.95f);
            col.size = new Vector2(0.48f, 1.9f);
            col.sharedMaterial = mat;

            go.AddComponent<CyberPlayerController>();
            return go;
        }

        private static AndroidEnemyAI CreateEnemy(Transform parent, string name, Vector3 pos, float facingX, int sortingBase, PhysicsMaterial2D mat, bool isBoss)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            float scale = isBoss ? 1.2f : 1.0f;
            go.transform.localScale = new Vector3(facingX * scale, scale, 1f);

            var db = go.AddComponent<DragonBonesArmaturePlayer>();
            db.resourceFolder = "DragonBones/AndroideBranco";
            db.characterName = "AndroideBranco";
            db.pixelsPerUnit = 240f;
            db.sortingOrderBase = sortingBase;
            db.defaultAnimation = "idle";

            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.8f;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.95f);
            col.size = new Vector2(0.48f, 1.9f);
            col.sharedMaterial = mat;

            var ai = go.AddComponent<AndroidEnemyAI>();
            if (isBoss)
            {
                ai.maxHp = 300;
                ai.walkSpeed = 3.2f;
                ai.runSpeed = 6.2f;
                ai.attackCooldown = 0.9f;
                ai.attackDamage = 20;
            }
            return ai;
        }
    }
}
