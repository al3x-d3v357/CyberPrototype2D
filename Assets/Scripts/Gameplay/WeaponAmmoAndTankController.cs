using System;
using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class WeaponAmmoAndTankController : MonoBehaviour
    {
        public enum ShrinkAxis { ScaleY, ScaleX, UniformXY }

        [Header("Munição (Sem Recarga por Botão)")]
        public int maxAmmo = 12;
        public int currentAmmo = 12;

        [Header("Balão / Tanque da Arma")]
        public Transform weaponTankFill;
        public SpriteRenderer weaponTankRenderer;
        public ShrinkAxis shrinkAxis = ShrinkAxis.ScaleY;

        public float drainAnimSpeed = 10f;
        public float refillAnimSpeed = 6f;
        public float minVisualScale = 0.02f;

        [Header("Cores do Balão por Carga")]
        public Color fullColor = new Color(0.25f, 0.9f, 1f, 1f);
        public Color midColor = new Color(1f, 0.72f, 0.15f, 1f);
        public Color lowColor = new Color(1f, 0.2f, 0.3f, 1f);

        public event Action<int, int> OnAmmoChanged;

        private Vector3 _fullScale = Vector3.one;
        private float _visualFill = 1f;
        private float _refillPulseTimer;

        private void Awake()
        {
            currentAmmo = Mathf.Clamp(currentAmmo, 0, maxAmmo);
            _visualFill = GetTargetFill();
            if (weaponTankFill != null) _fullScale = weaponTankFill.localScale;
            ApplyTankVisual(_visualFill);
        }

        private void Start()
        {
            OnAmmoChanged?.Invoke(currentAmmo, maxAmmo);
        }

        private void Update()
        {
            // Nenhum input de recarga manual é processado aqui: recarga apenas por cartucho.
            float targetFill = GetTargetFill();
            float speed = (targetFill > _visualFill) ? refillAnimSpeed : drainAnimSpeed;
            _visualFill = Mathf.MoveTowards(_visualFill, targetFill, speed * Time.deltaTime);

            if (_refillPulseTimer > 0f)
                _refillPulseTimer = Mathf.Max(0f, _refillPulseTimer - Time.deltaTime);

            ApplyTankVisual(_visualFill);
        }

        public bool TryConsumeAmmo(int amount = 1)
        {
            if (currentAmmo < amount) return false;
            currentAmmo -= amount;
            OnAmmoChanged?.Invoke(currentAmmo, maxAmmo);
            return true;
        }

        public bool CollectCartridge(int ammoAmount)
        {
            if (currentAmmo >= maxAmmo) return false;
            currentAmmo = Mathf.Min(maxAmmo, currentAmmo + ammoAmount);
            _refillPulseTimer = 0.35f;
            OnAmmoChanged?.Invoke(currentAmmo, maxAmmo);
            return true;
        }

        private float GetTargetFill() => maxAmmo > 0 ? (float)currentAmmo / maxAmmo : 0f;

        private void ApplyTankVisual(float fill01)
        {
            if (weaponTankFill == null) return;

            float clamped = fill01 <= 0.001f ? 0f : Mathf.Lerp(minVisualScale, 1f, fill01);
            float pulse = _refillPulseTimer > 0f
                ? 1f + Mathf.Sin(_refillPulseTimer * 28f) * 0.12f * (_refillPulseTimer / 0.35f)
                : 1f;

            Vector3 s = _fullScale;
            switch (shrinkAxis)
            {
                case ShrinkAxis.ScaleY:
                    s.y = _fullScale.y * clamped * pulse;
                    s.x = _fullScale.x * (1f + (pulse - 1f) * 0.5f);
                    break;
                case ShrinkAxis.ScaleX:
                    s.x = _fullScale.x * clamped * pulse;
                    s.y = _fullScale.y * (1f + (pulse - 1f) * 0.5f);
                    break;
                case ShrinkAxis.UniformXY:
                    s.x = _fullScale.x * clamped * pulse;
                    s.y = _fullScale.y * clamped * pulse;
                    break;
            }

            weaponTankFill.localScale = s;

            if (weaponTankRenderer != null)
            {
                Color c = fill01 > 0.5f
                    ? Color.Lerp(midColor, fullColor, (fill01 - 0.5f) * 2f)
                    : Color.Lerp(lowColor, midColor, fill01 * 2f);
                weaponTankRenderer.color = c;
            }
        }
    }
}
