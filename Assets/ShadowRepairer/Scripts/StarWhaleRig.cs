using UnityEngine;

namespace ShadowRepairer
{
    // The lamp sees only the two casters. The eye sees their projection on the
    // paper and two nearer cutouts. The reference glass is never in either mask.
    public sealed class StarWhaleRig : MonoBehaviour
    {
        public Camera eye;
        public MeshCollider body, flukes, wave;
        public AudioClip align;
        public Vector2Int Stop { get; private set; }
        public Vector2 Position { get; private set; }
        private Vector2 from;
        public bool Aligned => Stop == new Vector2Int(-2,-2);

        public static void Frustum(Camera camera, Vector3 at, float z, float halfWidth, float halfHeight)
        {
            camera.transform.SetPositionAndRotation(at, Quaternion.identity);
            float scale = camera.nearClipPlane / (z-at.z);
            float dy = 2.5f-at.y;
            camera.projectionMatrix = Matrix4x4.Frustum((-halfWidth-at.x)*scale, (halfWidth-at.x)*scale,
                (dy-halfHeight)*scale, (dy+halfHeight)*scale, camera.nearClipPlane, camera.farClipPlane);
        }

        public void SetView(Vector2Int stop)
        {
            Stop = stop;
            from = stop;
            AnimateView(1f);
        }

        public bool BeginMove(Vector2Int change)
        {
            var next = Stop + change;
            if (Mathf.Abs(change.x)+Mathf.Abs(change.y) != 1 || Mathf.Abs(next.x)>2 || Mathf.Abs(next.y)>2)
                return false;
            from = Stop;
            Stop = next;
            return true;
        }

        public void AnimateView(float t)
        {
            Position = Vector2.Lerp(from,Stop,Mathf.SmoothStep(0,1,t));
            var pos = new Vector3(.375f*Position.x,2.5f+.28125f*Position.y,1f);
            Frustum(eye, pos, 4f, 1.5f, 1.5f);
        }

        public void FitWindow(Camera main, float intro = 1f)
        {
            float aspect = main.aspect;
            float half = Mathf.Max(aspect<1.12f ? 2.46f : 2.25f, 2.56f/aspect);
            Vector3 entry = new Vector3(.62f,2.8f,.72f);
            Frustum(main, Vector3.Lerp(entry,eye.transform.position,intro),4f,half*aspect,half);
        }

        // Project a click through the glass onto the paper, then trace toward
        // the paper from the lamp to distinguish the two overlapping shadows.
        public int Pick(Ray sight, Vector3 lamp, int selected, ShadowMaskSampler sampler)
        {
            if (sight.direction.z <= 0) return -1;
            Vector3 At(float z) => sight.GetPoint((z-sight.origin.z)/sight.direction.z);
            var glass = At(4f);
            if (Mathf.Abs(glass.x)>1.5f || Mathf.Abs(glass.y-2.5f)>1.5f) return -1;
            var lightRay = new Ray(lamp,At(5f)-lamp);
            bool water = wave.Raycast(sight,out _,10);
            bool head = body.Raycast(lightRay,out _,12);
            bool tail = flukes.Raycast(lightRay,out _,12);
            if ((selected==2 && water)||(selected==0 && head)||(selected==1 && tail)) return selected;
            // Thin edges are rasterized at pixel centres. Resolve any ambiguity at
            // those edges from the last matching readback, without another GPU sync.
            var uv = new Vector2(.5f+glass.x/3f,.5f+(glass.y-2.5f)/3f);
            if (sampler.TryReadSight(uv,out var pixel))
            {
                if (pixel.r<.5f || pixel.b>.5f) return -1;
                return pixel.g>.8f ? 0 : pixel.g>.25f ? 1 : 2;
            }
            return water ? 2 : head ? 0 : tail ? 1 : -1;
        }
    }
}
