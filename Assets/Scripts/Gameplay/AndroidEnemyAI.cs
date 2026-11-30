using UnityEngine;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(DragonBonesArmaturePlayer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class AndroidEnemyAI : MonoBehaviour
    {
        public int maxHp = 100;
        public float walkSpeed = 2.4f;
        public float runSpeed = 4.8f;
        public float attackRange = 0.8f;
        public float maxVerticalAttackRange = 0.85f;
        public float chaseRange = 18f;
        public float attackCooldown = 1.4f;
        public int attackDamage = 15;
        public bool autoRespawn = false;

        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public string CurrentAnim => _player != null ? _player.CurrentAnimation : "";
        public event System.Action OnDeath;

        private DragonBonesArmaturePlayer _player;
        private CyberPlayerController _playerController;
        private Transform _targetPlayer;
        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _attackTimer;
        private float _respawnTimer;
        private bool _inAction;
        private Vector3 _spawnPos;

        private void Awake()
        {
            _player = GetComponent<DragonBonesArmaturePlayer>();
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            CurrentHp = maxHp;
            _spawnPos = transform.position;
        }

        private void Start()
        {
            _playerController = FindFirstObjectByType<CyberPlayerController>();
            if (_playerController != null) _targetPlayer = _playerController.transform;
            _player.OnAnimationComplete += OnAnimDone;
            _player.Play("idle");
        }

        private void OnAnimDone(string animName)
        {
            if (animName == "death") return;
            _inAction = false;
        }

        private void Update()
        {
            if (IsDead)
            {
                if (autoRespawn)
                {
                    _respawnTimer += Time.deltaTime;
                    if (_respawnTimer >= 3.5f) Respawn();
                }
                return;
            }

            if (_attackTimer > 0f) _attackTimer -= Time.deltaTime;
            if (_inAction || _targetPlayer == null) return;

            float dx = _targetPlayer.position.x - transform.position.x;
            float dy = Mathf.Abs(_targetPlayer.position.y - transform.position.y);
            float dist = Mathf.Abs(dx);
            float dir = dx >= 0f ? 1f : -1f;

            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * dir;
            transform.localScale = s;

            if (dist <= attackRange && dy <= maxVerticalAttackRange)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (_attackTimer <= 0f)
                {
                    _attackTimer = attackCooldown;
                    _inAction = true;
                    string atk = Random.value > 0.5f ? "attack_punch" : "attack_kick";
                    _player.Play(atk, true);
                    if (_playerController != null && !_playerController.IsDead
                        && Mathf.Abs(_targetPlayer.position.x - transform.position.x) <= attackRange + 0.15f
                        && Mathf.Abs(_targetPlayer.position.y - transform.position.y) <= maxVerticalAttackRange)
                    {
                        _playerController.TakeHit(attackDamage);
                    }
                }
                else
                {
                    _player.Play("idle");
                }
            }
            else if (dist <= attackRange && dy > maxVerticalAttackRange)
            {
                // Player is on an elevated platform above/below: wait underneath without hitting
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _player.Play("idle");
            }
            else if (dist <= chaseRange)
            {
                bool shouldRun = dist > 5.5f;
                float spd = shouldRun ? runSpeed : walkSpeed;
                _rb.linearVelocity = new Vector2(dir * spd, _rb.linearVelocity.y);
                _player.Play(shouldRun ? "run" : "walk");
            }
            else
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _player.Play("idle");
            }
        }

        public void TakeHit(int dmg)
        {
            if (IsDead) return;
            CurrentHp = Mathf.Max(0, CurrentHp - dmg);
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            _inAction = true;

            if (CurrentHp == 0)
            {
                IsDead = true;
                _respawnTimer = 0f;
                if (_col != null) _col.enabled = false;
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.linearVelocity = Vector2.zero;
                _player.Play("death", true);
                OnDeath?.Invoke();
            }
            else
            {
                _player.Play("hit", true);
            }
        }

        public void Respawn()
        {
            IsDead = false;
            _inAction = false;
            CurrentHp = maxHp;
            transform.position = _spawnPos;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            if (_col != null) _col.enabled = true;
            _player.Play("idle", true);
        }
    }
}
