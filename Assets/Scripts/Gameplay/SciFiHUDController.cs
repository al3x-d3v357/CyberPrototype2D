using UnityEngine;
using UnityEngine.UI;

namespace CyberPrototype.Gameplay
{
    public class SciFiHUDController : MonoBehaviour
    {
        public SmartEnemyAI2D bossTarget;
        public FireDragonBossAI bossDragonTarget;
        public GameObject BossHudPanel { get; private set; }

        private CyberPlayerController _player;
        private WeaponAmmoAndTankController _weapon;

        private Image _playerHpFill;
        private Image _playerHpDamage;
        private float _playerDmgTimer;

        private Image _playerAmmoFill;

        private Image _bossHpFill;
        private Image _bossHpDamage;
        private float _bossDmgTimer;
        private float _lastBossRatio = 1f;

        private void Awake()
        {
            BuildHUDCanvas();
        }

        private void Start()
        {
            _player = FindFirstObjectByType<CyberPlayerController>();
            if (_player != null) _weapon = _player.GetComponent<WeaponAmmoAndTankController>();
        }

        private void BuildHUDCanvas()
        {
            var canvasGo = new GameObject("SciFiHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // --- PLAYER HUD (Top-Left) ---
            CreateUIImage(canvasGo.transform, "PlayerPortrait", "player_portrait",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -88f), new Vector2(112f, 112f));

            CreateBarStack(canvasGo.transform, "PlayerHP", "player_hp",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(336f, -66f), new Vector2(360f, 44f),
                Image.OriginHorizontal.Left, out _playerHpFill, out _playerHpDamage);

            CreateAmmoBar(canvasGo.transform, "PlayerAmmo", "player_ammo",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(296f, -108f), new Vector2(280f, 24f),
                out _playerAmmoFill);

            // --- TARGET / BOSS HUD (Top-Right) ---
            var bossPanel = new GameObject("BossHudPanel");
            bossPanel.transform.SetParent(canvasGo.transform, false);
            var bpRt = bossPanel.AddComponent<RectTransform>();
            bpRt.anchorMin = Vector2.zero;
            bpRt.anchorMax = Vector2.one;
            bpRt.offsetMin = Vector2.zero;
            bpRt.offsetMax = Vector2.zero;
            BossHudPanel = bossPanel;

            CreateUIImage(bossPanel.transform, "BossPortrait", "boss_portrait",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-82f, -82f), new Vector2(100f, 100f));

            CreateBarStack(bossPanel.transform, "BossHP", "boss_hp",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-326f, -66f), new Vector2(360f, 44f),
                Image.OriginHorizontal.Right, out _bossHpFill, out _bossHpDamage);

            // Mobile Touch Controls Hub
            canvasGo.AddComponent<MobileInputBridge>();
        }

        private void Update()
        {
            if (_player != null)
            {
                float hpRatio = Mathf.Clamp01((float)_player.CurrentHp / Mathf.Max(1, _player.maxHp));
                UpdateBarWithTrail(_playerHpFill, _playerHpDamage, hpRatio, ref _playerDmgTimer);

                float ammoRatio = _weapon != null
                    ? Mathf.Clamp01((float)_weapon.currentAmmo / Mathf.Max(1, _weapon.maxAmmo))
                    : 1f;
                if (_playerAmmoFill != null) _playerAmmoFill.fillAmount = ammoRatio;
            }

            float bossRatio = 0f;
            if (bossDragonTarget != null && !bossDragonTarget.IsDead)
            {
                bossRatio = Mathf.Clamp01((float)bossDragonTarget.CurrentHealth / Mathf.Max(1, bossDragonTarget.maxHealth));
            }
            else
            {
                // Track explicit bossTarget or closest alive enemy for top-right target bar
                SmartEnemyAI2D target = bossTarget;
                if (target == null)
                {
                    var enemies = FindObjectsByType<SmartEnemyAI2D>(FindObjectsSortMode.None);
                    float bestDist = float.MaxValue;
                    foreach (var e in enemies)
                    {
                        if (e.IsDead) continue;
                        float d = _player != null ? Mathf.Abs(e.transform.position.x - _player.transform.position.x) : 0f;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            target = e;
                        }
                    }
                }
                bossRatio = target != null ? Mathf.Clamp01((float)target.CurrentHp / Mathf.Max(1, target.maxHealth)) : 0f;
            }
            if (bossRatio > _lastBossRatio + 0.05f && _bossHpDamage != null)
                _bossHpDamage.fillAmount = bossRatio; // new target
            _lastBossRatio = bossRatio;

            UpdateBarWithTrail(_bossHpFill, _bossHpDamage, bossRatio, ref _bossDmgTimer);
        }

        private static void UpdateBarWithTrail(Image fill, Image trail, float targetRatio, ref float delayTimer)
        {
            if (fill == null || trail == null) return;
            if (targetRatio < fill.fillAmount - 0.001f)
            {
                delayTimer = 0.18f;
            }
            fill.fillAmount = targetRatio;

            if (trail.fillAmount > targetRatio)
            {
                if (delayTimer > 0f)
                {
                    delayTimer -= Time.deltaTime;
                }
                else
                {
                    trail.fillAmount = Mathf.MoveTowards(trail.fillAmount, targetRatio, Time.deltaTime * 0.9f);
                }
            }
            else
            {
                trail.fillAmount = targetRatio;
            }
        }

        private static Sprite LoadHUDSprite(string name)
        {
            var tex = Resources.Load<Texture2D>($"UI/HUD/{name}");
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Image CreateUIImage(Transform parent, string goName, string spriteName,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = LoadHUDSprite(spriteName);
            img.raycastTarget = false;
            return img;
        }

        private static void CreateBarStack(Transform parent, string baseName, string prefix,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size,
            Image.OriginHorizontal origin, out Image fillImg, out Image dmgImg)
        {
            var root = new GameObject(baseName);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            CreateStretchedLayer(root.transform, "BG", $"{prefix}_bg", false, origin);
            dmgImg = CreateStretchedLayer(root.transform, "DamageTrail", $"{prefix}_damage", true, origin);
            fillImg = CreateStretchedLayer(root.transform, "Fill", $"{prefix}_fill", true, origin);
            CreateStretchedLayer(root.transform, "Frame", $"{prefix}_frame", false, origin);
        }

        private static void CreateAmmoBar(Transform parent, string baseName, string prefix,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size,
            out Image fillImg)
        {
            var root = new GameObject(baseName);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            CreateStretchedLayer(root.transform, "BG", $"{prefix}_bg", false, Image.OriginHorizontal.Left);
            fillImg = CreateStretchedLayer(root.transform, "Fill", $"{prefix}_fill", true, Image.OriginHorizontal.Left);
            CreateStretchedLayer(root.transform, "Frame", $"{prefix}_frame", false, Image.OriginHorizontal.Left);
        }

        private static Image CreateStretchedLayer(Transform parent, string name, string spriteName,
            bool filled, Image.OriginHorizontal origin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.sprite = LoadHUDSprite(spriteName);
            img.raycastTarget = false;
            if (filled)
            {
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Horizontal;
                img.fillOrigin = (int)origin;
                img.fillAmount = 1f;
            }
            return img;
        }
    }
}
