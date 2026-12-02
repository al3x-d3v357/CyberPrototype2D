using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(DragonBonesArmaturePlayer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class CyberPlayerController : MonoBehaviour
    {
        [Header("Movement & Analog Blending")]
        public float walkSpeed = 4.5f;
        public float runSpeed = 7.5f;
        public float jumpForce = 12.8f;
        public float deadzone = 0.12f;
        public float runBlendThreshold = 0.65f;

        [Header("Combat & Health")]
        public int maxHp = 100;
        public int maxAmmo = 20;
        public Vector2 muzzleFallbackOffset = new Vector2(0.95f, 1.3f);
        public float meleeRange = 1.4f;
        public int meleeDamage = 35;

        public int CurrentHp { get; private set; }
        public int CurrentAmmo { get; private set; }
        public bool IsDead { get; private set; }
        public float AnalogMagnitude { get; private set; }
        public float WalkRunBlend { get; private set; }
        public bool IsGrounded { get; private set; }
        public string CurrentAnim => _player != null ? _player.CurrentAnimation : "";

        private DragonBonesArmaturePlayer _player;
        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private WeaponAmmoAndTankController _weapon;
        private PlayerCoverSystem _cover;
        private Sprite _boltSprite;
        private bool _isActionLocked;
        private float _facing = 1f;
        private Vector3 _spawnPos;
        private bool _hasEnergyShield;
        private int _ultimateCharge;

        private void Awake()
        {
            _player = GetComponent<DragonBonesArmaturePlayer>();
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _weapon = GetComponent<WeaponAmmoAndTankController>();
            _cover = GetComponent<PlayerCoverSystem>();
            _boltSprite = CreateBoltSprite();
            CurrentHp = maxHp;
            CurrentAmmo = maxAmmo;
            _spawnPos = transform.position;
        }

        private void Start()
        {
            _player.OnAnimationComplete += HandleAnimComplete;
            _player.Play("idle");
            AttachWeaponTankVisual();
        }

        private void AttachWeaponTankVisual()
        {
            if (_weapon == null || _weapon.weaponTankFill != null) return;
            var rifleBone = _player.GetBoneTransform("rifle");
            if (rifleBone == null) return;

            var tex = new Texture2D(12, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 12; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();

            var tankRoot = new GameObject("RifleTankContainer");
            tankRoot.transform.SetParent(rifleBone, false);
            tankRoot.transform.localPosition = new Vector3(0.18f, -0.04f, 0f);

            var fillGo = new GameObject("RifleTankFill");
            fillGo.transform.SetParent(tankRoot.transform, false);
            var sr = fillGo.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 12, 24), new Vector2(0.5f, 0f), 120f);
            sr.sortingOrder = 145;

            _weapon.weaponTankFill = fillGo.transform;
            _weapon.weaponTankRenderer = sr;
            _weapon.shrinkAxis = WeaponAmmoAndTankController.ShrinkAxis.ScaleY;
        }

        private void HandleAnimComplete(string anim)
        {
            if (anim == "death")
            {
                StartCoroutine(RespawnAfterDelay());
                return;
            }
            if (anim == "attack_shoot" || anim == "attack_burst" || anim == "attack_melee" || anim == "reload" || anim == "hit")
            {
                _isActionLocked = false;
            }
        }

        public bool Heal(int amount)
        {
            if (IsDead || CurrentHp >= maxHp) return false;
            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
            return true;
        }

        public void GrantEnergyShield() => _hasEnergyShield = true;

        public void GrantUltimateCharge(int amount) => _ultimateCharge = Mathf.Min(100, _ultimateCharge + amount);

        public void TakeHit(int dmg, float attackerX = float.NaN)
        {
            if (IsDead) return;
            if (_hasEnergyShield)
            {
                _hasEnergyShield = false;
                return;
            }
            if (!float.IsNaN(attackerX) && _cover != null && _cover.TryBlockIncomingDamage(dmg, attackerX))
            {
                return;
            }

            CurrentHp = Mathf.Max(0, CurrentHp - dmg);
            _isActionLocked = true;
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

            if (CurrentHp == 0)
            {
                IsDead = true;
                if (_col != null) _col.enabled = false;
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _player.Play("death", true);
            }
            else
            {
                _player.Play("hit", true);
            }
        }

        public void SetCheckpoint(Vector3 pos)
        {
            _spawnPos = pos;
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(2.5f);
            IsDead = false;
            _isActionLocked = false;
            CurrentHp = maxHp;
            transform.position = _spawnPos;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            if (_col != null) _col.enabled = true;
            _player.Play("idle", true);
        }

        private void Update()
        {
            if (IsDead) return;

            if (_cover != null && _cover.IsInCover)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _player.Play("idle");
                return;
            }

            ReadInputs(
                out float moveX,
                out bool holdRun,
                out bool pressShoot,
                out bool pressJump,
                out bool pressBurst
            );

            var hits = Physics2D.RaycastAll(transform.position + new Vector3(0f, 0.1f, 0f), Vector2.down, 0.25f);
            IsGrounded = false;
            foreach (var h in hits)
            {
                if (h.collider != null && h.collider.gameObject != gameObject && !h.collider.isTrigger)
                {
                    IsGrounded = true;
                    break;
                }
            }

            // Actions (Xbox B = Shoot, Y = Jump, RB = Burst; Reload only via AmmoCartridgePickup; Sword via PlayerSwordCombat)
            if (!_isActionLocked)
            {
                if (pressShoot && (_weapon != null ? _weapon.TryConsumeAmmo(1) : CurrentAmmo > 0))
                {
                    _isActionLocked = true;
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                    CurrentAmmo = _weapon != null ? _weapon.currentAmmo : Mathf.Max(0, CurrentAmmo - 1);
                    _player.Play("attack_shoot", true);
                    SpawnProjectile();
                    return;
                }
                if (pressBurst && (_weapon != null ? _weapon.TryConsumeAmmo(3) : CurrentAmmo > 0))
                {
                    _isActionLocked = true;
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                    CurrentAmmo = _weapon != null ? _weapon.currentAmmo : Mathf.Max(0, CurrentAmmo - 3);
                    _player.Play("attack_burst", true);
                    StartCoroutine(FireBurstRoutine());
                    return;
                }
                if (pressJump && IsGrounded)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                    _player.Play("jump", true);
                }
            }

            if (_isActionLocked) return;

            float absX = Mathf.Abs(moveX);
            AnalogMagnitude = absX;

            if (absX >= deadzone)
            {
                _facing = moveX >= 0f ? 1f : -1f;
                var s = transform.localScale;
                s.x = Mathf.Abs(s.x) * _facing;
                transform.localScale = s;

                // Blend smoothly between walk and run based on left analog stick pressure,
                // or force run (1.0) when Xbox A / Shift is held.
                float blend = holdRun ? 1f : Mathf.InverseLerp(0.42f, runBlendThreshold, absX);
                WalkRunBlend = blend;

                float speed = Mathf.Lerp(walkSpeed, runSpeed, blend) * Mathf.Clamp01(absX);
                if (holdRun) speed = runSpeed;
                _rb.linearVelocity = new Vector2(_facing * speed, _rb.linearVelocity.y);

                if (IsGrounded)
                {
                    _player.playbackSpeed = Mathf.Lerp(0.75f, 1.15f, absX);
                    _player.PlayBlended("walk", "run", blend);
                }
            }
            else
            {
                WalkRunBlend = 0f;
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (IsGrounded && !_player.IsPlayingOneShot)
                {
                    _player.playbackSpeed = 1f;
                    _player.Play("idle");
                }
            }
        }

        private void ReadInputs(
            out float moveX,
            out bool holdRun,
            out bool pressShoot,
            out bool pressJump,
            out bool pressBurst)
        {
            moveX = 0f;
            holdRun = false;
            pressShoot = false;
            pressJump = false;
            pressBurst = false;

            var pad = Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.x.ReadValue();
                float dpadX = pad.dpad.x.ReadValue();
                if (Mathf.Abs(stickX) >= deadzone) moveX = stickX;
                else if (Mathf.Abs(dpadX) >= deadzone) moveX = dpadX;

                // Xbox Mapping:
                // A (buttonSouth) = Sword Combo (via PlayerSwordCombat)
                // B (buttonEast)  = Shoot Projectile
                // Y (buttonNorth) = Jump
                // RB              = Burst
                // LB              = Run
                if (pad.buttonEast.wasPressedThisFrame) pressShoot = true;
                if (pad.buttonNorth.wasPressedThisFrame) pressJump = true;
                if (pad.rightShoulder.wasPressedThisFrame) pressBurst = true;
                if (pad.leftShoulder.isPressed) holdRun = true;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                float kx = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kx -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kx += 1f;
                if (Mathf.Abs(kx) > Mathf.Abs(moveX)) moveX = kx;

                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) holdRun = true;
                if (kb.jKey.wasPressedThisFrame) pressShoot = true;
                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) pressJump = true;
                if (kb.kKey.wasPressedThisFrame) pressBurst = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                pressShoot = true;

            if (Mathf.Abs(MobileInputBridge.MoveX) > Mathf.Abs(moveX))
                moveX = MobileInputBridge.MoveX;
            if (MobileInputBridge.ShootDown) pressShoot = true;
            if (MobileInputBridge.JumpDown) pressJump = true;
            if (MobileInputBridge.DashDown) holdRun = true;
        }

        private void PerformMeleeHit()
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(_facing * (meleeRange * 0.65f), 0.65f);
            var cols = Physics2D.OverlapCircleAll(hitCenter, meleeRange * 0.6f);
            foreach (var c in cols)
            {
                var enemy = c.GetComponentInParent<AndroidEnemyAI>();
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeHit(meleeDamage);
                }
            }
        }

        private IEnumerator FireBurstRoutine()
        {
            yield return new WaitForSeconds(0.05f);
            SpawnProjectile();
            yield return new WaitForSeconds(0.16f);
            SpawnProjectile();
            yield return new WaitForSeconds(0.16f);
            SpawnProjectile();
        }

        private void SpawnProjectile()
        {
            var muzzleTf = _player != null ? _player.GetBoneTransform("muzzle_flash") : null;
            Vector3 spawnPos = muzzleTf != null
                ? muzzleTf.position
                : transform.position + new Vector3(muzzleFallbackOffset.x * _facing, muzzleFallbackOffset.y, 0f);
            spawnPos.z = 0f;

            var go = new GameObject("PlasmaBolt");
            go.transform.position = spawnPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _boltSprite;
            sr.sortingOrder = 150;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.25f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var proj = go.AddComponent<PlasmaProjectile>();
            proj.Launch(_facing);
        }

        private static Sprite CreateBoltSprite()
        {
            var tex = new Texture2D(32, 12, TextureFormat.RGBA32, false);
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 16f) / 16f;
                    float dy = (y - 6f) / 6f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = d < 0.45f ? Color.white : (d < 0.95f ? new Color(1f, 0.2f, 0.72f, 1f - d) : Color.clear);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 12), new Vector2(0.5f, 0.5f), 40f);
        }
    }
}
