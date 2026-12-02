using System;
using System.Collections;
using UnityEngine;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(DragonBonesArmaturePlayer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class SmartEnemyAI2D : MonoBehaviour
    {
        private enum State { Patrol, Telegraph, ShootBurst, AdvanceFlank, Melee, Staggered, Dead }

        [Header("Atributos")]
        public int maxHealth = 70;
        public float patrolSpeed = 2.0f;
        public float flankSpeed = 3.4f;
        public float detectionRange = 9.0f;
        public float meleeRange = 1.35f;
        public float maxVerticalAttackRange = 0.95f;

        [Header("Combate")]
        public float telegraphDuration = 0.4f;
        public int burstCount = 3;
        public float burstInterval = 0.16f;
        public float fireCooldown = 1.8f;
        public float projectileSpeed = 9.5f;
        public int meleeDamage = 15;
        public int ammoDropAmount = 6;
        public bool dropCartridgeOnDeath = true;

        public int CurrentHp => _health;
        public bool IsDead => _state == State.Dead;
        public string CurrentAnim => _armature != null ? _armature.CurrentAnimation : "";
        public event Action OnDeath;

        private DragonBonesArmaturePlayer _armature;
        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private Transform _player;
        private PlayerCoverSystem _playerCover;
        private GameObject _alertIcon;
        private Sprite _bulletSprite;
        private Sprite _cartridgeSprite;

        private State _state = State.Patrol;
        private int _health;
        private int _facing = -1;
        private float _cooldownTimer;

        private void Awake()
        {
            _armature = GetComponent<DragonBonesArmaturePlayer>();
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _health = maxHealth;
            _facing = transform.localScale.x >= 0f ? 1 : -1;
            _bulletSprite = CreateBulletSprite();
            _cartridgeSprite = CreateCartridgeSprite();
            CreateTelegraphAlert();
        }

        private void Start()
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                _player = p.transform;
                _playerCover = p.GetComponent<PlayerCoverSystem>();
            }
            _armature.Play("idle");
        }

        private void Update()
        {
            if (_state == State.Dead || _state == State.Staggered || _state == State.Telegraph || _state == State.ShootBurst || _state == State.Melee)
                return;

            _cooldownTimer -= Time.deltaTime;

            if (_player == null)
            {
                Patrol();
                return;
            }

            float dist = Vector2.Distance(transform.position, _player.position);
            if (dist > detectionRange)
            {
                _state = State.Patrol;
                Patrol();
                return;
            }

            FaceTarget(_player.position.x);
            float dy = Mathf.Abs(_player.position.y - transform.position.y);

            if (dist <= meleeRange && dy <= maxVerticalAttackRange && _cooldownTimer <= 0f)
            {
                StartCoroutine(MeleeRoutine());
            }
            else if (_playerCover != null && _playerCover.IsInCover && dist > meleeRange + 0.4f)
            {
                _state = State.AdvanceFlank;
                MoveSafe(flankSpeed);
                if (_cooldownTimer <= 0f && dy <= 2.2f) StartCoroutine(TelegraphAndShootRoutine());
            }
            else if (_cooldownTimer <= 0f && dy <= 2.8f)
            {
                StartCoroutine(TelegraphAndShootRoutine());
            }
            else
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _armature.Play("idle");
            }
        }

        private void Patrol()
        {
            if (!HasGroundAhead()) Flip();
            _rb.linearVelocity = new Vector2(_facing * patrolSpeed, _rb.linearVelocity.y);
            _armature.Play("walk");
        }

        private void MoveSafe(float speed)
        {
            if (!HasGroundAhead())
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _armature.Play("idle");
                return;
            }
            _rb.linearVelocity = new Vector2(_facing * speed, _rb.linearVelocity.y);
            _armature.Play("run");
        }

        private bool HasGroundAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(_facing * 0.55f, 0.3f);
            var hits = Physics2D.RaycastAll(origin, Vector2.down, 1.1f);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.gameObject == gameObject) continue;
                if (h.collider.isTrigger) continue; // Não considera fosso de hazard como chão seguro
                return true;
            }
            return false;
        }

        private IEnumerator TelegraphAndShootRoutine()
        {
            _state = State.Telegraph;
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _armature.Play("idle");
            if (_alertIcon != null) _alertIcon.SetActive(true);

            yield return new WaitForSeconds(telegraphDuration);

            if (_alertIcon != null) _alertIcon.SetActive(false);
            if (_state == State.Dead) yield break;

            _state = State.ShootBurst;
            for (int i = 0; i < burstCount; i++)
            {
                if (_state == State.Dead) yield break;
                _armature.Play("attack_punch", true);
                SpawnEnemyBullet();
                yield return new WaitForSeconds(burstInterval);
            }

            _cooldownTimer = fireCooldown;
            _state = State.Patrol;
        }

        private IEnumerator MeleeRoutine()
        {
            _state = State.Melee;
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _armature.Play(UnityEngine.Random.value > 0.5f ? "attack_kick" : "attack_punch", true);
            yield return new WaitForSeconds(0.2f);

            if (_state != State.Dead && _player != null
                && Vector2.Distance(transform.position, _player.position) <= meleeRange + 0.35f
                && Mathf.Abs(_player.position.y - transform.position.y) <= maxVerticalAttackRange)
            {
                var pc = _player.GetComponent<CyberPlayerController>();
                if (pc != null) pc.TakeHit(meleeDamage, transform.position.x);
            }

            _cooldownTimer = 1.1f;
            if (_state != State.Dead) _state = State.Patrol;
        }

        public void TakeDamage(int damage)
        {
            if (_state == State.Dead) return;
            _health = Mathf.Max(0, _health - damage);

            if (_health == 0)
            {
                _state = State.Dead;
                StopAllCoroutines();
                if (_alertIcon != null) _alertIcon.SetActive(false);
                if (_col != null) _col.enabled = false;
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.linearVelocity = Vector2.zero;
                _armature.Play("death", true);

                if (dropCartridgeOnDeath) SpawnAmmoDrop();
                OnDeath?.Invoke();
                return;
            }

            StopAllCoroutines();
            if (_alertIcon != null) _alertIcon.SetActive(false);
            _armature.Play("hit", true);
            StartCoroutine(StaggerRoutine());
        }

        private IEnumerator StaggerRoutine()
        {
            _state = State.Staggered;
            yield return new WaitForSeconds(0.22f);
            if (_state != State.Dead) _state = State.Patrol;
        }

        private void SpawnEnemyBullet()
        {
            var go = new GameObject("EnemyPlasmaBolt");
            go.transform.position = transform.position + new Vector3(_facing * 0.65f, 1.15f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _bulletSprite;
            sr.sortingOrder = 155;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.16f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var proj = go.AddComponent<EnemyProjectile>();
            proj.speed = projectileSpeed;
            proj.Launch(_facing, transform.position.x);
        }

        private void SpawnAmmoDrop()
        {
            var go = new GameObject("AmmoCartridgeDrop");
            go.transform.position = transform.position + new Vector3(0f, 0.55f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _cartridgeSprite;
            sr.sortingOrder = 18;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.5f, 0.5f);

            var pickup = go.AddComponent<AmmoCartridgePickup>();
            pickup.ammoAmount = ammoDropAmount;
        }

        private void FaceTarget(float targetX)
        {
            int dir = targetX >= transform.position.x ? 1 : -1;
            if (dir != _facing) Flip();
        }

        private void Flip()
        {
            _facing *= -1;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * _facing;
            transform.localScale = s;
        }

        private void CreateTelegraphAlert()
        {
            _alertIcon = new GameObject("TelegraphAlert");
            _alertIcon.transform.SetParent(transform, false);
            _alertIcon.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            var sr = _alertIcon.AddComponent<SpriteRenderer>();
            var tex = new Texture2D(16, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool bar = x >= 6 && x <= 9 && (y >= 9 && y <= 21 || y >= 2 && y <= 5);
                    tex.SetPixel(x, y, bar ? new Color(1f, 0.25f, 0.35f, 1f) : Color.clear);
                }
            }
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0.5f), 40f);
            sr.sortingOrder = 170;
            _alertIcon.SetActive(false);
        }

        private static Sprite CreateBulletSprite()
        {
            var tex = new Texture2D(24, 10, TextureFormat.RGBA32, false);
            for (int y = 0; y < 10; y++)
                for (int x = 0; x < 24; x++)
                {
                    float d = Mathf.Sqrt(Mathf.Pow((x - 12f) / 12f, 2f) + Mathf.Pow((y - 5f) / 5f, 2f));
                    tex.SetPixel(x, y, d < 0.45f ? Color.white : (d < 0.95f ? new Color(1f, 0.2f, 0.25f, 1f - d) : Color.clear));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 24, 10), new Vector2(0.5f, 0.5f), 40f);
        }

        private static Sprite CreateCartridgeSprite()
        {
            var tex = new Texture2D(18, 22, TextureFormat.RGBA32, false);
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 18; x++)
                {
                    bool border = x <= 1 || x >= 16 || y <= 1 || y >= 20;
                    Color c = border ? new Color(0.15f, 0.1f, 0.25f, 1f) : new Color(0.25f, 0.95f, 1f, 1f);
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 18, 22), new Vector2(0.5f, 0.5f), 40f);
        }
    }
}
