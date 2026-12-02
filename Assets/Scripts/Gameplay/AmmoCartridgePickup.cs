using UnityEngine;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public class AmmoCartridgePickup : MonoBehaviour
    {
        public int ammoAmount = 6;
        public float bobAmplitude = 0.12f;
        public float bobSpeed = 3.5f;

        private Vector3 _basePos;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _basePos = transform.position;
        }

        private void Update()
        {
            float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _basePos + new Vector3(0f, offset, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var weapon = other.GetComponentInChildren<WeaponAmmoAndTankController>();
            if (weapon != null && weapon.CollectCartridge(ammoAmount))
            {
                Destroy(gameObject);
            }
        }
    }
}
