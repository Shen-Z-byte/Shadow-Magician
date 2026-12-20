using System.Collections.Generic;
using UnityEngine;

namespace ShadowRepairer.Editor
{
    // Control points in Docs/MoonlitSail/MoonlitSail.svg, origin at the top left.
    internal static class MoonlitGeometry
    {
        private static Vector2 Wall(Vector2 pixel) => new((pixel.x - 128f) / 64f, (128f - pixel.y) / 64f);
        internal static Vector3 Pivot(float x, float y, float z) =>
            SwallowGeometry.Pivot(Wall(new Vector2(x, y)), z);

        private static Vector2 Cubic(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float v = 1 - t;
            return v*v*v*a + 3*v*v*t*b + 3*v*t*t*c + t*t*t*d;
        }

        private static Vector2 Crescent(float radius, float t)
        {
            float angle = Mathf.Asin(22f / radius);
            float phi = Mathf.Lerp(-angle, angle - 2*Mathf.PI, t);
            return new Vector2(85f - Mathf.Sqrt(radius*radius - 484f), 58f)
                   + radius * new Vector2(Mathf.Cos(phi), Mathf.Sin(phi));
        }

        // Both edges start at the peak and end at the inside corner.
        private static Vector2 Sail(bool main, float t)
        {
            Vector2 tip = main ? new(143,26) : new(145,84);
            Vector2 corner = main ? new(40,178) : new(211,164);
            if (t <= .75f)
                return main ? Cubic(tip, new(111,63), new(68,117), corner, t/.75f)
                            : Cubic(tip, new(155,115), new(188,137), corner, t/.75f);
            float u = (t - .75f)*4f;
            Vector2 control = main ? new(76,173) : new(165,169);
            Vector2 end = main ? new(117,181) : new(129,181);
            return Vector2.Lerp(Vector2.Lerp(corner,control,u), Vector2.Lerp(control,end,u), u);
        }

        internal static Mesh Create(int part, Vector3 pivot)
        {
            const int count = 48;
            var strip = new EnamelLoft.Section[count+1];
            for (int i = 0; i <= count; ++i)
            {
                // Leave a small end face for the collider at pointed tips.
                float t = Mathf.Clamp((float)i/count, .003f, .997f);
                Vector2 a, b;
                switch (part)
                {
                    case 0:
                        a = Crescent(30f, t);
                        b = Crescent(24.7f, t);
                        break;
                    case 1:
                        a = Sail(true, t);
                        b = Vector2.Lerp(new(143,26), new(117,181), t);
                        break;
                    case 2:
                        if (t < .25f) a = Cubic(new(22,188), new(36,204), new(49,219), new(72,219), t*4);
                        else if (t < .75f) a = Vector2.Lerp(new(72,219),new(175,219), (t-.25f)*2);
                        else a = Cubic(new(175,219), new(204,216), new(213,190), new(235,159), (t-.75f)*4);
                        b = Cubic(new(22,188), new(118,193), new(189,189), new(235,159), t);
                        break;
                    default:
                        a = Vector2.Lerp(new(145,84), new(129,181), t);
                        b = Sail(false, t);
                        break;
                }
                strip[i] = new EnamelLoft.Section(Wall(a), Wall(b), t);
            }
            return EnamelLoft.Create("Moonlit", part, pivot, new List<EnamelLoft.Section[]> { strip });
        }
    }
}
