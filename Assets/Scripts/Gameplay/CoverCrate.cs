using UnityEngine;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class CoverCrate : MonoBehaviour
    {
        [Header("Configuração da Cobertura")]
        public float interactionMargin = 0.6f;
        public bool destructible = false;
        public int maxDurability = 100;

        [Header("Feedback Visual")]
        public GameObject coverPromptIcon;

        private int _currentDurability;
        private BoxCollider2D _box;

        public Bounds CoverBounds => _box.bounds;

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            _currentDurability = maxDurability;
            if (coverPromptIcon != null) coverPromptIcon.SetActive(false);
        }

        public bool IsPlayerInRange(Vector2 playerPos)
        {
            Bounds b = _box.bounds;
            bool withinX = playerPos.x >= (b.min.x - interactionMargin) &&
                           playerPos.x <= (b.max.x + interactionMargin);
            bool withinY = Mathf.Abs(playerPos.y - b.center.y) <= (b.extents.y + 1.2f);
            return withinX && withinY;
        }

        public bool BlocksAttackFrom(float attackOriginX, float playerX)
        {
            float crateX = transform.position.x;
            bool attackFromRight = attackOriginX > crateX && playerX <= crateX + _box.bounds.extents.x + 0.3f;
            bool attackFromLeft  = attackOriginX < crateX && playerX >= crateX - _box.bounds.extents.x - 0.3f;
            return attackFromRight || attackFromLeft;
        }

        public void AbsorbHit(int damage)
        {
            if (!destructible) return;
            _currentDurability -= damage;
            if (_currentDurability <= 0) Destroy(gameObject);
        }

        public void SetPromptVisible(bool visible)
        {
            if (coverPromptIcon != null) coverPromptIcon.SetActive(visible);
        }
    }
}
