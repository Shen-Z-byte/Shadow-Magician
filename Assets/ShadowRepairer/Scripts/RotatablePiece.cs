using UnityEngine;

namespace ShadowRepairer
{
    public sealed class RotatablePiece : MonoBehaviour
    {
        public enum Motion { Spin, Slide, LimitedSpin, Lamp }
        public Motion motion;
        public float railStart, railPitch;
        public bool Slides => motion == Motion.Slide;
        public int limit = 10;
        public float degrees = 5f;
        public bool IsLamp => motion == Motion.Lamp;
        public int LastStep => Slides || IsLamp ? 8 : motion == Motion.LimitedSpin ? limit : 23;
        public float Angle => (DisplayStep - limit * .5f) * degrees;
        public float DisplayStep { get; private set; }
        public bool CanMove(int direction) => motion == Motion.Spin ||
            (Step + direction >= 0 && Step + direction <= LastStep);

        public Vector3 localAxis = Vector3.forward;
        [Range(0, 23)] public int initialStep;
        public Renderer[] surfaces;
        public GameObject selectionLight;

        public int Step { get; private set; }
        private int start, delta;
        private MaterialPropertyBlock properties;

        public void SetSelected(bool selected)
        {
            if (selectionLight) selectionLight.SetActive(selected);
            properties ??= new MaterialPropertyBlock();
            properties.SetFloat("_Selected", selected ? 1f : 0f);
            foreach (Renderer surface in surfaces)
                surface.SetPropertyBlock(properties);
        }

        public void SetStep(int step)
        {
            Step = Normalize(step);
            ApplyPose(Step);
        }

        public void BeginTurn(int direction)
        {
            start = Step;
            delta = CanMove(direction) ? direction : 0;
            Step = Normalize(start + delta);
        }

        public void AnimateTurn(float fraction)
        {
            float eased = Mathf.SmoothStep(0f, 1f, fraction);
            ApplyPose(fraction >= 1f ? Step : start + delta * eased);
        }

        private int Normalize(int step) => motion == Motion.Spin
            ? (step % 24 + 24) % 24 : Mathf.Clamp(step, 0, LastStep);

        private void ApplyPose(float step)
        {
            DisplayStep = step;
            if (Slides || IsLamp)
            {
                Vector3 position = transform.localPosition;
                if (IsLamp) position.x = railStart + railPitch * step;
                else position.z = railStart + railPitch * step;
                transform.localPosition = position;
                return;
            }
            float angle = motion == Motion.LimitedSpin ? Angle : 15f * step;
            transform.localRotation = Quaternion.AngleAxis(angle, localAxis);
        }
    }
}
