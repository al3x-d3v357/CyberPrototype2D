using UnityEngine;

namespace CyberPrototype.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class MovingPlatform2D : MonoBehaviour
    {
        [Header("Trajeto")]
        public Vector2 moveOffset = new Vector2(0f, 3.0f);
        public float speed = 2.0f;
        public float waitTimeAtEnds = 0.6f;

        private Rigidbody2D _rb;
        private Vector2 _startPos;
        private Vector2 _endPos;
        private float _progress;
        private int _direction = 1;
        private float _waitTimer;

        public Vector2 CurrentDelta { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _startPos = _rb.position;
            _endPos = _startPos + moveOffset;
        }

        private void FixedUpdate()
        {
            Vector2 prevPos = _rb.position;

            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.fixedDeltaTime;
                CurrentDelta = Vector2.zero;
                return;
            }

            float dist = Mathf.Max(0.01f, moveOffset.magnitude);
            _progress += (_direction * speed / dist) * Time.fixedDeltaTime;

            if (_progress >= 1f)
            {
                _progress = 1f;
                _direction = -1;
                _waitTimer = waitTimeAtEnds;
            }
            else if (_progress <= 0f)
            {
                _progress = 0f;
                _direction = 1;
                _waitTimer = waitTimeAtEnds;
            }

            float eased = Mathf.SmoothStep(0f, 1f, _progress);
            Vector2 nextPos = Vector2.Lerp(_startPos, _endPos, eased);

            _rb.MovePosition(nextPos);
            CurrentDelta = nextPos - prevPos;
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.rigidbody == null) return;

            foreach (var contact in collision.contacts)
            {
                if (contact.normal.y < -0.5f)
                {
                    collision.rigidbody.position += CurrentDelta;
                    break;
                }
            }
        }
    }
}
