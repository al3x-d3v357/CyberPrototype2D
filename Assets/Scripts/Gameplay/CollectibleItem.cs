using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public enum CollectibleType
    {
        Cartridge,
        MedKit,
        EnergyShield,
        UltimateCore,
        DragonEssence,
        DataChip
    }

    [RequireComponent(typeof(Collider2D))]
    public class CollectibleItem : MonoBehaviour
    {
        public CollectibleType itemType = CollectibleType.MedKit;
        public int value = 30;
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
            transform.position = _basePos + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobAmplitude, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            var pc = other.GetComponentInParent<CyberPlayerController>();
            var weapon = other.GetComponentInChildren<WeaponAmmoAndTankController>();

            bool consumed = false;
            switch (itemType)
            {
                case CollectibleType.Cartridge:
                    consumed = weapon != null && weapon.CollectCartridge(value);
                    break;
                case CollectibleType.MedKit:
                    consumed = pc != null && pc.Heal(value);
                    break;
                case CollectibleType.EnergyShield:
                    if (pc != null) { pc.GrantEnergyShield(); consumed = true; }
                    break;
                case CollectibleType.UltimateCore:
                    if (pc != null) { pc.GrantUltimateCharge(value); consumed = true; }
                    break;
                case CollectibleType.DragonEssence:
                case CollectibleType.DataChip:
                    Debug.Log($"[CyberPrototype] Coletado: {itemType}!");
                    consumed = true;
                    break;
            }

            if (consumed) Destroy(gameObject);
        }

        public static GameObject Spawn(Transform parent, string name, CollectibleType type, Vector3 pos, int val = 25)
        {
            string texName = type switch
            {
                CollectibleType.Cartridge => "item_cartucho_municao",
                CollectibleType.MedKit => "item_kit_medico",
                CollectibleType.EnergyShield => "item_escudo_energia",
                CollectibleType.UltimateCore => "item_nucleo_suprema",
                CollectibleType.DragonEssence => "item_essencia_dragao",
                _ => "item_chip_dados"
            };

            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>($"Items/{texName}");
            if (tex != null)
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 200f);
            sr.sortingOrder = 18;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.6f, 0.6f);

            var item = go.AddComponent<CollectibleItem>();
            item.itemType = type;
            item.value = val;
            return go;
        }
    }
}
