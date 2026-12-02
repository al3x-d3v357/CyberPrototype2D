using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class PlasmaProjectile : MonoBehaviour
    {
        public float speed = 18f;
        public float lifeTime = 2.2f;
        public int damage = 20;
        private float _dir = 1f;
        private float _timer;

        public void Launch(float direction)
        {
            _dir = direction >= 0f ? 1f : -1f;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * _dir;
            transform.localScale = s;
        }

        private void Update()
        {
            transform.position += new Vector3(_dir * speed * Time.deltaTime, 0f, 0f);
            _timer += Time.deltaTime;
            if (_timer >= lifeTime) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var dragon = other.GetComponentInParent<FireDragonBossAI>();
            if (dragon != null && !dragon.IsDead)
            {
                dragon.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            var smart = other.GetComponentInParent<SmartEnemyAI2D>();
            if (smart != null && !smart.IsDead)
            {
                smart.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            var enemy = other.GetComponentInParent<AndroidEnemyAI>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeHit(damage);
                Destroy(gameObject);
            }
        }
    }
}
