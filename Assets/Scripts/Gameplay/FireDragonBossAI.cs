using System;
using System.Collections;
using UnityEngine;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(DragonBonesArmaturePlayer))]
    public class FireDragonBossAI : MonoBehaviour
    {
        public enum BossState { Dormant, Hovering, FireBreath, Swoop, TailOrbs, EmberRain, Staggered, Dead }

        [Header("Atributos do Boss")]
        public int maxHealth = 600;
        [Range(0.2f, 0.8f)] public float phase2Threshold = 0.55f;
        public float hoverSpeed = 4.5f;
        public float swoopSpeed = 13.5f;

        [Header("Pontos da Arena")]
        public Transform player;
        public float arenaLeftX = 52.0f;
        public float arenaRightX = 63.5f;
        public float arenaCenterX = 57.5f;
        public float groundY = 1.0f;
        public float hoverHeight = 3.8f;

        public int CurrentHealth { get; private set; }
        public bool IsDead => CurrentState == BossState.Dead;
        public bool IsPhase2 => (float)CurrentHealth / maxHealth <= phase2Threshold;
        public BossState CurrentState { get; private set; } = BossState.Dormant;
        public event Action OnDeath;

        private DragonBonesArmaturePlayer _armature;
        private Transform _mouthPoint;
        private Transform _tailFlamePoint;
        private Collider2D _fireBreathHitbox;
        private Collider2D _swoopBodyHitbox;

        private int _facing = -1; // Rig nativo olha para a ESQUERDA (-1)
        private Vector3 _baseScale;
        private int _attackCycleIndex;
        private Sprite _orbSprite;
        private Sprite _flameSprite;

        private void Awake()
        {
            _armature = GetComponent<DragonBonesArmaturePlayer>();
            CurrentHealth = maxHealth;
            _baseScale = transform.localScale;
            _orbSprite = CreateGlowSprite(new Color(0.75f, 0.2f, 1f, 1f));
            _flameSprite = CreateGlowSprite(new Color(0.85f, 0.25f, 0.95f, 0.9f));

            if (player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) player = p.transform;
            }
        }

        private void Start()
        {
            _armature.BuildIfNeeded();
            SetupHitboxesAndAnchors();
            _armature.Play("idle_pairando", true, 0);
        }

        private void SetupHitboxesAndAnchors()
        {
            _mouthPoint = _armature.GetBoneTransform("efeitos_fogo") ?? transform;
            _tailFlamePoint = _armature.GetBoneTransform("ponta_fogo_cauda") ?? transform;

            var breathGo = new GameObject("FireBreathHitbox");
            breathGo.transform.SetParent(_mouthPoint, false);
            breathGo.transform.localPosition = new Vector3(-0.6f, 0f, 0f);
            var bCol = breathGo.AddComponent<BoxCollider2D>();
            bCol.isTrigger = true;
            bCol.size = new Vector2(2.6f, 1.3f);
            breathGo.AddComponent<BossDamageTrigger>().Initialize(this, 18);
            _fireBreathHitbox = bCol;
            _fireBreathHitbox.enabled = false;

            var swoopGo = new GameObject("SwoopBodyHitbox");
            swoopGo.transform.SetParent(transform, false);
            swoopGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var sCol = swoopGo.AddComponent<BoxCollider2D>();
            sCol.isTrigger = true;
            sCol.size = new Vector2(2.2f, 1.4f);
            swoopGo.AddComponent<BossDamageTrigger>().Initialize(this, 22);
            _swoopBodyHitbox = sCol;
            _swoopBodyHitbox.enabled = false;
        }

        public void ActivateBoss()
        {
            if (CurrentState != BossState.Dormant) return;
            StartCoroutine(BossLoop());
        }

        private IEnumerator BossLoop()
        {
            CurrentState = BossState.Hovering;
            _armature.Play("voo", true, 0);

            while (CurrentState != BossState.Dead)
            {
                if (CurrentState == BossState.Staggered)
                {
                    yield return null;
                    continue;
                }

                yield return StartCoroutine(RepositionHoverRoutine(1.3f));

                int roll = _attackCycleIndex % (IsPhase2 ? 4 : 3);
                _attackCycleIndex++;

                switch (roll)
                {
                    case 0:
                        yield return StartCoroutine(FireBreathRoutine());
                        break;
                    case 1:
                        yield return StartCoroutine(TailOrbVolleyRoutine());
                        break;
                    case 2:
                        yield return StartCoroutine(SwoopRoutine(IsPhase2 ? 2 : 1));
                        break;
                    case 3:
                        yield return StartCoroutine(EmberRainAndAmmoDropRoutine());
                        break;
                }

                CurrentState = BossState.Hovering;
                _armature.Play("idle_pairando", true, 0);
                yield return new WaitForSeconds(IsPhase2 ? 0.75f : 1.15f);
            }
        }

        private IEnumerator RepositionHoverRoutine(float duration)
        {
            _armature.Play("voo", true, 0);
            float targetX = (player != null && player.position.x < arenaCenterX) ? arenaRightX : arenaLeftX;
            Vector3 target = new Vector3(targetX, groundY + hoverHeight, transform.position.z);

            float t = 0f;
            while (t < duration && CurrentState != BossState.Staggered && CurrentState != BossState.Dead)
            {
                t += Time.deltaTime;
                FacePlayer();
                transform.position = Vector3.MoveTowards(transform.position, target, hoverSpeed * Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator FireBreathRoutine()
        {
            CurrentState = BossState.FireBreath;
            FacePlayer();

            Vector3 breathPos = new Vector3(transform.position.x, groundY + 2.1f, transform.position.z);
            while (Vector2.Distance(transform.position, breathPos) > 0.15f)
            {
                transform.position = Vector3.MoveTowards(transform.position, breathPos, hoverSpeed * 1.4f * Time.deltaTime);
                yield return null;
            }

            _armature.Play("ataque_fogo", true, 1);
            yield return new WaitForSeconds(0.50f); // Frames 0..15

            if (_fireBreathHitbox != null) _fireBreathHitbox.enabled = true;
            yield return new WaitForSeconds(0.70f); // Frames 15..36 (efeitos_fogo até 4.31x)
            if (_fireBreathHitbox != null) _fireBreathHitbox.enabled = false;

            yield return new WaitForSeconds(0.47f);
        }

        private IEnumerator TailOrbVolleyRoutine()
        {
            CurrentState = BossState.TailOrbs;
            _armature.Play("idle_pairando", true, 0);
            FacePlayer();

            int orbCount = IsPhase2 ? 4 : 3;
            for (int i = 0; i < orbCount; i++)
            {
                if (CurrentState == BossState.Staggered || CurrentState == BossState.Dead) yield break;

                if (_tailFlamePoint != null && player != null)
                {
                    var orbGo = new GameObject("DragonPurpleOrb");
                    orbGo.transform.position = _tailFlamePoint.position;
                    var sr = orbGo.AddComponent<SpriteRenderer>();
                    sr.sprite = _orbSprite;
                    sr.sortingOrder = 160;
                    var col = orbGo.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.28f;
                    var rb = orbGo.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Kinematic;

                    var orb = orbGo.AddComponent<DragonOrbProjectile>();
                    Vector2 dir = ((player.position + Vector3.up * 0.9f) - _tailFlamePoint.position).normalized;
                    orb.Launch(this, dir * (IsPhase2 ? 10.0f : 7.8f));
                }
                yield return new WaitForSeconds(0.32f);
            }
        }

        private IEnumerator SwoopRoutine(int passes)
        {
            CurrentState = BossState.Swoop;

            for (int p = 0; p < passes; p++)
            {
                if (CurrentState == BossState.Staggered || CurrentState == BossState.Dead) yield break;

                bool startOnRight = transform.position.x >= arenaCenterX;
                SetFacing(startOnRight ? -1 : 1);

                float destX = startOnRight ? arenaLeftX : arenaRightX;
                Vector3 lowTarget = new Vector3(destX, groundY + 1.5f, transform.position.z);

                _armature.Play("voo_rasante", true, 1);
                yield return new WaitForSeconds(0.35f);

                if (_swoopBodyHitbox != null) _swoopBodyHitbox.enabled = true;
                float trailTimer = 0f;

                while (Mathf.Abs(transform.position.x - destX) > 0.35f)
                {
                    if (CurrentState == BossState.Staggered || CurrentState == BossState.Dead) break;

                    float speed = IsPhase2 ? swoopSpeed * 1.2f : swoopSpeed;
                    transform.position = Vector3.MoveTowards(transform.position, lowTarget, speed * Time.deltaTime);

                    trailTimer += Time.deltaTime;
                    if (trailTimer >= 0.25f)
                    {
                        trailTimer = 0f;
                        SpawnGroundFireTrail(new Vector3(transform.position.x, groundY + 0.25f, 0f));
                    }
                    yield return null;
                }

                if (_swoopBodyHitbox != null) _swoopBodyHitbox.enabled = false;
                yield return new WaitForSeconds(0.25f);
            }
        }

        private IEnumerator EmberRainAndAmmoDropRoutine()
        {
            CurrentState = BossState.EmberRain;
            _armature.Play("voo", true, 0);

            Vector3 highPos = new Vector3(arenaCenterX, groundY + 5.6f, transform.position.z);
            while (Vector2.Distance(transform.position, highPos) > 0.2f)
            {
                transform.position = Vector3.MoveTowards(transform.position, highPos, hoverSpeed * 1.5f * Time.deltaTime);
                yield return null;
            }

            float[] dropXs = new float[4];
            for (int i = 0; i < dropXs.Length; i++)
            {
                dropXs[i] = Mathf.Lerp(arenaLeftX + 1f, arenaRightX - 1f, (i + UnityEngine.Random.Range(0.2f, 0.8f)) / dropXs.Length);
                SpawnEmberTelegraph(new Vector3(dropXs[i], groundY + 2.5f, 0f));
            }

            yield return new WaitForSeconds(0.75f);

            foreach (float x in dropXs)
                SpawnEmberMeteor(new Vector3(x, highPos.y + 2f, 0f));

            // Drop tático de cartucho para sustentar a luta sem botão de recarga
            float ammoX = UnityEngine.Random.Range(arenaLeftX + 2f, arenaRightX - 2f);
            CollectibleItem.Spawn(null, "BossAmmoDrop", CollectibleType.Cartridge, new Vector3(ammoX, groundY + 0.6f, 0f), 6);

            yield return new WaitForSeconds(0.6f);
        }

        public void TriggerParryStagger()
        {
            if (CurrentState == BossState.Dead || CurrentState == BossState.Staggered) return;
            StopAllCoroutines();
            if (_fireBreathHitbox != null) _fireBreathHitbox.enabled = false;
            if (_swoopBodyHitbox != null) _swoopBodyHitbox.enabled = false;
            StartCoroutine(StaggerRoutine());
        }

        private IEnumerator StaggerRoutine()
        {
            CurrentState = BossState.Staggered;
            _armature.Play("idle_pairando", true, 0);

            Vector3 lowPos = new Vector3(transform.position.x, groundY + 1.4f, transform.position.z);
            float t = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(transform.position, lowPos, 5f * Time.deltaTime);
                yield return null;
            }

            CurrentState = BossState.Hovering;
            StartCoroutine(BossLoop());
        }

        public void TakeDamage(int amount)
        {
            if (CurrentState == BossState.Dead) return;
            int finalDamage = (CurrentState == BossState.Staggered) ? Mathf.RoundToInt(amount * 1.5f) : amount;
            CurrentHealth = Mathf.Max(0, CurrentHealth - finalDamage);

            if (CurrentHealth <= 0)
            {
                CurrentState = BossState.Dead;
                StopAllCoroutines();
                if (_fireBreathHitbox != null) _fireBreathHitbox.enabled = false;
                if (_swoopBodyHitbox != null) _swoopBodyHitbox.enabled = false;

                CollectibleItem.Spawn(null, "Drop_EssenciaDragao", CollectibleType.DragonEssence,
                    new Vector3(transform.position.x, groundY + 0.7f, 0f), 1);

                OnDeath?.Invoke();
                Destroy(gameObject, 0.35f);
            }
        }

        private void FacePlayer()
        {
            if (player == null) return;
            SetFacing(player.position.x < transform.position.x ? -1 : 1);
        }

        private void SetFacing(int dir)
        {
            _facing = dir;
            float sign = (_facing == -1) ? 1f : -1f;
            transform.localScale = new Vector3(Mathf.Abs(_baseScale.x) * sign, _baseScale.y, _baseScale.z);
        }

        private void SpawnGroundFireTrail(Vector3 pos)
        {
            var go = new GameObject("DragonFireTrail");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _flameSprite;
            sr.sortingOrder = 150;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.6f);
            go.AddComponent<BossDamageTrigger>().Initialize(this, 10);
            Destroy(go, 2.4f);
        }

        private void SpawnEmberTelegraph(Vector3 pos)
        {
            var go = new GameObject("EmberTelegraph");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _flameSprite;
            sr.color = new Color(1f, 0.2f, 0.6f, 0.25f);
            go.transform.localScale = new Vector3(0.6f, 5.0f, 1f);
            Destroy(go, 0.75f);
        }

        private void SpawnEmberMeteor(Vector3 pos)
        {
            var go = new GameObject("EmberMeteor");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _orbSprite;
            sr.sortingOrder = 160;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.3f;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.down * 13f;
            go.AddComponent<BossDamageTrigger>().Initialize(this, 16);
            Destroy(go, 2.5f);
        }

        private static Sprite CreateGlowSprite(Color col)
        {
            var tex = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(12, 12)) / 12f;
                    Color c = d < 0.4f ? Color.white : (d < 1f ? new Color(col.r, col.g, col.b, 1f - d) : Color.clear);
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f), 32f);
        }
    }

    public class BossDamageTrigger : MonoBehaviour
    {
        private FireDragonBossAI _boss;
        private int _damage;
        private float _cooldown;

        public void Initialize(FireDragonBossAI boss, int dmg)
        {
            _boss = boss;
            _damage = dmg;
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_cooldown > 0f || !other.CompareTag("Player")) return;
            var pc = other.GetComponentInParent<CyberPlayerController>();
            if (pc != null && !pc.IsDead)
            {
                _cooldown = 0.7f;
                float originX = _boss != null ? _boss.transform.position.x : transform.position.x;
                pc.TakeHit(_damage, originX);
            }
        }
    }

    public class DragonOrbProjectile : MonoBehaviour
    {
        private FireDragonBossAI _boss;
        private Rigidbody2D _rb;
        private bool _deflected;

        public void Launch(FireDragonBossAI boss, Vector2 velocity)
        {
            _boss = boss;
            _rb = GetComponent<Rigidbody2D>();
            _rb.linearVelocity = velocity;
            Destroy(gameObject, 4f);
        }

        public void Deflect(float facing)
        {
            if (_deflected) return;
            _deflected = true;
            if (_boss != null && _rb != null)
            {
                Vector2 toBoss = (_boss.transform.position - transform.position).normalized;
                _rb.linearVelocity = toBoss * 15f;
            }
            else if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facing * 14f, 2f);
            }
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.25f, 0.95f, 1f, 1f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_deflected)
            {
                var boss = other.GetComponentInParent<FireDragonBossAI>();
                if (boss != null && !boss.IsDead)
                {
                    boss.TakeDamage(35);
                    boss.TriggerParryStagger();
                    Destroy(gameObject);
                }
                return;
            }

            if (other.TryGetComponent(out CoverCrate crate))
            {
                crate.AbsorbHit(15);
                Destroy(gameObject);
                return;
            }

            if (!other.CompareTag("Player")) return;
            var pc = other.GetComponentInParent<CyberPlayerController>();
            if (pc != null && !pc.IsDead)
            {
                pc.TakeHit(15, transform.position.x);
                Destroy(gameObject);
            }
        }
    }
}
