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
            FireDragonBossAI bossDragon = null;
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
                            CreateCoverCrate(interactablesRoot.transform, $"CoverCrate_{x}_{y}", new Vector3(x + 0.5f, y + 0.5f, 0f));
                            break;
                        case '<':
                        case '-':
                        case '>':
                        case '~':
                            // Zona 1 (X=6..9) e Zona 2 (X=19..21) usam MovingPlatform2D em vez de tile estático
                            if ((y == 5 && x >= 6 && x <= 9) || (y == 4 && x >= 19 && x <= 21))
                                break;
                            string platTile = c == '<' ? "plat_left" : (c == '>' ? "plat_right" : (c == '~' ? "bridge_grate" : "plat_mid"));
                            tmPlats.SetTile(cell, GetTile(platTile));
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
                            bossDragon = CreateFireDragonBoss(entitiesRoot.transform, new Vector3(x + 0.5f, y + 2.8f, 0f));
                            break;
                    }
                }
            }

            // 3b. Moving Vertical Platforms & Collectible Items (3 Tactical Zones)
            CreateMovingPlatform(interactablesRoot.transform, "MovingPlatform_Zone1_Elevator", new Vector3(7.5f, 3.2f, 0f), 3, new Vector2(0f, 2.8f), 1.6f);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_Cartucho_Zone1", CollectibleType.Cartridge, new Vector3(7.5f, 6.6f, 0f), 6);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_Chip_Zone1", CollectibleType.DataChip, new Vector3(13.5f, 3.0f, 0f), 1);

            CreateMovingPlatform(interactablesRoot.transform, "MovingPlatform_Zone2_PlasmaPit", new Vector3(20.0f, 3.0f, 0f), 3, new Vector2(0f, 2.2f), 2.0f);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_KitMedico_Zone2", CollectibleType.MedKit, new Vector3(20.0f, 6.0f, 0f), 35);

            CreateMovingPlatform(interactablesRoot.transform, "MovingPlatform_Zone3_Alcove", new Vector3(36.5f, 5.4f, 0f), 2, new Vector2(0f, 1.8f), 1.8f);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_Cartucho_Zone3_A", CollectibleType.Cartridge, new Vector3(35.8f, 7.8f, 0f), 6);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_Cartucho_Zone3_B", CollectibleType.Cartridge, new Vector3(37.2f, 7.8f, 0f), 6);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_Escudo_Zone3", CollectibleType.EnergyShield, new Vector3(44.0f, 3.0f, 0f), 1);
            CollectibleItem.Spawn(interactablesRoot.transform, "Item_NucleoSuprema_Zone3", CollectibleType.UltimateCore, new Vector3(47.5f, 2.8f, 0f), 50);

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

            // 4. Sci-Fi HUD + Mobile Controls
            var hudGo = new GameObject("SciFiHUD");
            var hud = hudGo.AddComponent<SciFiHUDController>();
            hud.bossDragonTarget = bossDragon;

            // 5. Boss Arena Trigger at X = 50
            var arenaTrigger = new GameObject("BossArenaTrigger");
            arenaTrigger.transform.position = new Vector3(50.5f, 4.5f, 0f);
            var trigCol = arenaTrigger.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(1.0f, 8.0f);
            var bossCtrl = arenaTrigger.AddComponent<BossArenaController>();
            bossCtrl.entranceBarrier = bossEntranceBarrier;
            bossCtrl.exitBarrier = bossExitBarrier;
            bossCtrl.bossDragon = bossDragon;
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

        private static void CreateCoverCrate(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            if (_sprites.TryGetValue("crate_tech", out var sp)) sr.sprite = sp;
            sr.sortingOrder = 14;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.96f, 0.96f);

            go.AddComponent<CoverCrate>();
        }

        private static void CreateMovingPlatform(Transform parent, string name, Vector3 pos, int widthTiles, Vector2 moveOffset, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            float startX = -0.5f * (widthTiles - 1);
            for (int i = 0; i < widthTiles; i++)
            {
                var tileGo = new GameObject($"PlatTile_{i}");
                tileGo.transform.SetParent(go.transform, false);
                tileGo.transform.localPosition = new Vector3(startX + i, 0f, 0f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                string tName = i == 0 ? "plat_left" : (i == widthTiles - 1 ? "plat_right" : "plat_mid");
                if (_sprites.TryGetValue(tName, out var sp)) sr.sprite = sp;
                sr.sortingOrder = 13;
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.32f);
            col.size = new Vector2(widthTiles, 0.34f);

            var mp = go.AddComponent<MovingPlatform2D>();
            mp.moveOffset = moveOffset;
            mp.speed = speed;
        }

        private static void CreateCartridgePickup(Transform parent, string name, Vector3 pos, int ammoAmount)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var tex = new Texture2D(18, 22, TextureFormat.RGBA32, false);
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 18; x++)
                {
                    bool border = x <= 1 || x >= 16 || y <= 1 || y >= 20;
                    tex.SetPixel(x, y, border ? new Color(0.15f, 0.1f, 0.25f, 1f) : new Color(0.25f, 0.95f, 1f, 1f));
                }
            tex.Apply();

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 18, 22), new Vector2(0.5f, 0.5f), 40f);
            sr.sortingOrder = 18;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.55f, 0.55f);

            var pickup = go.AddComponent<AmmoCartridgePickup>();
            pickup.ammoAmount = ammoAmount;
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
            go.AddComponent<WeaponAmmoAndTankController>();
            go.AddComponent<PlayerCoverSystem>();
            go.AddComponent<PlayerSwordCombat>();
            return go;
        }

        private static FireDragonBossAI CreateFireDragonBoss(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Boss_DragaoFogo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var db = go.AddComponent<DragonBonesArmaturePlayer>();
            db.resourceFolder = "DragonBones/Dragao_Fogo";
            db.characterName = "Dragao_Fogo";
            db.pixelsPerUnit = 380f;
            db.sortingOrderBase = 70;
            db.defaultAnimation = "idle_pairando";

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 0.2f);
            col.size = new Vector2(2.6f, 2.0f);

            return go.AddComponent<FireDragonBossAI>();
        }

        private static SmartEnemyAI2D CreateEnemy(Transform parent, string name, Vector3 pos, float facingX, int sortingBase, PhysicsMaterial2D mat, bool isBoss)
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

            var ai = go.AddComponent<SmartEnemyAI2D>();
            if (isBoss)
            {
                ai.maxHealth = 300;
                ai.patrolSpeed = 2.8f;
                ai.flankSpeed = 4.5f;
                ai.fireCooldown = 1.2f;
                ai.meleeDamage = 20;
                ai.dropCartridgeOnDeath = false;
            }
            return ai;
        }
    }
}
