using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowRepairer
{
    public sealed class ShadowMaskSampler : MonoBehaviour
    {
        public Camera maskCamera;
        public RenderTexture shadowMask;
        public Camera observer;
        public Camera ScoreCamera => observer && observer.isActiveAndEnabled ? observer : maskCamera;
        public RenderTexture ScoreMask => ScoreCamera.targetTexture;
        public Texture2D targetMask { get; private set; }

        public event Action<int, MaskScore> Scored;
        public Texture2D Difference { get; private set; }
        public bool IsReady { get; private set; }

        private Texture2D readback;
        private bool[] targetForeground;
        private Color32[] differencePixels;
        private bool samplePending;
        private int pendingRevision;
        private bool sampled;

        public bool TryReadSight(Vector2 uv, out Color pixel)
        {
            pixel = default;
            if (!sampled || samplePending || ScoreCamera != observer || readback == null)
                return false;
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x*readback.width),0,readback.width-1);
            int y = Mathf.Clamp(Mathf.FloorToInt(uv.y*readback.height),0,readback.height-1);
            pixel = readback.GetPixel(x,y);
            return true;
        }

#if UNITY_EDITOR
        private bool capturePending;
#endif

        public void RequestSample(int revision)
        {
            pendingRevision = revision;
            samplePending = true;
        }

        private void OnEnable()
        {
            InitializeMasks();
            RenderPipelineManager.endCameraRendering += HandleCameraRendered;
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= HandleCameraRendered;
            IsReady = false;
            samplePending = false;
#if UNITY_EDITOR
            capturePending = false;
#endif
            targetForeground = null;
            differencePixels = null;

            Destroy(readback);
            Destroy(Difference);
            readback = null;
            Difference = null;
        }

        private void InitializeMasks()
        {
            if (maskCamera == null || shadowMask == null || maskCamera.targetTexture != shadowMask)
            {
                Debug.LogError("遮罩相机须输出到评分器所绑定的 RenderTexture。", this);
                return;
            }

            int width = shadowMask.width;
            int height = shadowMask.height;
            readback = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = "Shadow Mask Readback"
            };
            targetForeground = new bool[width * height];
            differencePixels = new Color32[width * height];
            Difference = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Shadow Mask Difference",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (targetMask != null)
                SetTarget(targetMask);
        }

        public void SetTarget(Texture2D target)
        {
            // A queued frame from the previous puzzle must never count toward this one.
            samplePending = false;
#if UNITY_EDITOR
            capturePending = false;
#endif
            IsReady = false;
            targetMask = target;
            sampled = false;
            if (readback == null || targetMask == null || !targetMask.isReadable ||
                targetMask.width != readback.width || targetMask.height != readback.height)
            {
                Debug.LogError("目标遮罩配置错误。请使用与 RenderTexture 同尺寸且开启 Read/Write 的 PNG。", this);
                return;
            }

            Color32[] targetPixels = targetMask.GetPixels32();
            bool hasForeground = false;
            for (int i = 0; i < targetPixels.Length; i++)
            {
                bool foreground = MaskSimilarity.IsForeground(targetPixels[i]);
                targetForeground[i] = foreground;
                hasForeground |= foreground;
            }

            if (!hasForeground)
            {
                Debug.LogError("目标遮罩配置错误。目标 PNG 没有白色前景。", this);
                return;
            }

            IsReady = true;
        }

        private void HandleCameraRendered(ScriptableRenderContext context, Camera camera)
        {
            if (camera != ScoreCamera || readback == null || !ScoreMask.IsCreated())
            {
                return;
            }

            bool shouldScore = samplePending && IsReady;
#if UNITY_EDITOR
            bool shouldCapture = capturePending;
            capturePending = false;
#else
            const bool shouldCapture = false;
#endif
            samplePending = false;
            if (!shouldScore && !shouldCapture)
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = ScoreMask;
                readback.ReadPixels(new Rect(0, 0, readback.width, readback.height), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
            }

#if UNITY_EDITOR
            if (shouldCapture)
            {
                SaveTargetMask();
            }
#endif

            if (shouldScore)
            {
                sampled = true;
                MaskScore score = MaskSimilarity.Evaluate(readback.GetPixelData<Color32>(0),
                    targetForeground, differencePixels);
                Difference.SetPixels32(differencePixels);
                Difference.Apply(false);
                Scored?.Invoke(pendingRevision, score);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("捕获当前姿态为目标遮罩")]
        private void CaptureTargetMask()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || readback == null || !maskCamera.isActiveAndEnabled)
            {
                Debug.LogWarning("请进入 Play 模式，并确认遮罩相机运行后再捕获。", this);
                return;
            }

            capturePending = true;
        }

        private void SaveTargetMask()
        {
            string directory = Application.persistentDataPath;
            string path = System.IO.Path.Combine(directory, (targetMask ? targetMask.name : "Target") + ".png");
            try
            {
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.WriteAllBytes(path, readback.EncodeToPNG());
                Debug.Log($"已捕获目标遮罩。{path}", this);
            }
            catch (System.IO.IOException exception)
            {
                Debug.LogError($"目标遮罩写入失败。{exception.Message}", this);
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogError($"目标遮罩写入失败。{exception.Message}", this);
            }
        }
#endif
    }
}
