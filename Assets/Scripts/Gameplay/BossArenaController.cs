using UnityEngine;
using UnityEngine.Events;

namespace CyberPrototype.Gameplay
{
    public class BossArenaController : MonoBehaviour
    {
        [Header("Barreiras de Energia")]
        public GameObject entranceBarrier;
        public GameObject exitBarrier;

        [Header("Entidades e HUD")]
        public SmartEnemyAI2D bossEnemy;
        public FireDragonBossAI bossDragon;
        public GameObject bossHudPanel;
        public CameraFollow2D cameraFollow;
        public float arenaLockX = 58f;
        public float arenaLockY = 4.5f;

        [Header("Eventos")]
        public UnityEvent onArenaLocked;
        public UnityEvent onBossDefeated;

        private bool _arenaStarted;

        private void Start()
        {
            if (entranceBarrier != null) entranceBarrier.SetActive(false);
            if (exitBarrier != null) exitBarrier.SetActive(true);
            if (bossHudPanel != null) bossHudPanel.SetActive(false);
            if (bossEnemy != null) bossEnemy.OnDeath += NotifyBossDefeated;
            if (bossDragon != null) bossDragon.OnDeath += NotifyBossDefeated;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_arenaStarted || !other.CompareTag("Player")) return;

            _arenaStarted = true;
            if (entranceBarrier != null) entranceBarrier.SetActive(true);
            if (bossHudPanel != null) bossHudPanel.SetActive(true);
            if (bossEnemy != null) bossEnemy.gameObject.SetActive(true);
            if (bossDragon != null)
            {
                bossDragon.gameObject.SetActive(true);
                bossDragon.ActivateBoss();
            }
            if (cameraFollow != null) cameraFollow.LockTo(arenaLockX, arenaLockY);

            onArenaLocked?.Invoke();
        }

        public void NotifyBossDefeated()
        {
            if (entranceBarrier != null) entranceBarrier.SetActive(false);
            if (exitBarrier != null) exitBarrier.SetActive(false);
            if (bossHudPanel != null) bossHudPanel.SetActive(false);
            if (cameraFollow != null) cameraFollow.Unlock();

            onBossDefeated?.Invoke();
        }
    }
}
