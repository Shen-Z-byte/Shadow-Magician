using System;
using Unity.Collections;
using UnityEngine;

namespace ShadowRepairer
{
    public readonly struct MaskScore
    {
        public readonly int Intersection;
        public readonly int Extra;
        public readonly int Missing;

        public float IoU
        {
            get
            {
                int union = Intersection + Extra + Missing;
                return union == 0 ? 0f : (float)Intersection / union;
            }
        }

        public MaskScore(int intersection, int extra, int missing)
        {
            Intersection = intersection;
            Extra = extra;
            Missing = missing;
        }
    }

    public static class MaskSimilarity
    {
        private static readonly Color32 Background = new Color32(6, 11, 20, 255);
        private static readonly Color32 Match = new Color32(244, 243, 230, 255);
        private static readonly Color32 Excess = new Color32(255, 146, 61, 255);
        private static readonly Color32 Absent = new Color32(90, 176, 246, 255);

        public static bool IsForeground(Color32 pixel)
        {
            return pixel.r >= 128;
        }

        public static MaskScore Evaluate(NativeArray<Color32> current, bool[] targetForeground,
            Color32[] difference = null)
        {
            if (!current.IsCreated || targetForeground == null || targetForeground.Length != current.Length)
            {
                throw new ArgumentException("Current and target masks must have matching pixel counts.");
            }

            if (difference != null && difference.Length != current.Length)
            {
                throw new ArgumentException("The difference image must match the mask size.", nameof(difference));
            }

            int intersection = 0;
            int extra = 0;
            int missing = 0;
            for (int i = 0; i < current.Length; i++)
            {
                bool isCurrent = IsForeground(current[i]);
                bool isTarget = targetForeground[i];
                Color32 color = Background;

                if (isCurrent && isTarget)
                {
                    intersection++;
                    color = Match;
                }
                else if (isCurrent)
                {
                    extra++;
                    color = Excess;
                }
                else if (isTarget)
                {
                    missing++;
                    color = Absent;
                }

                if (difference != null)
                {
                    difference[i] = color;
                }
            }

            return new MaskScore(intersection, extra, missing);
        }
    }
}
