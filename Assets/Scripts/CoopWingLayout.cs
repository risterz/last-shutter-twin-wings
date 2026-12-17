// Twin Wings | Shared walkable envelopes, independent of the current objective.
// The outside edge of each new room abuts its old wall. The small bridge at
// each opening belongs to the corridor, so there is neither a lip nor a gap.
using System;
using UnityEngine;

namespace LastShutter
{
    internal static class CoopWingLayout
    {
        internal const float Door = 2.60f, Half = Door * .5f, Head = 3.15f;
        internal const float CourtWest = 14.50f, CourtEast = 30f;
        internal const float PlantSouth = 17.25f, PlantNorth = 21.25f;
        internal const float CourtLeft = 12f, CourtRight = 36f, CourtBack = -11.70f, CourtFront = 12.30f;
        internal const float PlantLeft = 9.20f, PlantRight = 34f, PlantBack = 12f, PlantFront = 31.50f;

        static bool InOpening(float along, float one, float two) =>
            Mathf.Abs(along-one)<=Half || Mathf.Abs(along-two)<=Half;
        internal static bool CourtMouth(float x) => InOpening(x,CourtWest,CourtEast);
        internal static bool Food(Vector3 p) => p.x>=CourtLeft && p.x<=CourtRight && p.z>=CourtBack &&
            (p.z<=CourtFront || (p.z<=12.5f && CourtMouth(p.x)));
        internal static bool Plant(Vector3 p) => p.z>=PlantBack && p.z<=PlantFront && p.x<=PlantRight &&
            (p.x>=PlantLeft || (p.x>=9f && InOpening(p.z,PlantSouth,PlantNorth)));

        // Stay in the circulating aisles. A shift changes the direction of a
        // patrol, never its destination based on a guard's hidden position.
        static readonly Vector3[] CourtBeat = {
            new Vector3(CourtEast,0,13.7f), new Vector3(CourtEast,0,9f),
            new Vector3(31.6f,0,.3f), new Vector3(24,0,-7f),
            new Vector3(16.4f,0,.3f), new Vector3(CourtWest,0,11f),
            new Vector3(CourtWest,0,13.7f)
        };
        static readonly Vector3[] PlantBeat = {
            new Vector3(7.85f,-6,PlantNorth), new Vector3(11.5f,-6,PlantNorth),
            new Vector3(12,-6,25), new Vector3(24.5f,-6,28),
            new Vector3(31,-6,21.3f), new Vector3(24.5f,-6,15),
            new Vector3(12,-6,PlantSouth), new Vector3(7.85f,-6,PlantSouth)
        };
        internal static Vector3[] Patrol(Vector3[] original, bool basement)
        {
            var extra = basement ? PlantBeat : CourtBeat;
            // B1: between the dock and lift. G: between Tech and the concourse.
            int at = basement ? 2 : 11;
            var loop = new Vector3[original.Length+extra.Length];
            Array.Copy(original,loop,at);
            Array.Copy(extra,0,loop,at,extra.Length);
            Array.Copy(original,at,loop,at+extra.Length,original.Length-at);
            return loop;
        }
    }
}
