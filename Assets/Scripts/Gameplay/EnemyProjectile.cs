using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class EnemyProjectile : MonoBehaviour
    {
        public float speed = 9.5f;
        public float lifeTime = 2.6f;
        public int damage = 12;

        private float _dir = -1f;
        private float _originX;
        private float _timer;
        private bool _deflected;

        public void Launch(float direction, float originX)
        {
            _dir = direction >= 0f ? 1f : -1f;
            _originX = originX;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * _dir;
            transform.localScale = s;
        }

        public void Deflect(float newDir)
        {
            _deflected = true;
            _dir = newDir >= 0f ? 1f : -1f;
            speed *= 1.4f;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.3f, 0.95f, 1f, 1f);
        }

        private void Update()
        {
            transform.position += new Vector3(_dir * speed * Time.deltaTime, 0f, 0f);
            _timer += Time.deltaTime;
            if (_timer >= lifeTime) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_deflected)
            {
                var smart = other.GetComponentInParent<SmartEnemyAI2D>();
                if (smart != null && !smart.IsDead)
                {
                    smart.TakeDamage(damage * 2);
                    Destroy(gameObject);
                }
                return;
            }

            // Se bater em uma caixa de cobertura diretamente
            if (other.TryGetComponent(out CoverCrate crate))
            {
                crate.AbsorbHit(damage);
                Destroy(gameObject);
                return;
            }

            if (!other.CompareTag("Player")) return;

            var cover = other.GetComponentInParent<PlayerCoverSystem>();
            if (cover != null && cover.TryBlockIncomingDamage(damage, _originX))
            {
                Destroy(gameObject);
                return;
            }

            var pc = other.GetComponentInParent<CyberPlayerController>();
            if (pc != null && !pc.IsDead)
            {
                pc.TakeHit(damage, _originX);
                Destroy(gameObject);
            }
        }
    }
}
