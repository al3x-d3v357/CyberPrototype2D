using UnityEngine;
using UnityEngine.InputSystem;

namespace CyberPrototype.Gameplay
{
    public class PlayerCoverSystem : MonoBehaviour
    {
        [Header("Referências")]
        public float searchRadius = 1.6f;
        public BoxCollider2D playerCollider;

        [Header("Ajuste de Hitbox em Cobertura")]
        [Range(0.3f, 0.9f)]
        public float crouchHeightMultiplier = 0.55f;

        public bool IsInCover { get; private set; }
        public CoverCrate CurrentCover { get; private set; }

        private Vector2 _standingSize;
        private Vector2 _standingOffset;
        private CoverCrate _nearbyCrate;

        private void Awake()
        {
            if (playerCollider == null) playerCollider = GetComponent<BoxCollider2D>();
            _standingSize = playerCollider.size;
            _standingOffset = playerCollider.offset;
        }

        private void Update()
        {
            DetectNearbyCrate();

            bool wantsCover = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                wantsCover = kb.sKey.isPressed || kb.downArrowKey.isPressed || kb.leftCtrlKey.isPressed;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftStick.y.ReadValue() < -0.55f || pad.dpad.down.isPressed)
                    wantsCover = true;
            }
            if (MobileInputBridge.CoverHeld) wantsCover = true;

            if (wantsCover && _nearbyCrate != null)
            {
                if (!IsInCover) EnterCover(_nearbyCrate);
            }
            else if (IsInCover)
            {
                ExitCover();
            }
        }

        private void DetectNearbyCrate()
        {
            CoverCrate found = null;
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, searchRadius);
            foreach (var h in hits)
            {
                if (h.TryGetComponent(out CoverCrate crate) && crate.IsPlayerInRange(transform.position))
                {
                    found = crate;
                    break;
                }
            }

            if (_nearbyCrate != found)
            {
                if (_nearbyCrate != null) _nearbyCrate.SetPromptVisible(false);
                _nearbyCrate = found;
                if (_nearbyCrate != null && !IsInCover) _nearbyCrate.SetPromptVisible(true);
            }
        }

        private void EnterCover(CoverCrate crate)
        {
            IsInCover = true;
            CurrentCover = crate;
            crate.SetPromptVisible(false);

            float newH = _standingSize.y * crouchHeightMultiplier;
            float deltaY = (_standingSize.y - newH) * 0.5f;
            playerCollider.size = new Vector2(_standingSize.x, newH);
            playerCollider.offset = new Vector2(_standingOffset.x, _standingOffset.y - deltaY);

            SetCoverTint(new Color(0.75f, 0.85f, 1f, 1f));
        }

        private void ExitCover()
        {
            IsInCover = false;
            CurrentCover = null;

            playerCollider.size = _standingSize;
            playerCollider.offset = _standingOffset;
            SetCoverTint(Color.white);
        }

        public bool TryBlockIncomingDamage(int damage, float attackerX)
        {
            if (!IsInCover || CurrentCover == null) return false;

            if (CurrentCover.BlocksAttackFrom(attackerX, transform.position.x))
            {
                CurrentCover.AbsorbHit(damage);
                return true;
            }
            return false;
        }

        private void SetCoverTint(Color tint)
        {
            var renderers = GetComponentsInChildren<SpriteRenderer>();
            foreach (var r in renderers)
            {
                if (r != null) r.color = tint;
            }
        }
    }
}
