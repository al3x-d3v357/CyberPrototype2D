using UnityEngine;
using UnityEngine.InputSystem;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    public class PlayerSwordCombat : MonoBehaviour
    {
        [Header("Combate de Espada")]
        public Vector2 slashBoxSize = new Vector2(1.8f, 1.3f);
        public int[] comboDamages = { 20, 25, 40 };
        public float attackCooldown = 0.28f;
        public float comboResetTime = 0.75f;
        public float knockbackForce = 6.5f;
        public bool canDeflectProjectiles = true;

        private int _comboStep;
        private float _nextAttackTime;
        private float _comboExpireTime;
        private PlayerCoverSystem _cover;
        private DragonBonesArmaturePlayer _armature;
        private Sprite _slashSprite;

        private void Awake()
        {
            _cover = GetComponent<PlayerCoverSystem>();
            _armature = GetComponent<DragonBonesArmaturePlayer>();
            _slashSprite = CreateSlashSprite();
        }

        private void Update()
        {
            if (Time.time > _comboExpireTime) _comboStep = 0;

            bool pressed = false;
            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame))
                pressed = true;

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                pressed = true;

            var pad = Gamepad.current;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame)
                pressed = true;
            if (MobileInputBridge.SwordDown) pressed = true;

            if (pressed && Time.time >= _nextAttackTime && (_cover == null || !_cover.IsInCover))
            {
                PerformSlash();
            }
        }

        private void PerformSlash()
        {
            int damage = comboDamages[Mathf.Clamp(_comboStep, 0, comboDamages.Length - 1)];
            float facing = transform.localScale.x >= 0f ? 1f : -1f;
            Vector2 center = (Vector2)transform.position + new Vector2(facing * 0.95f, 0.95f);

            if (_armature != null) _armature.Play("attack_melee", true);

            // 1. Dano em todos os inimigos dentro do arco de corte
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, slashBoxSize, 0f);
            foreach (var col in hits)
            {
                var smart = col.GetComponentInParent<SmartEnemyAI2D>();
                if (smart != null && !smart.IsDead)
                {
                    smart.TakeDamage(damage);
                    if (col.attachedRigidbody != null)
                        col.attachedRigidbody.AddForce(new Vector2(facing * knockbackForce, 2.2f), ForceMode2D.Impulse);
                    continue;
                }

                var legacy = col.GetComponentInParent<AndroidEnemyAI>();
                if (legacy != null && !legacy.IsDead)
                {
                    legacy.TakeHit(damage);
                    if (col.attachedRigidbody != null)
                        col.attachedRigidbody.AddForce(new Vector2(facing * knockbackForce, 2.2f), ForceMode2D.Impulse);
                    continue;
                }

                // 2. Deflexão de projéteis inimigos e orbes do Dragão
                if (canDeflectProjectiles)
                {
                    var enemyProj = col.GetComponent<EnemyProjectile>();
                    if (enemyProj != null) enemyProj.Deflect(facing);

                    var dragonOrb = col.GetComponent<DragonOrbProjectile>();
                    if (dragonOrb != null) dragonOrb.Deflect(facing);
                }
            }

            // 3. VFX de corte
            SpawnSlashVfx(center, facing, _comboStep == 1 ? -1f : 1f);

            _comboStep = (_comboStep + 1) % comboDamages.Length;
            _nextAttackTime = Time.time + attackCooldown;
            _comboExpireTime = Time.time + comboResetTime;
        }

        private void SpawnSlashVfx(Vector2 center, float facing, float flipY)
        {
            var go = new GameObject("SwordSlashVFX");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(facing * 1.4f, flipY * 1.1f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _slashSprite;
            sr.sortingOrder = 160;
            Destroy(go, 0.16f);
        }

        private static Sprite CreateSlashSprite()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float u = (x - 8f) / 22f;
                    float v = (y - 16f) / 14f;
                    float arc = Mathf.Abs(u - (1f - v * v));
                    Color c = (u > 0f && arc < 0.28f)
                        ? new Color(1f, 0.35f, 0.85f, Mathf.Clamp01(1f - arc * 3.2f))
                        : Color.clear;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 28f);
        }
    }
}
