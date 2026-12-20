using UnityEngine;

namespace ShadowRepairer
{
    public sealed class UnlockSequence : MonoBehaviour
    {
        public Renderer panel;
        public Transform keyhole;
        public Light lockLight;
        public Light overhead;
        public AudioSource sounds;
        public AudioClip unlockChime;
        public AudioClip flightChime;
        public AudioClip harborChime, beaconChime;
        public Texture2D boatMask, whaleMask, beaconMask, keyMask;
        public AudioClip whaleChime;
        private const float WhaleDuration = 4.6f;
        private const float BeaconDuration = 4f;
        public Texture2D swallowMask;
        private const float SailingDuration = 3.6f;
        private static readonly int Departure = Shader.PropertyToID("_Depart");

        private const float KeyDuration = 1.3f;
        private const float FlightDuration = 2.75f;
        private const float FlightChimeDelay = 0.25f;
        private static readonly int Unlock = Shader.PropertyToID("_Unlock");
        private static readonly int Glow = Shader.PropertyToID("_Glow");
        private static readonly int Level = Shader.PropertyToID("_Level");
        private static readonly int TargetMask = Shader.PropertyToID("_TargetMask");
        private static readonly int TargetTexelSize = Shader.PropertyToID("_TargetMask_TexelSize");

        private int levelIndex;
        private float time;
        private bool playedChime;
        private MaterialPropertyBlock panelData;

        public void SetLevel(int levelIndex, Texture2D targetMask, RenderTexture current)
        {
            this.levelIndex = levelIndex;
            PreparePanelData();
            Texture mask = targetMask != null ? targetMask : panel.sharedMaterial?.GetTexture(TargetMask);
            if (mask == null)
                mask = Texture2D.blackTexture;

            panelData.SetTexture(TargetMask, mask);
            panelData.SetTexture("_CurrentMask",current);
            if (whaleMask) panelData.SetTexture("_Whale",whaleMask);
            if (beaconMask) panelData.SetTexture("_Beacon",beaconMask);
            if (keyMask) panelData.SetTexture("_Key",keyMask);
            panelData.SetTexture("_Swallow", swallowMask);
            if (boatMask) panelData.SetTexture("_Boat", boatMask);
            panelData.SetVector(TargetTexelSize, new Vector4(1f / mask.width, 1f / mask.height, mask.width, mask.height));
        }

        public void StarTrail(Vector2 delta)
        {
            panelData.SetVector("_Trail",new Vector4(delta.x*8f/256,delta.y*6f/256,0,0));
            panel.SetPropertyBlock(panelData);
        }

        public void SelectWhalePart(int piece)
        {
            panelData.SetFloat("_Part",piece);
            panel.SetPropertyBlock(panelData);
        }

        public void SlideRim(float brightness)
        {
            panelData.SetFloat("_SlideRim", brightness);
            panel.SetPropertyBlock(panelData);
        }

        public void Depart(float fraction)
        {
            panelData.SetFloat(Departure, fraction);
            panel.SetPropertyBlock(panelData);
        }

        public void ResetSequence()
        {
            time = 0f;
            playedChime = false;
            panelData.SetFloat(Departure, 0f);
            panelData.SetVector("_Trail",Vector4.zero);
            panelData.SetFloat("_SlideRim", 0f);
            Apply(0f);
        }

        public void Begin()
        {
            time = 0f;
            playedChime = false;
        }

        public bool Advance(float seconds)
        {
            time += seconds;
            bool isFlight = levelIndex == 1;
            float progress = Mathf.Clamp01(time / (levelIndex == 4 ? WhaleDuration : levelIndex == 3 ? BeaconDuration : levelIndex == 2 ? SailingDuration : isFlight ? FlightDuration : KeyDuration));
            float cueTime = levelIndex >= 2 ? 0f : isFlight ? FlightChimeDelay : KeyDuration * 0.76f;
            if (time >= cueTime && !playedChime)
            {
                playedChime = true;
                AudioClip cue = levelIndex == 4 ? whaleChime : levelIndex == 3 ? beaconChime : levelIndex == 2 ? harborChime : isFlight ? flightChime : unlockChime;
                if (sounds != null && cue != null)
                    sounds.PlayOneShot(cue);
            }
            Apply(progress);
            return progress >= 1f;
        }

        private void Apply(float progress)
        {
            PreparePanelData();
            bool isFlight = levelIndex == 1;
            float glow = isFlight
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0.83f, progress))
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1f, progress));
            panelData.SetFloat(Level, levelIndex);
            panelData.SetFloat(Unlock, progress);
            panelData.SetFloat(Glow, glow);
            panel.SetPropertyBlock(panelData);

            float lockProgress = levelIndex == 0 ? glow : 0f;
            if (keyhole != null)
                keyhole.localRotation = Quaternion.Euler(0f, 0f, -90f * lockProgress);
            if (lockLight != null)
                lockLight.intensity = 1.4f * lockProgress;
            if (overhead != null)
                overhead.intensity = levelIndex == 4 ? Mathf.Lerp(12f,26f,progress) :
                    levelIndex == 3 ? Mathf.Lerp(9f, 29f, Mathf.SmoothStep(0f,1f,progress*2.5f)) :
                    levelIndex == 2 ? Mathf.Lerp(7f, 24f, progress) :
                    isFlight ? Mathf.Lerp(9f, 32f, glow) : Mathf.Lerp(1.2f, 36f, glow);
        }

        private void PreparePanelData()
        {
            if (panelData != null)
                return;

            panelData = new MaterialPropertyBlock();
            panel.GetPropertyBlock(panelData);
        }
    }
}
