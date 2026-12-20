using System.Collections.Generic;
using UnityEngine;

namespace ShadowRepairer.Editor
{
    // Stations use the 256px design grid, top left origin. Only the solved pose
    // is back-projected. Sliding never touches the mesh or its scale.
    internal static class BeaconGeometry
    {
        static Vector2 Wall(float x, float y) => new Vector2(x - 128, 128 - y) / 64f;
        internal static Vector3 Pivot(float y, float z) => SwallowGeometry.Pivot(Wall(128, y), z);

        internal static Mesh Create(int part, Vector3 pivot)
        {
            var strips = new List<EnamelLoft.Section[]>();
            void Strip(bool vertical, params (float at, float lo, float hi)[] rows)
            {
                var profile = new EnamelLoft.Section[rows.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    var r = rows[i];
                    var a = vertical ? Wall(r.lo,r.at) : Wall(r.at,r.hi);
                    var b = vertical ? Wall(r.hi,r.at) : Wall(r.at,r.lo);
                    profile[i] = new EnamelLoft.Section(a,b,Mathf.InverseLerp(rows[0].at,rows[rows.Length-1].at,r.at));
                }
                strips.Add(profile);
            }

            if (part == 0)
            {
                Strip(true,(21.7f,127.5f,128.5f),(22.5f,125,131),(25,122.6f,133.4f),
                    (28,122,134),(31,123,133),(36,123,133),(59,96,160));
                Strip(true,(59,106,114),(84,106,114));
                Strip(true,(59,142,150),(84,142,150));
                Strip(true,(84,93,163),(92,93,163),(97,104,152));
            }
            else if (part == 1)
            {
                // Two jambs around each aperture keep the window and door genuinely open.
                float Left(float y) => 109 - (y-96)*14/92;
                float Right(float y) => 256-Left(y);
                Strip(true,(95,Left(95),Right(95)),(111,Left(111),Right(111)));
                Strip(true,(111,Left(111),143),(126,Left(126),111),(142,Left(142),109));
                Strip(true,(111,143,Right(111)),(124,145,Right(124)),(142,109,Right(142)));
                Strip(true,(142,Left(142),Right(142)),(161,Left(161),Right(161)));
                var left = new List<(float,float,float)>();
                var right = new List<(float,float,float)>();
                for (int i = 0; i <= 10; i++)
                {
                    float angle = i * Mathf.PI / 20;
                    float y = 171-10*Mathf.Cos(angle), w = 10*Mathf.Sin(angle);
                    left.Add((y,Left(y),128-w));
                    right.Add((y,128+w,Right(y)));
                }
                left.Add((188,95,118));
                right.Add((188,138,161));
                Strip(true,left.ToArray());
                Strip(true,right.ToArray());
            }
            else if (part == 2)
            {
                Strip(false,(26,214,214.3f),(45,202,217),(57,203,218),(72,186,218.5f),
                    (87,190,218),(91,182,217.5f),(100,182,216),(111,182,214),(111,188,214),
                    (128,188,213),(145,188,214),(145,182,214),(156,182,216),(166,182,217.5f),
                    (178,196,218.5f),(191,194,219),(210,207,218),(219,206,217.5f),(232,216,216.3f));
                Strip(false,(55,230,230.3f),(68,230.5f,234),(81,230,236),(94,228.5f,236),
                    (106,226,235),(117,224,233.5f),(128,223.5f,233),(139,224,233.5f),
                    (151,226,235),(164,228.5f,236),(177,230,236),(190,230.5f,234),(202,230,230.3f));
            }
            else
            {
                Strip(false,(23.5f,70,72),(24.4f,61,81),(27,51,91),(94,67,75));
                Strip(false,(162,67,75),(229,51,91),(231.6f,61,81),(232.5f,70,72));
            }
            return EnamelLoft.Create("Beacon",part,pivot,strips,.022f);
        }
    }
}
