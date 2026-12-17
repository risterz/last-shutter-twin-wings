using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    internal sealed partial class SliceProps
    {
        static readonly float[] ScarePullX = { -.453f, .919f };
        static Vector3 ScarePivot(int side) => new Vector3(ScarePullX[side], 1.027f, -.487f);

        // Preserve the shipped Blender powder coat, geometry, normals and worn
        // nickel/rubber colors. Only the two fixed side doors' pull-bar shells
        // are separated from the pack; the centre hiding door is never touched.
        int[] SplitLockerScareBatch(Transform part, Material finish, Vector3[] vertices,
            Vector3[] normals, Vector2[] texture, int[] triangles)
        {
            var rest = new List<int>(triangles.Length);
            var pulls = new[] { new List<int>(216), new List<int>(216) };
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 p = vertices[a];
                int side = p.x < 0f ? 0 : 1;
                List<int> target = InPull(p, side) && InPull(vertices[b], side) && InPull(vertices[c], side)
                    ? pulls[side] : rest;
                target.Add(a); target.Add(b); target.Add(c);
            }

            for (int side = 0; side < pulls.Length; side++)
            {
                List<int> indices = pulls[side];
                if (indices.Count == 0) continue;
                string name = "Scare pull " + side;
                Transform pivot = part.Find(name);
                if (!pivot) pivot = Node(name, part, ScarePivot(side));
                var p = new List<Vector3>(indices.Count);
                var n = new List<Vector3>(indices.Count);
                var uv = new List<Vector2>(indices.Count);
                var indexMap = new Dictionary<int, int>();
                var remapped = new List<int>(indices.Count);
                foreach (int index in indices)
                {
                    if (!indexMap.TryGetValue(index, out int compact))
                    {
                        compact = p.Count;
                        indexMap.Add(index, compact);
                        p.Add(vertices[index] - pivot.localPosition);
                        n.Add(normals[index]);
                        uv.Add(texture[index]);
                    }
                    remapped.Add(compact);
                }
                var mesh = Keep(new Mesh { name = name + " | original nickel and rubber" });
                mesh.SetVertices(p);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(remapped, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                GameObject body = Node("Pull finish", pivot, Vector3.zero).gameObject;
                body.AddComponent<MeshFilter>().sharedMesh = mesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = finish;
            }
            return rest.ToArray();
        }

        static bool InPull(Vector3 p, int side) => Mathf.Abs(p.x - ScarePullX[side]) < .0162f &&
            p.y > 1.012f && p.y < 1.244f && p.z < -.470f;
    }

    public sealed partial class SliceDemo
    {
        const float LockerScareDuration = 2.45f;
        const float LockerRattleAt = .02f;
        const float OppositePullAt = .85f;
        AudioClip lockerScareClip;
        AudioSource lockerScareSpeaker;
        Transform lockerScareNear, lockerScareFar;
        int lockerScareAnchor = -1;
        bool lockerScareHeard;

        bool LockerScareWitnessed => ghost &&
            (ghost.StateLabel == "WITNESSED" || ghost.StateLabel == "OPENING LOCKER");

        bool LockerScareBlocked(int bank) => LockerScareWitnessed ||
            (duo == null ? (player.Hidden && activeLocker == bank) || doorProgress > 0f :
                duo.Locker(0) == bank || duo.Locker(1) == bank || duo.forceDoor >= 0 || duo.down != 0);

        internal bool LockerScareEligible(Vector3 feet, out int anchor)
        {
            anchor = -1;
            if (props == null || !player || !(Mathf.Abs(feet.y) <= .35f) || LockerScareWitnessed)
                return false;
            float closest = 3.2f * 3.2f;
            for (int bank = 0; bank < props.LockerCount; bank++)
            {
                if (LockerScareBlocked(bank)) continue;
                Transform frame = props.LockerDoorAt(bank).parent;
                Vector3 local = frame.InverseTransformPoint(feet);
                if (Mathf.Abs(local.x) > 1.45f || local.z > -.93f || local.z < -3.15f)
                    continue;
                int side = local.x < .233f ? 0 : 1;
                Transform pull = frame.Find("Scare pull " + side);
                Transform other = frame.Find("Scare pull " + (1 - side));
                if (!pull || !other) continue;
                Vector3 target = pull.position - frame.forward * .12f + Vector3.up * .11f;
                float distance = (target - feet - Vector3.up * 1.13f).sqrMagnitude;
                if (distance >= closest || Physics.Linecast(feet + Vector3.up * SlicePlayer.EyeHeight,
                    target, 1 << 8, QueryTriggerInteraction.Ignore))
                    continue;
                closest = distance;
                anchor = bank * 2 + side;
            }
            return anchor >= 0;
        }

        // No control, occupancy, AI hearing, noise or quest calls are made here.
        // The compositor may call this with a negative anchor to end the cue.
        internal void TickLockerScare(int anchor, float age)
        {
            int bank = anchor / 2;
            if (anchor < 0 || props == null || !player || hud == null ||
                !(age >= 0f && age < LockerScareDuration) || bank >= props.LockerCount ||
                paused || mapOpen || reloading || Filming || player.Hidden || cctv.Viewing ||
                (duo == null ? !Playing : !OnDuty || !CoopNetClient.Active) || LockerScareBlocked(bank))
            {
                EndLockerScare();
                return;
            }
            Transform frame = props.LockerDoorAt(bank).parent;
            Vector3 local = frame.InverseTransformPoint(player.transform.position);
            if (local.z > -.70f || local.z < -3.65f || Mathf.Abs(local.x) > 1.85f ||
                Mathf.Abs(local.y) > .45f)
            {
                EndLockerScare();
                return;
            }
            if (anchor != lockerScareAnchor)
            {
                EndLockerScare();
                lockerScareNear = frame.Find("Scare pull " + (anchor % 2));
                lockerScareFar = frame.Find("Scare pull " + (1 - anchor % 2));
                if (!lockerScareNear || !lockerScareFar)
                {
                    EndLockerScare();
                    return;
                }
                lockerScareAnchor = anchor;
            }
            if (muted && lockerScareSpeaker && lockerScareSpeaker.isPlaying)
                lockerScareSpeaker.Stop();

            if (!lockerScareHeard && age >= LockerRattleAt)
            {
                lockerScareHeard = true;
                // After a delayed network snapshot, don't insert a late rattle.
                if (!muted && age < .40f)
                    PlayLockerScareRattle(lockerScareNear.position - frame.forward * .055f);
            }
            bool reduced = hud.ReducedMotion;
            lockerScareNear.localRotation = Quaternion.Euler(0f, 0f, reduced ? 0f : NearPullAngle(age));
            lockerScareFar.localRotation = Quaternion.Euler(0f, 0f, reduced ? 0f : FarPullAngle(age));
        }

        internal static float NearPullAngle(float age)
        {
            float t = age - LockerRattleAt;
            return t < 0f || t >= .43f ? 0f :
                5.5f * Mathf.Sin(120f * t) * Mathf.Exp(-7.8f * t) * (1f - t / .43f);
        }

        internal static float FarPullAngle(float age)
        {
            float t = age - OppositePullAt;
            if (t < 0f || t >= 1.34f) return 0f;
            if (t < .39f) return Mathf.SmoothStep(0f, 27f, t / .39f);
            if (t < .85f) return 27f;
            if (t < 1.12f) return Mathf.SmoothStep(27f, -2.5f, (t - .85f) / .27f);
            return Mathf.SmoothStep(-2.5f, 0f, (t - 1.12f) / .22f);
        }

        void PlayLockerScareRattle(Vector3 at)
        {
            if (!lockerScareClip)
                lockerScareClip = Resources.Load<AudioClip>("LastShutterAudio/Actions/LockerRattle");
            if (!lockerScareClip) return;
            if (!lockerScareSpeaker)
            {
                var source = new GameObject("Locker fake-out | anchored sound");
                source.transform.SetParent(transform, false);
                lockerScareSpeaker = source.AddComponent<AudioSource>();
                lockerScareSpeaker.playOnAwake = false;
                lockerScareSpeaker.spatialBlend = 1f;
                lockerScareSpeaker.rolloffMode = AudioRolloffMode.Linear;
                lockerScareSpeaker.minDistance = .65f;
                lockerScareSpeaker.maxDistance = 4.0f;
                lockerScareSpeaker.dopplerLevel = 0f;
                lockerScareSpeaker.volume = .52f;
                lockerScareSpeaker.clip = lockerScareClip;
            }
            lockerScareSpeaker.transform.position = at;
            lockerScareSpeaker.Play();
        }

        void DisposeLockerScare()
        {
            EndLockerScare();
            if (lockerScareSpeaker) Destroy(lockerScareSpeaker.gameObject);
            lockerScareSpeaker = null;
            lockerScareClip = null;
        }

        void EndLockerScare()
        {
            if (lockerScareNear) lockerScareNear.localRotation = Quaternion.identity;
            if (lockerScareFar) lockerScareFar.localRotation = Quaternion.identity;
            if (lockerScareSpeaker && lockerScareSpeaker.isPlaying) lockerScareSpeaker.Stop();
            lockerScareNear = lockerScareFar = null;
            lockerScareAnchor = -1;
            lockerScareHeard = false;
        }
    }
}
