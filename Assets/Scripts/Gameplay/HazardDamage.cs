using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class HazardDamage : MonoBehaviour
    {
        public int damage = 25;
        private float _cooldown;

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
                _cooldown = 0.8f;
                pc.TakeHit(damage);
                var rb = pc.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 8.5f);
            }
        }
    }
}
