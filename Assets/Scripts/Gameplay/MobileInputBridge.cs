using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CyberPrototype.Gameplay
{
    public enum MobileActionType { Jump, Shoot, Sword, Dash, Cover, Ultimate, Pause }

    public class MobileInputBridge : MonoBehaviour
    {
        public static MobileInputBridge Instance { get; private set; }

        public bool forceShowInEditor = true;
        public GameObject controlsRoot;

        public static Vector2 MoveVector { get; private set; }
        public static float MoveX => Mathf.Clamp(MoveVector.x, -1f, 1f);

        public static bool JumpHeld { get; private set; }
        public static bool ShootHeld { get; private set; }
        public static bool CoverHeld { get; private set; }

        public static bool JumpDown => _jumpDownFrame == Time.frameCount;
        public static bool ShootDown => _shootDownFrame == Time.frameCount;
        public static bool SwordDown => _swordDownFrame == Time.frameCount;
        public static bool DashDown => _dashDownFrame == Time.frameCount;
        public static bool UltimateDown => _ultimateDownFrame == Time.frameCount;
        public static bool PauseDown => _pauseDownFrame == Time.frameCount;

        private static int _jumpDownFrame = -1;
        private static int _shootDownFrame = -1;
        private static int _swordDownFrame = -1;
        private static int _dashDownFrame = -1;
        private static int _ultimateDownFrame = -1;
        private static int _pauseDownFrame = -1;

        private void Awake()
        {
            Instance = this;
            EnsureEventSystem();
            if (controlsRoot == null) BuildMobileControlsUI();
            if (controlsRoot != null)
                controlsRoot.SetActive(Application.isMobilePlatform || forceShowInEditor);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildMobileControlsUI()
        {
            var root = new GameObject("MobileControlsRoot");
            root.transform.SetParent(transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            controlsRoot = root;

            // Left Joystick
            var joyBase = CreateMobileImg(root.transform, "ui_joy_base", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 170f), new Vector2(210f, 210f));
            var joyKnob = CreateMobileImg(joyBase.transform, "ui_joy_knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            var joy = joyBase.gameObject.AddComponent<MobileVirtualJoystick>();
            joy.knob = joyKnob.rectTransform;

            // Right Tactical Arc
            CreateActionButton(root.transform, "ui_btn_shoot", MobileActionType.Shoot, new Vector2(1f, 0f), new Vector2(-150f, 155f), new Vector2(148f, 148f));
            CreateActionButton(root.transform, "ui_btn_jump", MobileActionType.Jump, new Vector2(1f, 0f), new Vector2(-145f, 325f), new Vector2(114f, 114f));
            CreateActionButton(root.transform, "ui_btn_sword", MobileActionType.Sword, new Vector2(1f, 0f), new Vector2(-315f, 225f), new Vector2(116f, 116f));
            CreateActionButton(root.transform, "ui_btn_dash", MobileActionType.Dash, new Vector2(1f, 0f), new Vector2(-285f, 360f), new Vector2(102f, 102f));
            CreateActionButton(root.transform, "ui_btn_cover", MobileActionType.Cover, new Vector2(1f, 0f), new Vector2(-325f, 95f), new Vector2(106f, 106f));
            CreateActionButton(root.transform, "ui_btn_ultimate", MobileActionType.Ultimate, new Vector2(1f, 0f), new Vector2(-435f, 285f), new Vector2(112f, 112f));

            // Top-Right Pause (below Boss HP)
            CreateActionButton(root.transform, "ui_btn_pause", MobileActionType.Pause, new Vector2(1f, 1f), new Vector2(-60f, -155f), new Vector2(72f, 72f));
        }

        private static Image CreateMobileImg(Transform parent, string spriteName, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(spriteName);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            var tex = Resources.Load<Texture2D>($"UI/Mobile/{spriteName}");
            if (tex != null)
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            img.color = new Color(1f, 1f, 1f, 0.86f);
            return img;
        }

        private static void CreateActionButton(Transform parent, string spriteName, MobileActionType type, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = CreateMobileImg(parent, spriteName, anchor, anchor, pos, size);
            var btn = img.gameObject.AddComponent<MobileActionButton>();
            btn.actionType = type;
        }

        public static void SetJoystick(Vector2 value) => MoveVector = value;

        public static void SetActionState(MobileActionType action, bool pressed)
        {
            switch (action)
            {
                case MobileActionType.Jump:
                    if (pressed && !JumpHeld) _jumpDownFrame = Time.frameCount;
                    JumpHeld = pressed;
                    break;
                case MobileActionType.Shoot:
                    if (pressed && !ShootHeld) _shootDownFrame = Time.frameCount;
                    ShootHeld = pressed;
                    break;
                case MobileActionType.Cover:
                    CoverHeld = pressed;
                    break;
                case MobileActionType.Sword:
                    if (pressed) _swordDownFrame = Time.frameCount;
                    break;
                case MobileActionType.Dash:
                    if (pressed) _dashDownFrame = Time.frameCount;
                    break;
                case MobileActionType.Ultimate:
                    if (pressed) _ultimateDownFrame = Time.frameCount;
                    break;
                case MobileActionType.Pause:
                    if (pressed)
                    {
                        _pauseDownFrame = Time.frameCount;
                        Time.timeScale = Time.timeScale > 0.5f ? 0f : 1f;
                    }
                    break;
            }
        }
    }

    public class MobileVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float maxRadius = 72f;
        [Range(0f, 0.35f)] public float deadZone = 0.12f;

        private RectTransform _baseRect;

        private void Awake() => _baseRect = GetComponent<RectTransform>();

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _baseRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
                if (knob != null) knob.anchoredPosition = clamped;

                Vector2 normalized = clamped / maxRadius;
                if (normalized.magnitude < deadZone) normalized = Vector2.zero;
                MobileInputBridge.SetJoystick(normalized);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            MobileInputBridge.SetJoystick(Vector2.zero);
        }
    }

    public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public MobileActionType actionType;
        public float pressedScale = 0.9f;
        public Color pressedTint = new Color(0.75f, 0.9f, 1f, 1f);

        private Graphic _graphic;
        private Vector3 _initialScale;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _initialScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.localScale = _initialScale * pressedScale;
            if (_graphic != null) _graphic.color = pressedTint;
            MobileInputBridge.SetActionState(actionType, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = _initialScale;
            if (_graphic != null) _graphic.color = Color.white;
            MobileInputBridge.SetActionState(actionType, false);
        }
    }
}
