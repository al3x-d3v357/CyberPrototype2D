using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberPrototype.DragonBones
{
    public class DragonBonesArmaturePlayer : MonoBehaviour
    {
        [Header("DragonBones Resources")]
        public string resourceFolder = "DragonBones/PersonagemCibernetica";
        public string characterName = "PersonagemCibernetica";
        public float pixelsPerUnit = 360f;
        public int sortingOrderBase = 100;

        [Header("Playback")]
        public string defaultAnimation = "idle";
        public float playbackSpeed = 1f;

        public string CurrentAnimation { get; private set; }
        public float BlendWeight { get; private set; }
        public bool IsPlayingOneShot { get; private set; }
        public event Action<string> OnAnimationComplete;

        private class BoneNode
        {
            public string Name;
            public Transform Transform;
            public Vector2 RestPos;
            public float RestRot;
            public Vector2 RestScale = Vector2.one;
        }

        private class SlotNode
        {
            public string Name;
            public string ParentBone;
            public SpriteRenderer Renderer;
            public int DefaultDisplayIndex;
            public List<DisplayEntry> Displays = new List<DisplayEntry>();
        }

        private class DisplayEntry
        {
            public string Name;
            public Sprite Sprite;
            public Vector2 Offset;
        }

        private class BoneTimeline
        {
            public string BoneName;
            public List<KeyFrame> TranslateFrames = new List<KeyFrame>();
            public List<KeyFrame> RotateFrames = new List<KeyFrame>();
            public List<KeyFrame> ScaleFrames = new List<KeyFrame>();
        }

        private class SlotTimeline
        {
            public string SlotName;
            public List<DisplayKeyFrame> DisplayFrames = new List<DisplayKeyFrame>();
        }

        private struct KeyFrame
        {
            public float StartFrame;
            public float Duration;
            public bool Tween;
            public float X;
            public float Y;
            public float Value;
        }

        private struct DisplayKeyFrame
        {
            public float StartFrame;
            public float Duration;
            public int Value;
        }

        private class AnimClip
        {
            public string Name;
            public int Duration;
            public int PlayTimes;
            public Dictionary<string, BoneTimeline> Bones = new Dictionary<string, BoneTimeline>();
            public Dictionary<string, SlotTimeline> Slots = new Dictionary<string, SlotTimeline>();
        }

        private float _frameRate = 30f;
        private readonly Dictionary<string, BoneNode> _bones = new Dictionary<string, BoneNode>();
        private readonly List<BoneNode> _boneOrder = new List<BoneNode>();
        private readonly Dictionary<string, SlotNode> _slots = new Dictionary<string, SlotNode>();
        private readonly List<SlotNode> _slotOrder = new List<SlotNode>();
        private readonly Dictionary<string, AnimClip> _animations = new Dictionary<string, AnimClip>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        private AnimClip _activeClip;
        private AnimClip _blendClip;
        private float _currentFrame;
        private float _blendFrame;
        private int _overridePlayTimes = -1;
        private bool _built;

        private void Start()
        {
            BuildIfNeeded();
        }

        public void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;

            var skeAsset = Resources.Load<TextAsset>($"{resourceFolder}/{characterName}_ske");
            var texJsonAsset = Resources.Load<TextAsset>($"{resourceFolder}/{characterName}_tex");
            var texPng = Resources.Load<Texture2D>($"{resourceFolder}/{characterName}_tex");

            if (skeAsset == null || texJsonAsset == null || texPng == null)
            {
                Debug.LogError($"[DragonBones] Assets not found in Resources/{resourceFolder}/{characterName}_*");
                return;
            }

            LoadSprites(texJsonAsset.text, texPng);
            LoadSkeleton(skeAsset.text);

            if (!string.IsNullOrEmpty(defaultAnimation) && _animations.ContainsKey(defaultAnimation))
                Play(defaultAnimation, true);
        }

        private void LoadSprites(string texJson, Texture2D tex)
        {
            var root = SimpleJson.Deserialize(texJson) as Dictionary<string, object>;
            if (root == null || !root.TryGetValue("SubTexture", out var subObj)) return;
            var subs = subObj as List<object>;
            if (subs == null) return;

            foreach (var item in subs)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                string name = d["name"].ToString();
                float x = GetFloat(d, "x");
                float y = GetFloat(d, "y");
                float w = GetFloat(d, "width");
                float h = GetFloat(d, "height");

                // Unity Texture2D y=0 is bottom, DragonBones y=0 is top
                float unityY = tex.height - y - h;
                var rect = new Rect(x, unityY, w, h);
                var sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
                sprite.name = name;
                _sprites[name] = sprite;
            }
        }

        private void LoadSkeleton(string skeJson)
        {
            var root = SimpleJson.Deserialize(skeJson) as Dictionary<string, object>;
            if (root == null) return;

            var armatures = root["armature"] as List<object>;
            if (armatures == null || armatures.Count == 0) return;

            var arm = armatures[0] as Dictionary<string, object>;
            _frameRate = GetFloat(arm, "frameRate", 30f);

            // 1. Bones
            var bonesList = arm["bone"] as List<object>;
            foreach (var bObj in bonesList)
            {
                var bd = bObj as Dictionary<string, object>;
                string name = bd["name"].ToString();
                string parent = bd.TryGetValue("parent", out var pObj) ? pObj?.ToString() : null;

                Vector2 restPos = Vector2.zero;
                float restRot = 0f;
                if (bd.TryGetValue("transform", out var trObj) && trObj is Dictionary<string, object> tr)
                {
                    restPos = new Vector2(GetFloat(tr, "x") / pixelsPerUnit, -GetFloat(tr, "y") / pixelsPerUnit);
                    restRot = -GetFloat(tr, "skX");
                    if (tr.ContainsKey("rot")) restRot = -GetFloat(tr, "rot");
                }

                var go = new GameObject(name);
                Transform parentTf = (!string.IsNullOrEmpty(parent) && _bones.TryGetValue(parent, out var pNode))
                    ? pNode.Transform
                    : transform;

                go.transform.SetParent(parentTf, false);
                go.transform.localPosition = new Vector3(restPos.x, restPos.y, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, restRot);

                var node = new BoneNode
                {
                    Name = name,
                    Transform = go.transform,
                    RestPos = restPos,
                    RestRot = restRot,
                };
                _bones[name] = node;
                _boneOrder.Add(node);
            }

            // 2. Slots
            var slotsList = arm["slot"] as List<object>;
            for (int i = 0; i < slotsList.Count; i++)
            {
                var sd = slotsList[i] as Dictionary<string, object>;
                string name = sd["name"].ToString();
                string parent = sd["parent"].ToString();
                int displayIdx = sd.ContainsKey("displayIndex") ? (int)GetFloat(sd, "displayIndex") : 0;

                var go = new GameObject($"slot_{name}");
                if (_bones.TryGetValue(parent, out var bNode))
                    go.transform.SetParent(bNode.Transform, false);
                else
                    go.transform.SetParent(transform, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrderBase + i;

                var slot = new SlotNode
                {
                    Name = name,
                    ParentBone = parent,
                    Renderer = sr,
                    DefaultDisplayIndex = displayIdx,
                };
                _slots[name] = slot;
                _slotOrder.Add(slot);
            }

            // 3. Skins
            if (arm.TryGetValue("skin", out var skinObj) && skinObj is List<object> skins && skins.Count > 0)
            {
                var skin0 = skins[0] as Dictionary<string, object>;
                var skinSlots = skin0["slot"] as List<object>;
                foreach (var ssObj in skinSlots)
                {
                    var ssd = ssObj as Dictionary<string, object>;
                    string sName = ssd["name"].ToString();
                    if (!_slots.TryGetValue(sName, out var slot)) continue;

                    var displays = ssd["display"] as List<object>;
                    foreach (var dObj in displays)
                    {
                        var dd = dObj as Dictionary<string, object>;
                        string dName = dd["name"].ToString();
                        Vector2 offset = Vector2.zero;
                        if (dd.TryGetValue("transform", out var dtObj) && dtObj is Dictionary<string, object> dt)
                        {
                            offset = new Vector2(GetFloat(dt, "x") / pixelsPerUnit, -GetFloat(dt, "y") / pixelsPerUnit);
                        }
                        _sprites.TryGetValue(dName, out var sprite);
                        slot.Displays.Add(new DisplayEntry { Name = dName, Sprite = sprite, Offset = offset });
                    }
                    ApplySlotDisplay(slot, slot.DefaultDisplayIndex);
                }
            }

            // 4. Animations
            if (arm.TryGetValue("animation", out var animObj) && animObj is List<object> anims)
            {
                foreach (var aObj in anims)
                {
                    var ad = aObj as Dictionary<string, object>;
                    var clip = ParseAnimation(ad);
                    _animations[clip.Name] = clip;
                }
            }
        }

        private AnimClip ParseAnimation(Dictionary<string, object> ad)
        {
            var clip = new AnimClip
            {
                Name = ad["name"].ToString(),
                Duration = Mathf.Max(1, (int)GetFloat(ad, "duration", 1f)),
                PlayTimes = ad.ContainsKey("playTimes") ? (int)GetFloat(ad, "playTimes") : 0,
            };

            if (ad.TryGetValue("bone", out var bObj) && bObj is List<object> bList)
            {
                foreach (var item in bList)
                {
                    var bd = item as Dictionary<string, object>;
                    var bt = new BoneTimeline { BoneName = bd["name"].ToString() };

                    if (bd.TryGetValue("translateFrame", out var tfObj) && tfObj is List<object> tfList)
                        ParseVectorFrames(tfList, bt.TranslateFrames, 1f / pixelsPerUnit, -1f / pixelsPerUnit, 0f);

                    if (bd.TryGetValue("rotateFrame", out var rfObj) && rfObj is List<object> rfList)
                        ParseRotateFrames(rfList, bt.RotateFrames);

                    if (bd.TryGetValue("scaleFrame", out var sfObj) && sfObj is List<object> sfList)
                        ParseVectorFrames(sfList, bt.ScaleFrames, 1f, 1f, 1f);

                    clip.Bones[bt.BoneName] = bt;
                }
            }

            if (ad.TryGetValue("slot", out var sObj) && sObj is List<object> sList)
            {
                foreach (var item in sList)
                {
                    var sd = item as Dictionary<string, object>;
                    var st = new SlotTimeline { SlotName = sd["name"].ToString() };
                    if (sd.TryGetValue("displayFrame", out var dfObj) && dfObj is List<object> dfList)
                    {
                        float t = 0f;
                        foreach (var dfItem in dfList)
                        {
                            var dd = dfItem as Dictionary<string, object>;
                            float dur = GetFloat(dd, "duration");
                            int val = dd.ContainsKey("value") ? (int)GetFloat(dd, "value") : 0;
                            st.DisplayFrames.Add(new DisplayKeyFrame { StartFrame = t, Duration = dur, Value = val });
                            t += dur;
                        }
                    }
                    clip.Slots[st.SlotName] = st;
                }
            }

            return clip;
        }

        private static void ParseVectorFrames(List<object> list, List<KeyFrame> dest, float sx, float sy, float defVal)
        {
            float t = 0f;
            foreach (var item in list)
            {
                var d = item as Dictionary<string, object>;
                float dur = GetFloat(d, "duration");
                bool tween = d.ContainsKey("tweenEasing");
                dest.Add(new KeyFrame
                {
                    StartFrame = t,
                    Duration = dur,
                    Tween = tween,
                    X = GetFloat(d, "x", defVal) * sx,
                    Y = GetFloat(d, "y", defVal) * sy,
                });
                t += dur;
            }
        }

        private static void ParseRotateFrames(List<object> list, List<KeyFrame> dest)
        {
            float t = 0f;
            foreach (var item in list)
            {
                var d = item as Dictionary<string, object>;
                float dur = GetFloat(d, "duration");
                bool tween = d.ContainsKey("tweenEasing");
                dest.Add(new KeyFrame
                {
                    StartFrame = t,
                    Duration = dur,
                    Tween = tween,
                    Value = -GetFloat(d, "rotate"),
                });
                t += dur;
            }
        }

        public bool HasAnimation(string animName) => _animations.ContainsKey(animName);

        public Transform GetBoneTransform(string boneName)
        {
            BuildIfNeeded();
            return _bones.TryGetValue(boneName, out var node) ? node.Transform : null;
        }

        public IEnumerable<string> GetAnimationNames() => _animations.Keys;

        public void Play(string animName, bool restart = false, int overridePlayTimes = -1)
        {
            BuildIfNeeded();
            if (!_animations.TryGetValue(animName, out var clip)) return;
            if (!restart && _activeClip == clip && _blendClip == null && _overridePlayTimes == overridePlayTimes) return;

            _activeClip = clip;
            _blendClip = null;
            _overridePlayTimes = overridePlayTimes;
            BlendWeight = 0f;
            CurrentAnimation = animName;
            int effectivePlayTimes = overridePlayTimes >= 0 ? overridePlayTimes : clip.PlayTimes;
            IsPlayingOneShot = effectivePlayTimes > 0;
            if (restart || CurrentAnimation != animName)
                _currentFrame = 0f;
        }

        /// <summary>
        /// Blends two looping locomotion animations (e.g. walk and run) smoothly based on analog stick pressure.
        /// </summary>
        public void PlayBlended(string baseAnim, string targetAnim, float weight)
        {
            BuildIfNeeded();
            if (!_animations.TryGetValue(baseAnim, out var a)) return;
            if (!_animations.TryGetValue(targetAnim, out var b))
            {
                Play(baseAnim);
                return;
            }

            IsPlayingOneShot = false;
            BlendWeight = Mathf.Clamp01(weight);
            if (_activeClip != a || _blendClip != b)
            {
                float norm = (_activeClip != null && _activeClip.Duration > 0) ? (_currentFrame / _activeClip.Duration) : 0f;
                _activeClip = a;
                _blendClip = b;
                _currentFrame = norm * a.Duration;
                _blendFrame = norm * b.Duration;
                CurrentAnimation = BlendWeight > 0.5f ? targetAnim : baseAnim;
            }
        }

        private void Update()
        {
            if (_activeClip == null) return;

            float deltaFrames = Time.deltaTime * _frameRate * playbackSpeed;
            _currentFrame += deltaFrames;

            if (_blendClip != null)
            {
                float norm = (_currentFrame % _activeClip.Duration) / _activeClip.Duration;
                _currentFrame %= _activeClip.Duration;
                _blendFrame = norm * _blendClip.Duration;
                SampleBlended(_activeClip, _currentFrame, _blendClip, _blendFrame, BlendWeight);
                return;
            }

            int effectivePlayTimes = _overridePlayTimes >= 0 ? _overridePlayTimes : _activeClip.PlayTimes;
            if (effectivePlayTimes == 0)
            {
                _currentFrame %= _activeClip.Duration;
            }
            else if (_currentFrame >= _activeClip.Duration)
            {
                _currentFrame = _activeClip.Duration;
                SampleSingle(_activeClip, _currentFrame);
                if (IsPlayingOneShot)
                {
                    IsPlayingOneShot = false;
                    string finished = _activeClip.Name;
                    OnAnimationComplete?.Invoke(finished);
                }
                return;
            }

            SampleSingle(_activeClip, _currentFrame);
        }

        private void SampleSingle(AnimClip clip, float frame)
        {
            foreach (var bone in _boneOrder)
            {
                Vector2 pos = bone.RestPos;
                float rot = bone.RestRot;
                Vector2 scale = bone.RestScale;

                if (clip.Bones.TryGetValue(bone.Name, out var bt))
                {
                    if (bt.TranslateFrames.Count > 0)
                    {
                        var off = EvalVec(bt.TranslateFrames, frame, Vector2.zero);
                        pos += off;
                    }
                    if (bt.RotateFrames.Count > 0)
                    {
                        rot += EvalRot(bt.RotateFrames, frame);
                    }
                    if (bt.ScaleFrames.Count > 0)
                    {
                        scale = EvalVec(bt.ScaleFrames, frame, Vector2.one);
                    }
                }

                bone.Transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                bone.Transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                bone.Transform.localScale = new Vector3(scale.x, scale.y, 1f);
            }

            foreach (var slot in _slotOrder)
            {
                int dispIdx = slot.DefaultDisplayIndex;
                if (clip.Slots.TryGetValue(slot.Name, out var st) && st.DisplayFrames.Count > 0)
                {
                    dispIdx = EvalDisplay(st.DisplayFrames, frame);
                }
                ApplySlotDisplay(slot, dispIdx);
            }
        }

        private void SampleBlended(AnimClip clipA, float frameA, AnimClip clipB, float frameB, float w)
        {
            foreach (var bone in _boneOrder)
            {
                Vector2 posA = bone.RestPos, posB = bone.RestPos;
                float rotA = bone.RestRot, rotB = bone.RestRot;

                if (clipA.Bones.TryGetValue(bone.Name, out var btA))
                {
                    if (btA.TranslateFrames.Count > 0) posA += EvalVec(btA.TranslateFrames, frameA, Vector2.zero);
                    if (btA.RotateFrames.Count > 0) rotA += EvalRot(btA.RotateFrames, frameA);
                }
                if (clipB.Bones.TryGetValue(bone.Name, out var btB))
                {
                    if (btB.TranslateFrames.Count > 0) posB += EvalVec(btB.TranslateFrames, frameB, Vector2.zero);
                    if (btB.RotateFrames.Count > 0) rotB += EvalRot(btB.RotateFrames, frameB);
                }

                Vector2 pos = Vector2.Lerp(posA, posB, w);
                float rot = Mathf.LerpAngle(rotA, rotB, w);

                bone.Transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                bone.Transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                bone.Transform.localScale = Vector3.one;
            }

            foreach (var slot in _slotOrder)
                ApplySlotDisplay(slot, slot.DefaultDisplayIndex);
        }

        private static void ApplySlotDisplay(SlotNode slot, int index)
        {
            if (index < 0 || index >= slot.Displays.Count)
            {
                slot.Renderer.enabled = false;
                return;
            }
            var disp = slot.Displays[index];
            slot.Renderer.enabled = disp.Sprite != null;
            slot.Renderer.sprite = disp.Sprite;
            slot.Renderer.transform.localPosition = new Vector3(disp.Offset.x, disp.Offset.y, 0f);
        }

        private static Vector2 EvalVec(List<KeyFrame> frames, float f, Vector2 fallback)
        {
            if (frames.Count == 0) return fallback;
            for (int i = 0; i < frames.Count - 1; i++)
            {
                var cur = frames[i];
                var nxt = frames[i + 1];
                if (f >= cur.StartFrame && f <= cur.StartFrame + cur.Duration)
                {
                    if (!cur.Tween || cur.Duration <= 0f) return new Vector2(cur.X, cur.Y);
                    float t = (f - cur.StartFrame) / cur.Duration;
                    return Vector2.Lerp(new Vector2(cur.X, cur.Y), new Vector2(nxt.X, nxt.Y), t);
                }
            }
            var last = frames[frames.Count - 1];
            return new Vector2(last.X, last.Y);
        }

        private static float EvalRot(List<KeyFrame> frames, float f)
        {
            if (frames.Count == 0) return 0f;
            for (int i = 0; i < frames.Count - 1; i++)
            {
                var cur = frames[i];
                var nxt = frames[i + 1];
                if (f >= cur.StartFrame && f <= cur.StartFrame + cur.Duration)
                {
                    if (!cur.Tween || cur.Duration <= 0f) return cur.Value;
                    float t = (f - cur.StartFrame) / cur.Duration;
                    return Mathf.Lerp(cur.Value, nxt.Value, t);
                }
            }
            return frames[frames.Count - 1].Value;
        }

        private static int EvalDisplay(List<DisplayKeyFrame> frames, float f)
        {
            for (int i = 0; i < frames.Count - 1; i++)
            {
                var cur = frames[i];
                if (f >= cur.StartFrame && f < cur.StartFrame + cur.Duration)
                    return cur.Value;
            }
            return frames[frames.Count - 1].Value;
        }

        private static float GetFloat(Dictionary<string, object> dict, string key, float defaultVal = 0f)
        {
            if (!dict.TryGetValue(key, out var val) || val == null) return defaultVal;
            return Convert.ToSingle(val);
        }
    }
}
