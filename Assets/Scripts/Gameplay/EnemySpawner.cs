using UnityEngine;
using CyberPrototype.DragonBones;

namespace CyberPrototype.Gameplay
{
    public class EnemySpawner : MonoBehaviour
    {
        public bool autoSpawn = false;
        public int maxActiveEnemies = 2;
        public float spawnInterval = 6.0f;
        public float leftSpawnX = -10.0f;
        public float rightSpawnX = 10.0f;
        public float enemyPixelsPerUnit = 360f;

        private float _timer;
        private bool _spawnLeftNext = true;
        private int _orderCounter = 55;

        private void Update()
        {
            if (!autoSpawn) return;
            _timer += Time.deltaTime;
            if (_timer < spawnInterval) return;
            _timer = 0f;

            var enemies = FindObjectsByType<AndroidEnemyAI>(FindObjectsSortMode.None);
            int aliveCount = 0;
            foreach (var e in enemies)
            {
                if (!e.IsDead) aliveCount++;
            }

            if (aliveCount >= maxActiveEnemies) return;

            float x = _spawnLeftNext ? leftSpawnX : rightSpawnX;
            _spawnLeftNext = !_spawnLeftNext;
            SpawnEnemy(x);
        }

        private void SpawnEnemy(float x)
        {
            var go = new GameObject("Enemy_AndroideBranco_Spawned");
            go.transform.position = new Vector3(x, 0.0f, 0f);
            go.transform.localScale = new Vector3(x > 0f ? -1f : 1f, 1f, 1f);

            var db = go.AddComponent<DragonBonesArmaturePlayer>();
            db.resourceFolder = "DragonBones/AndroideBranco";
            db.characterName = "AndroideBranco";
            db.pixelsPerUnit = enemyPixelsPerUnit;
            db.sortingOrderBase = _orderCounter;
            _orderCounter = (_orderCounter >= 90) ? 55 : _orderCounter + 5;
            db.defaultAnimation = "idle";

            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.8f;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.675f);
            col.size = new Vector2(0.36f, 1.35f);

            go.AddComponent<AndroidEnemyAI>();
        }
    }
}
