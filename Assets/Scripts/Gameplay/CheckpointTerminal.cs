using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class CheckpointTerminal : MonoBehaviour
    {
        public GameObject barrierToDisable;
        private bool _activated;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || !other.CompareTag("Player")) return;
            _activated = true;

            var pc = other.GetComponentInParent<CyberPlayerController>();
            if (pc != null) pc.SetCheckpoint(transform.position);

            if (barrierToDisable != null) barrierToDisable.SetActive(false);
            Debug.Log("[CyberPrototype] Checkpoint salvo e barreira desativada!");
        }
    }
}
