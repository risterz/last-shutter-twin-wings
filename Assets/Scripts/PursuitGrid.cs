using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    // One collision plane per storey, including the separate loading dock.
    // Only a newly opened door can invalidate an existing static scan.
    // The moving player and locker hinge are not solids; cabinets and low desks are.
    internal sealed class PursuitGrid
    {
        internal const int Solids = 1 << 8;
        const int Width = 187, Height = 132, Count = Width * Height;
        const int OriginX = 93; // Same 0.4 m lattice, extended 3.2 m west through GSC.
        readonly int originZ;
        readonly float elevation;
        readonly Bounds[] upperSlabs;
        const float Cell = .4f, Radius = .285f, Margin = .055f;
        static readonly Vector3 Low = Vector3.up * .40f;
        static readonly Vector3 High = Vector3.up * 1.53f;
        readonly bool[] open = new bool[Count];
        readonly int[] cost = new int[Count], parent = new int[Count], queue = new int[Count],
                       slot = new int[Count], estimate = new int[Count];
        // Keep the whole committed route, not just a waypoint. The director's
        // map and hearing probes use a second buffer, so they cannot steer her.
        readonly int[] route = new int[Count], probe = new int[Count];
        int queued, cursor = -1;
        Vector3 waypoint, previousGoal;
        float refresh;
        bool routed;

        internal PursuitGrid(bool upper = false) : this(upper, false) { }

        internal PursuitGrid(bool upper, bool basement, bool carPark18 = false)
        {
            originZ = upper ? -68 : 33;
            elevation = carPark18 ? -11f : basement ? -6f : upper ? 4f : 0f;
            Physics.SyncTransforms();
            if (upper)
            {
                // A clear horizontal ray is not a walkable bridge. Use the
                // actual load-bearing slab footprints, not an expanded grid
                // rectangle over the atrium or the doorway cut-outs.
                var storey = UnityEngine.Object.FindAnyObjectByType<UpperMall>();
                var slabs = new List<Bounds>(4);
                if (storey)
                    foreach (var body in storey.GetComponentsInChildren<BoxCollider>())
                        if (body.enabled && body.name == "L2 / load-bearing floor")
                            slabs.Add(body.bounds);
                upperSlabs = slabs.ToArray();
            }
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = Point(i);
                // Do not let nearest-cell recovery route around the ends of the
                // outside walls. Skip physics calls for the unused corners.
                if (carPark18)
                {
                    if(p.x < -33.65f || p.x > -10.35f || p.z < 13.35f || p.z > 37.65f)continue;
                }
                else if (basement)
                {
                    if ((p.z < 12f || p.z > 37f || Mathf.Abs(p.x) > 9f) &&
                        !(CoopStores.Expanded && CoopWingLayout.Plant(p))) continue;
                }
                else if (upper)
                {
                    if (p.z < 29f || p.z > 57f || Mathf.Abs(p.x) > (p.z < 38.30f ? 6.85f : 16f))
                        continue;
                }
                else if (p.z < -12.5f || p.z > 38f || Mathf.Abs(p.x) > (p.z < 12.5f ? 6f : 33f))
                {
                    // The walk-in footprints still require a clear physical
                    // capsule, including glass, doors, stock displays and walls.
                    if (!(CoopStores.Expanded && CoopWingLayout.Food(p)) &&
                        !CoopStores.Contains(p) && !(p.x >= 33f && p.x <= 36.45f && p.z >= 20.55f && p.z <= 26.05f) &&
                        !(p.x >= -9.45f && p.x <= -6f && p.z >= .075f && p.z <= 6.175f) &&
                        !(p.x >= -15.05f && p.x <= -9.45f && p.z >= 2.15f && p.z <= 4.05f) &&
                        !(p.x >= -15.05f && p.x <= -13.15f && p.z >= 2.15f && p.z <= 12.5f))
                        continue;
                }
                open[i] = Supported(p, p) && !Physics.CheckCapsule(p + Low, p + High,
                    Radius + Margin, Solids, QueryTriggerInteraction.Ignore);
            }
        }

        internal static bool CanWalk(Vector3 from, Vector3 to)
        {
            Vector3 travel = to - from;
            float length = travel.magnitude;
            return length < .0001f || !Physics.CapsuleCast(from + Low, from + High, Radius,
                travel / length, length, Solids, QueryTriggerInteraction.Ignore);
        }

        // Clip an entire horizontal segment to the union of authored floor
        // rectangles. Adjacent slabs join exactly; no per-frame extra rays.
        bool Supported(Vector3 from, Vector3 to)
        {
            if (upperSlabs == null) return true;
            Vector3 d = to - from;
            float covered = 0f;
            for (int pass = 0; pass < upperSlabs.Length; pass++)
            {
                float extend = covered;
                foreach (var slab in upperSlabs)
                {
                    float enter = 0f, exit = 1f;
                    if (!Clip(from.x, d.x, slab.min.x, slab.max.x, ref enter, ref exit) ||
                        !Clip(from.z, d.z, slab.min.z, slab.max.z, ref enter, ref exit) ||
                        enter > covered + .0001f) continue;
                    extend = Mathf.Max(extend, exit);
                }
                if (extend >= .99995f) return true;
                if (extend <= covered + .00001f) return false;
                covered = extend;
            }
            return false;
        }

        static bool Clip(float start, float move, float lo, float hi, ref float enter, ref float exit)
        {
            lo -= .001f;
            hi += .001f;
            if (Mathf.Abs(move) < .000001f) return start >= lo && start <= hi;
            float a = (lo - start) / move, b = (hi - start) / move;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return exit >= enter;
        }

        internal bool CanTraverse(Vector3 from, Vector3 to) => Supported(from, to) && CanWalk(from, to);

        internal void Invalidate()
        {
            cursor = -1;
            routed = false;
            refresh = 0f;
        }

        internal Vector3 Next(Vector3 from, Vector3 goal, float dt)
        {
            if (CanTraverse(from, goal)) { Invalidate(); return goal; }
            refresh -= dt;
            float changed = (goal - previousGoal).sqrMagnitude;
            if (changed > 2.56f || (!routed && refresh <= 0f) ||
                (changed > .25f && refresh <= 0f))
            {
                previousGoal = goal;
                cursor = Trace(from, goal, route) - 1;
                routed = cursor >= 0;
                refresh = .21f;
                waypoint = from;
            }
            // A failed route should neither erase a sighting nor retry every frame.
            if (!routed) return from;
            if ((from - waypoint).sqrMagnitude > .0016f && CanTraverse(from, waypoint))
                return waypoint;
            if (!Pull(from, route, ref cursor, out waypoint))
            {
                routed = false;
                refresh = .25f;
                return from;
            }
            return waypoint;
        }

        // Advance from the current anchor by at most 24 cells. Bounding the sweep
        // horizon avoids a wall's worth of raycasts on long cross-wing routes.
        bool Pull(Vector3 from, int[] path, ref int head, out Vector3 point)
        {
            int last = Mathf.Max(0, head - 24);
            for (int i = last; i <= head; ++i)
            {
                Vector3 p = Point(path[i]);
                if ((from - p).sqrMagnitude < .0001f || !CanTraverse(from, p)) continue;
                head = i - 1;
                point = p;
                return true;
            }
            head = -1;
            point = from;
            return false;
        }

        // A map route is computed only on demand and never reveals the ghost.
        // It uses exactly the same static surfaces, corner rules and body sweeps.
        internal bool MapRoute(Vector3 from, Vector3 goal, List<Vector3> points)
        {
            points.Clear();
            from.y = goal.y = elevation;
            points.Add(from);
            if (!CanTraverse(from, goal))
            {
                int head = Trace(from, goal, probe) - 1;
                if (head < 0) { points.Clear(); return false; }
                while (head >= 0)
                {
                    if (CanTraverse(from, goal)) break;
                    if (!Pull(from, probe, ref head, out var next)) break;
                    points.Add(next);
                    from = next;
                }
            }
            if ((goal - from).sqrMagnitude > .0001f && CanTraverse(from, goal))
            {
                points.Add(goal);
                from = goal;
            }
            if ((goal - from).sqrMagnitude <= 1.5f * 1.5f) return true;
            points.Clear();
            return false;
        }

        // A solid wall is not acoustically transparent. Follow the openings;
        // footsteps heard around a blind corner locate the corner, not a target
        // inside another aisle. A chime/relay has a known fixed source instead.
        internal bool Sound(Vector3 from, Vector3 source, float radius, bool fixedSource, out Vector3 cue)
        {
            cue = source;
            if (radius <= 0f || (from - source).sqrMagnitude > radius * radius) return false;
            if (CanTraverse(from, source)) return true;
            int head = Trace(from, source, probe) - 1;
            if (head < 0) return false;
            float distance = 0f;
            Vector3 anchor = from, corner = from;
            while (head >= 0)
            {
                if (CanTraverse(anchor, source)) break;
                if (!Pull(anchor, probe, ref head, out var next)) break;
                if ((corner - from).sqrMagnitude < .01f ||
                    !Physics.Linecast(from + High, next + High, Solids, QueryTriggerInteraction.Ignore))
                    corner = next;
                distance += (next - anchor).magnitude;
                if (distance > radius) return false;
                anchor = next;
            }
            float tail = (anchor - source).magnitude;
            if (tail > 1.5f && !CanTraverse(anchor, source)) return false;
            if (distance + tail > radius) return false;
            if (!fixedSource && Physics.Linecast(from + High, source + High, Solids, QueryTriggerInteraction.Ignore))
                cue = corner;
            return true;
        }

        Vector3 Point(int i) => new Vector3((i % Width - OriginX) * Cell, elevation,
                                            (i / Width - originZ) * Cell);

        int Nearest(Vector3 p, bool isStart)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(p.x / Cell) + OriginX, 0, Width - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(p.z / Cell) + originZ, 0, Height - 1);
            int best = z * Width + x;
            if (open[best] && (!isStart || CanTraverse(p, Point(best)))) return best;
            // Exposed targets can be closer to a desk or a wall than a padded
            // grid point. Prefer the same side when choosing their approach.
            float min = float.PositiveInfinity;
            best = -1;
            for (int dz = -3; dz <= 3; dz++)
            for (int dx = -3; dx <= 3; dx++)
            {
                if (x + dx < 0 || x + dx >= Width || z + dz < 0 || z + dz >= Height) continue;
                int i = (z + dz) * Width + x + dx;
                if (!open[i]) continue;
                Vector3 at = Point(i);
                float d = (p - at).sqrMagnitude;
                if (d >= min) continue;
                if (isStart ? !CanTraverse(p, at) :
                    Physics.Linecast(p + Low, at + Low, Solids, QueryTriggerInteraction.Ignore)) continue;
                min = d;
                best = i;
            }
            return best;
        }

        // A* with an indexed heap. Each cell is queued at most once at a time;
        // a negative slot means its cost is final. Reverse-copy the parent chain
        // before another consumer can reuse the scratch state.
        int Trace(Vector3 from, Vector3 goal, int[] path)
        {
            int start = Nearest(from, true), end = Nearest(goal, false);
            if (start < 0 || end < 0) return 0;
            System.Array.Clear(slot, 0, Count);
            queued = 0;
            cost[start] = estimate[start] = 0;
            int gx = end % Width, gz = end / Width;
            Promote(start);
            while (queued != 0)
            {
                int node = Pop();
                if (node == end)
                {
                    int count = 0;
                    for (int i = end; i != start; i = parent[i]) path[count++] = i;
                    path[count++] = start;
                    return count;
                }
                int x = node % Width, z = node / Width;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (x + dx < 0 || x + dx >= Width || z + dz < 0 || z + dz >= Height) continue;
                    int neighbor = node + dx + dz * Width;
                    if (!open[neighbor] || slot[neighbor] < 0) continue;
                    bool diagonal = dx != 0 && dz != 0;
                    if (diagonal && (!open[node + dx] || !open[node + dz * Width])) continue;
                    if (upperSlabs != null && !Supported(Point(node), Point(neighbor))) continue;
                    int price = cost[node] + (diagonal ? 14 : 10);
                    if (slot[neighbor] != 0 && cost[neighbor] <= price) continue;
                    parent[neighbor] = node;
                    cost[neighbor] = price;
                    int a = Mathf.Abs(x + dx - gx), b = Mathf.Abs(z + dz - gz);
                    estimate[neighbor] = price + 10 * Mathf.Max(a, b) + 4 * Mathf.Min(a, b);
                    Promote(neighbor);
                }
            }
            return 0;
        }

        bool Before(int a, int b) => estimate[a] < estimate[b] ||
                                    (estimate[a] == estimate[b] && cost[a] > cost[b]);

        void Place(int index, int node)
        {
            queue[index] = node;
            slot[node] = index + 1;
        }

        void Promote(int node)
        {
            int i = slot[node] == 0 ? queued++ : slot[node] - 1;
            while (i > 0 && Before(node, queue[(i - 1) / 2]))
            {
                int up = (i - 1) / 2;
                Place(i, queue[up]);
                i = up;
            }
            Place(i, node);
        }

        int Pop()
        {
            int first = queue[0], last = queue[--queued];
            slot[first] = -1;
            if (queued == 0) return first;
            int i = 0;
            while (i * 2 + 1 < queued)
            {
                int child = i * 2 + 1;
                if (child + 1 < queued && Before(queue[child + 1], queue[child])) child++;
                if (!Before(queue[child], last)) break;
                Place(i, queue[child]); i = child;
            }
            Place(i, last);
            return first;
        }
    }
}
