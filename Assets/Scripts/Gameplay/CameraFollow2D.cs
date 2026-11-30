using UnityEngine;

namespace CyberPrototype.Gameplay
{
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public float minX = 9.0f;
        public float maxX = 58.0f;
        public float fixedY = 4.5f;
        public float smoothTime = 6.0f;

        private bool _locked;
        private Vector2 _lockPos;

        public void LockTo(float x, float y)
        {
            _locked = true;
            _lockPos = new Vector2(x, y);
        }

        public void Unlock()
        {
            _locked = false;
        }

        private void LateUpdate()
        {
            float targetX = _locked ? _lockPos.x : (target != null ? Mathf.Clamp(target.position.x, minX, maxX) : transform.position.x);
            float targetY = _locked ? _lockPos.y : fixedY;

            Vector3 desired = new Vector3(targetX, targetY, -10f);
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * smoothTime);
        }
    }
}
