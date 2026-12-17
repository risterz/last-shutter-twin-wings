using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    /// The Last Shopper, No. 04. Rigid ceramic shells pivot at the joints in
    /// the Blender FBX. No Animator, collider, movement or AI lives here.
    [DisallowMultipleComponent, DefaultExecutionOrder(60)]
    public sealed class GhostRig : MonoBehaviour
    {
        public Transform EyeLine { get; private set; }
        public Transform LockerDoor { get; set; }
        public bool Ready { get; private set; }

        // The FBX importer may apply its axis conversion on a parent, rather
        // than on the mesh. Work in a common rest frame without moving the host.
        sealed class Joint
        {
            readonly Transform bone;
            readonly Quaternion intoParent, fromBone;
            readonly Matrix4x4 restFrame;
            readonly Vector3 origin, size;
            readonly int upAxis;
            public Vector3 Position => bone.position;
            public Vector3 FingerAxis => bone.rotation * (Quaternion.Inverse(fromBone) * Vector3.down);

            public Vector3 Forward => bone.rotation * (Quaternion.Inverse(fromBone) * Vector3.forward);
            public void Lift(float amount) => bone.localPosition += restFrame.MultiplyVector(Vector3.up * amount);
            public void Face(Quaternion worldFacing) => bone.rotation = worldFacing * fromBone;

            Vector3 heldOffset, heldSize;
            Quaternion heldRotation;

            public void Remember()
            {
                heldOffset = bone.localPosition;
                heldRotation = bone.localRotation;
                heldSize = bone.localScale;
            }

            public void Blend(float weight)
            {
                bone.localPosition = Vector3.Lerp(heldOffset, bone.localPosition, weight);
                bone.localRotation = Quaternion.Slerp(heldRotation, bone.localRotation, weight);
                bone.localScale = Vector3.Lerp(heldSize, bone.localScale, weight);
            }


            public void Aim(Vector3 from, Vector3 to, float weight)
            {
                if (from.sqrMagnitude < 1e-8f || to.sqrMagnitude < 1e-8f) return;
                var swing = Quaternion.FromToRotation(from, to);
                bone.rotation = Quaternion.Slerp(Quaternion.identity, swing, weight) * bone.rotation;
            }

            public Joint(Transform node, Transform actor)
            {
                bone = node;
                origin = node.localPosition;
                size = node.localScale;
                intoParent = Quaternion.Inverse(node.parent.rotation) * actor.rotation;
                fromBone = Quaternion.Inverse(actor.rotation) * node.rotation;
                restFrame = node.parent.worldToLocalMatrix * actor.localToWorldMatrix;
                var axis = Quaternion.Inverse(fromBone) * Vector3.up;
                upAxis = Mathf.Abs(axis.y) > .9f ? 1 : Mathf.Abs(axis.z) > .9f ? 2 : 0;
            }

            public void Turn(float pitch, float yaw = 0, float roll = 0)
            {
                bone.localRotation = intoParent * Quaternion.Euler(pitch, yaw, roll) * fromBone;
            }

            public void Offset(float x, float y, float z)
            {
                bone.localPosition = origin + restFrame.MultiplyVector(new Vector3(x, y, z));
            }

            public void Stretch(float factor)
            {
                var scale = size;
                scale[upAxis] *= factor;
                bone.localScale = scale;
            }
        }

        sealed class Side
        {
            public Vector3 plant;
            public Quaternion sole;
            public float sign;
            public bool sleeved;
            public Joint arm, lower, hand, thigh, shin, shoe, strand;
        }

        readonly Dictionary<string, Material> finishes = new Dictionary<string, Material>();
        readonly Side[] sides = new Side[2];
        Joint hips, coat, badge, head, jaw, throat, tails;
        [NonSerialized] Joint[] filmBones;
        [NonSerialized] float liveSupport;
        Transform visual;
        string problem;
        float clock, phase, gait, run, reach, openingTime, fright;
        bool wasCaught, needsGrip;

        public static GhostRig Attach(GameObject host)
        {
            if (!host) throw new ArgumentNullException(nameof(host));
            var rig = host.GetComponent<GhostRig>();
            if (rig) return rig;
            rig = host.AddComponent<GhostRig>();
            try
            {
                rig.Bind();
                rig.Ready = true;
                rig.Pose(0, 0, false, false, false);
            }
            catch (Exception ex)
            {
                rig.Ready = false;
                if (rig.visual) rig.visual.gameObject.SetActive(false);
                rig.problem = "The Last Shopper could not load. " + ex.Message;
                Debug.LogError(rig.problem, host);
            }
            return rig;
        }

        void Bind()
        {
            var prefab = Resources.Load<GameObject>("LastShopper");
            var pigment = Resources.Load<Texture2D>("LastShopperPaint");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!prefab) throw new InvalidOperationException("Check Resources/LastShopper.fbx.");
            if (!pigment || pigment.width != 1024 || pigment.height != 1024 || pigment.mipmapCount != 1)
                throw new InvalidOperationException("Reimport LastShopperPaint.png with its 1024 px, no-mipmap .meta.");
            if (!shader) throw new InvalidOperationException("Enable the Universal Render Pipeline and Lit shader.");
            visual = new GameObject("No. 04 / Oxblood").transform;
            visual.SetParent(transform, false);
            var model = Instantiate(prefab, visual, false);
            var nodes = new Dictionary<string, Transform>();
            foreach (var n in model.GetComponentsInChildren<Transform>(true))
                if (n.name.StartsWith("P04_", StringComparison.Ordinal)) nodes.Add(n.name.Substring(4), n);

            Transform Node(string key)
            {
                if (!nodes.TryGetValue(key, out var n))
                    throw new InvalidOperationException("Missing FBX pivot P04_" + key + ". Reimport LastShopper.fbx.");
                return n;
            }
            Vector3 Point(string key) => visual.InverseTransformPoint(Node(key).position);
            var origin = Point("Origin");
            var fwd = Point("Front") - origin;
            var up = Point("Up") - origin;
            if (up.sqrMagnitude < 1e-10f || Vector3.Cross(fwd.normalized, up.normalized).sqrMagnitude < .99f)
                throw new InvalidOperationException("Invalid FBX rest axes.");
            visual.localRotation = Quaternion.Inverse(Quaternion.LookRotation(fwd, up));
            visual.localScale = Vector3.one / up.magnitude;
            visual.localPosition = -(visual.localRotation * (origin / up.magnitude));

            var hinges = new List<Joint>(21);
            Joint Hinge(string id)
            {
                var joint = new Joint(Node(id), transform);
                hinges.Add(joint);
                return joint;
            }
            hips = Hinge("hips"); coat = Hinge("jacket"); badge = Hinge("badge");
            head = Hinge("head"); jaw = Hinge("jaw"); throat = Hinge("throat"); tails = Hinge("tails");
            EyeLine = Node("EyeLine");
            if (Node("hair").parent != Node("head") || Node("jaw").parent != Node("head"))
                throw new InvalidOperationException("The mask hierarchy is damaged.");
            for (int i = 0; i < sides.Length; i++)
            {
                string suffix = i == 0 ? "L" : "R";
                sides[i] = new Side {
                    sign = Mathf.Sign(transform.InverseTransformPoint(Node("arm" + suffix).position).x),
                    sleeved = i == 0,
                    arm = Hinge("arm" + suffix), lower = Hinge("lower" + suffix), hand = Hinge("hand" + suffix),
                    thigh = Hinge("thigh" + suffix), shin = Hinge("shin" + suffix), shoe = Hinge("shoe" + suffix),
                    strand = Hinge("locks" + suffix)
                };
            }
            filmBones = hinges.ToArray();
            var shells = model.GetComponentsInChildren<MeshRenderer>(true);
            if (shells.Length != 51) throw new InvalidOperationException("Expected 51 painted FBX shells.");
            foreach (var shell in shells)
            {
                string kind = shell.name.Substring(shell.name.LastIndexOf('_') + 1);
                if (kind == "eyeL" || kind == "eyeR") kind = "glint";
                if (!finishes.TryGetValue(kind, out var mat))
                {
                    mat = Finish(kind, shader, pigment);
                    finishes.Add(kind, mat);
                }
                shell.sharedMaterial = mat;
                shell.shadowCastingMode = ShadowCastingMode.On;
                shell.receiveShadows = true;
                shell.gameObject.layer = gameObject.layer;
            }
        }

        static Material Finish(string kind, Shader lit, Texture2D pigment)
        {
            float smooth, metal;
            switch (kind)
            {
                case "glaze":   smooth = .60f; metal = .025f; break;
                case "hair":    smooth = .51f; metal = .052f; break;
                case "cloth":   smooth = .19f; metal = 0; break;
                case "sockets": smooth = .07f; metal = 0; break;
                case "iris":    smooth = .83f; metal = .18f; break;
                case "metal":   smooth = .59f; metal = .62f; break;
                case "patina":  smooth = .45f; metal = .22f; break;
                case "tear":    smooth = .75f; metal = .042f; break;
                case "teeth":   smooth = .69f; metal = .018f; break;
                case "glint":   smooth = .77f; metal = .10f; break;
                default: throw new InvalidOperationException("Unknown No. 04 finish " + kind);
            }
            var mat = new Material(lit) { name = "No. 04 / " + kind, doubleSidedGI = true };
            mat.SetTexture("_BaseMap", pigment);
            mat.SetColor("_BaseColor", kind == "sockets" ? new Color(.45f,.43f,.43f) : Color.white);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", metal);
            if (kind == "glint")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1.65f, 1.48f, .95f));
            }
            return mat;
        }

        static float Fade(float value, float target, float rate, float dt)
            => Mathf.Lerp(value, target, 1 - Mathf.Exp(-dt * rate));

        /// Speed is actual travel in m/s, not desired speed. Blocking movement
        /// stops foot cycling. The camera may track EyeLine after this call.
        public void Pose(float dt, float speed, bool chase, bool opening, bool caught)
        {
            if (!Ready) return;
            dt = Mathf.Max(0, dt);
            clock += dt;
            needsGrip = opening && !caught;
            if (caught)
            {
                if (!wasCaught) fright = 0;
                wasCaught = true;
                FrightPose(fright);
                fright += dt;
                return;
            }
            if (wasCaught) phase = gait = reach = run = openingTime = 0;
            wasCaught = false;
            speed = Mathf.Max(0, speed);
            run = Fade(run, chase ? 1 : 0, 8, dt);
            reach = Fade(reach, opening ? 1 : 0, 11, dt);
            openingTime = opening ? openingTime + dt : 0;
            gait = Fade(gait, Mathf.Clamp01(speed / 1.15f), 13, dt);
            phase = Mathf.Repeat(phase + speed * dt * (4.38f - 1.65f*run), Mathf.PI*2);
            float stride = Mathf.Sin(phase), lift = Mathf.Cos(phase);
            float swing = stride * gait, breath = Mathf.Sin(2.04f*clock);
            float tic = Mathf.Pow(Mathf.Max(0, Mathf.Sin(2.39f*clock + .55f)), 23);
            float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,1.09f,openingTime));
            float fold = 7 + 13*run + 8*reach + 1.7f*gait*Mathf.Cos(2*phase) + .9f*breath;
            float twist = 10*swing + 3*breath*(1-run) - 9*reach;
            float dip = .004f + .050f*run + (.050f + .010f*run)*swing*swing + .065f*reach;
            hips.Offset(.013f*swing, -dip, 0);
            hips.Turn(0, -6*swing, 1.2f*swing);
            coat.Turn(fold, twist, 4 + 1.5f*lift - 7*reach);
            head.Offset(.010f*breath, .007f*breath + .022f*tic, .039f*run + .026f*reach);
            head.Turn(4-fold + 2*breath + 4*tic + 7*reach, -twist + 5*swing,
                      -21 + 16*run + 19*tic + 2*Mathf.Sin(clock) - 11*reach);
            Mouth(.065f + .03f*breath + .30f*run + .07f*tic + reach*(.13f + .14f*pull));
            badge.Turn(-fold - 2 - 16*Mathf.Abs(swing), 0, 11*swing + 4*breath);
            tails.Turn(2 + 14*run + 1.5f*breath, 4*swing, -1.4f*swing);
            foreach (var limb in sides)
            {
                float s = limb.sign;
                limb.strand.Turn(-2 + 6*run + 5*swing + 4*reach, 2*s*lift, 9*(1-run)-6*tic+2*s*swing);
                Feet(limb, dip, swing*s*(.285f + .139f*run), Mathf.Max(0,lift*s)*gait*(.095f+.102f*run));
                float take = reach * (s > 0 ? 1 : .18f);
                float rattle = take * Mathf.Sin(clock*26) * (1-pull);
                float outstretched = limb.sleeved ? 3 + 49*run : 16 + 16*run;
                limb.arm.Turn(Mathf.Lerp(-fold-outstretched+s*swing*(10+24*run),-85+28*pull,take)-5*rattle,
                              -s*(2+11*take), s*(13+2*breath+2*run+4*pull*reach));
                limb.lower.Turn(Mathf.Lerp(-7-14*run+4*breath,-22-42*pull,take)+4*rattle,3*s,-s*(10+8*take));
                limb.hand.Turn(9+10*run+11*take,-43*s,22*s+6*lift-8*rattle);
            }
        }

        // No. 04's film beats run on the same hinges as patrol, opening and
        // capture. All inputs are absolute so camera cuts, pause and skip can
        // never accumulate turns or advance the live half-stride under a freeze.
        public Vector3 MaskForward => Ready ? head.Forward : transform.forward;
        public Vector3 ShoulderPoint => Ready
            ? .5f * (sides[0].arm.Position + sides[1].arm.Position)
            : transform.position + Vector3.up * 1.62f;

        const float Radius = 1.15f;
        const float Bend = Mathf.PI * .5f * Radius;
        const float Travel = 2.95f + Bend + 1.85f;
        const float Step = Travel / 11f;
        static float Ease(float a, float b, float s)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, s));

        // A continuous arc tangent to both the lift centreline and the brass
        // strip in the mall. End the shot at the real ground-floor AI mark.
        static Vector3 Track(float metres, out float yaw)
        {
            if (metres < 2.95f)
            {
                yaw = 0f;
                return new Vector3(11f, 0, 11.4f + metres);
            }
            if (metres < 2.95f + Bend)
            {
                float theta = (metres - 2.95f) / Radius;
                yaw = -theta * Mathf.Rad2Deg;
                return new Vector3(9.85f + Radius * Mathf.Cos(theta), 0,
                                   14.35f + Radius * Mathf.Sin(theta));
            }
            yaw = -90f;
            return new Vector3(8f + Mathf.Max(0f, Travel - metres), 0, 15.5f);
        }

        float AnkleLevel => Mathf.Min(sides[0].shoe.Position.y, sides[1].shoe.Position.y);

        bool FilmLayer(float weight, bool chase)
        {
            needsGrip = false;
            if (weight >= 1f) return true;
            // dt=0 reconstructs the exact held gait, including run, arm phase,
            // hair, breathing, and the jaw. Never fade from a previous film pose.
            Pose(0f, 0f, chase, false, false);
            if (weight <= 0f) return false;
            liveSupport = AnkleLevel;
            foreach (var joint in filmBones) joint.Remember();
            return true;
        }

        void BlendFilm(float weight)
        {
            if (weight >= 1f) return;
            // Rotation interpolation shortens a bent leg's path, which can bury
            // a heel. Match the lower ankle to the two end poses on the way out.
            float support = Mathf.Lerp(liveSupport, AnkleLevel, weight);
            foreach (var joint in filmBones) joint.Blend(weight);
            hips.Lift(support - AnkleLevel);
        }

        public void FinishFilm(bool chase)
        {
            if (!Ready) return;
            if (!chase) transform.SetPositionAndRotation(Track(Travel, out float yaw), Quaternion.Euler(0f, yaw, 0f));
            Pose(0f, 0f, chase, false, false);
        }

        // A planted shoe has a constant world target, including on the bend.
        // The other one travels between neighbouring marks with heel/toe roll.
        // Both legs use their actual FBX lengths and a forward-facing knee pole.
        static void FootMark(Side side, int index, float fraction)
        {
            bool moving = ((index & 1) == 0) == (side.sign > 0f);
            float from = Mathf.Max(0, index - 1), to = Mathf.Min(11, index + 1);
            float mark = moving ? Mathf.SmoothStep(from, to, fraction) : index;
            float rise = moving ? Mathf.Sin(Mathf.PI * fraction) : 0f;
            rise *= rise;
            Vector3 p = Track(mark * Step, out float yaw);
            Quaternion facing = Quaternion.Euler(0, yaw, 0);
            float sill = .002f + .011f * Ease(12.20f, 12.51f, p.z)
                               - .013f * Ease(12.85f, 13.10f, p.z);
            side.plant = p + facing * new Vector3(.091f * side.sign, .07f + sill + .114f * rise, -.023f);
            side.sole = facing * Quaternion.Euler((15f - 25f * fraction) * rise, 0, 0);
        }

        static void PlantLeg(Side side, Vector3 forward)
        {
            side.thigh.Turn(0);
            side.shin.Turn(0);
            Vector3 start = side.thigh.Position, knee = side.shin.Position;
            float a = Vector3.Distance(knee, start);
            float b = Vector3.Distance(side.shoe.Position, knee);
            Vector3 ray = side.plant - start;
            float d = Mathf.Clamp(ray.magnitude, .05f, a + b - .0001f);
            Vector3 axis = ray.normalized;
            Vector3 pole = Vector3.ProjectOnPlane(forward, axis).normalized;
            float along = (a*a + d*d - b*b) / (2f*d);
            Vector3 bend = axis * along + pole * Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
            side.thigh.Aim(knee - start, bend, 1f);
            side.shin.Aim(side.shoe.Position - side.shin.Position, ray - bend, 1f);
            side.shoe.Face(side.sole);
        }

        public void RevealPose(float seconds)
        {
            if (!Ready) return;
            float t = Mathf.Clamp(seconds, 0f, 5.8f);
            float u = Mathf.Clamp((t - 1.18f) / .33f, 0f, 12f);
            float stop = 12f - u;
            float metres = u < 1f ? .5f * Step * u*u
                         : u > 11f ? Travel - .5f * Step * stop*stop
                         : Step * (u - .5f);
            Vector3 mark = Track(metres, out float yaw);
            transform.SetPositionAndRotation(mark, Quaternion.Euler(0, yaw, 0));
            float weight = 1f - Ease(5.36f, 5.8f, t);
            if (!FilmLayer(weight, false)) return;

            int i = Mathf.Min(11, Mathf.FloorToInt(u));
            float f = u - i;
            float walk = Ease(0f, .95f, u) * (1f - Ease(11f, 12f, u));
            float beat = Mathf.PI * u;
            float swing = -Mathf.Cos(beat) * walk;
            float rock = -Mathf.Sin(beat) * walk;
            float bow = 1f - Ease(.92f, 1.42f, t);
            float notice = Ease(4.78f, 5.10f, t);
            float settle = Ease(5.10f, 5.43f, t);
            float breath = Mathf.Sin(3.2f * t + .6f);
            Track(metres + .51f, out float look);
            float lead = look - yaw;
            float sway = .021f * rock + .012f * bow;
            float drop = .013f + .091f * bow + .030f * walk + .037f * swing*swing + .018f * notice;

            hips.Offset(sway, 0f, 0f);
            hips.Turn(0f, -5f * swing);
            foreach (var side in sides)
            {
                FootMark(side, i, f);
                // Let the pelvis yield before an outside step reaches full
                // extension rather than sliding a heel to make it fit.
                Vector3 offset = side.thigh.Position - side.plant;
                float reachY = Mathf.Sqrt(Mathf.Max(0f, .936f*.936f - offset.x*offset.x - offset.z*offset.z));
                drop = Mathf.Max(drop, offset.y - reachY);
            }
            hips.Offset(sway, -drop, 0f);

            float fold = 10.5f + 13.5f * bow + 1.2f * breath + 2.3f * rock + 4f * notice - 3f * settle;
            float twist = 12f * swing + .44f * lead + 8f * notice;
            coat.Turn(fold, twist, 3f + 1.8f * rock - 5f * bow);
            head.Offset(.008f * breath, -.019f * bow + .012f * (notice-settle), .014f * walk);
            head.Face(transform.rotation * Quaternion.Euler(
                4f + 29f * bow + 1.5f * breath - 7f * notice + 5f * settle,
                lead + 26f * notice - 3f * settle + 2f * rock,
                -15f - 15f * bow + 5f * swing + 26f * notice - 8f * settle));
            Mouth(.06f + .055f * walk + .028f * breath + .19f * notice - .07f * settle);
            badge.Turn(-fold - 4f - 13f * Mathf.Abs(rock), 0f, 10f * swing + 5f * breath);
            tails.Turn(3f + 7f * walk + 3f * rock, 6f * swing - .28f * lead, -3f * swing);
            foreach (var limb in sides)
            {
                float s = limb.sign;
                float delayed = Mathf.Sin(beat - .86f) * walk;
                limb.strand.Turn(-5f + 8f * delayed - 15f * bow, -lead * .19f + s * 2f * rock,
                                 6f - 11f * (notice - settle) + s * 4f * delayed);
                PlantLeg(limb, transform.forward);
                float drag = limb.sleeved ? 6f : 22f;
                limb.arm.Turn(-fold - drag + s * swing * 24f + 5f * bow, -s * 5f,
                              s * (12f + 2f * breath + 4f * walk));
                limb.lower.Turn(-8f - 8f * walk + 5f * s * rock - 16f * notice, 4f*s, -s * 11f);
                limb.hand.Turn(10f - 9f * s * delayed + 9f * notice, -47f * s, 21f * s + 8f * rock);
            }
            BlendFilm(weight);
        }

        // Acquiring a real target: compress first, turn the mask before the
        // shoulders, then let the longer sleeve whip forward. No root movement.
        public void ChasePose(float seconds, Vector3 playerEye)
        {
            if (!Ready) return;
            float t = Mathf.Clamp(seconds, 0f, 2.7f);
            float weight = Ease(0f, .32f, t) * (1f - Ease(2.22f, 2.70f, t));
            if (!FilmLayer(weight, true)) return;
            float coil = 1f - Ease(.37f, .71f, t);
            float snap = Ease(.38f, .60f, t);
            float follow = Ease(.46f, .95f, t);
            float snarl = Ease(.81f, 1.36f, t);
            float recoil = Ease(1.36f, 1.66f, t);
            float shiver = snarl * (.52f * Mathf.Sin(18f*t) + .26f * Mathf.Sin(29f*t));
            float drop = .062f + .069f * coil + .033f * snarl;
            float lean = 14f + 10f * coil + 9f * snarl - 3f * recoil;
            Vector3 target = Quaternion.Inverse(transform.rotation) * (playerEye - transform.position);
            float bearing = Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg;
            float turn = Mathf.Clamp(bearing, -92f, 92f);
            hips.Offset(-.018f * coil, -drop, 0f);
            hips.Turn(0f, .075f * turn * follow);
            coat.Turn(lean, .42f * turn * follow - 8f * coil, 4f * coil - 2f * snarl);
            head.Offset(.012f * shiver, -.021f * coil + .014f * (snap - follow), .015f + .047f * snarl);
            Vector3 sight = Quaternion.Inverse(transform.rotation) * (playerEye - head.Position);
            // Measure parallax around the fixed actor bearing instead of
            // wrapping an animated neck across +/-180 degrees at close contact.
            // EyeLine sits 142 mm above and 130 mm ahead of the head pivot.
            sight -= Quaternion.Euler(0f, turn, -5f) * new Vector3(0f, .142f, .130f);
            float distance = Mathf.Sqrt(target.x*target.x + target.z*target.z);
            float shift = Mathf.Atan2(target.z*sight.x - target.x*sight.z,
                                      target.x*sight.x + target.z*sight.z) * Mathf.Rad2Deg;
            float maskYaw = Mathf.Clamp(bearing + Ease(.65f, .95f, distance) * shift, -95f, 95f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(sight.y, Mathf.Sqrt(sight.x*sight.x + sight.z*sight.z)) * Mathf.Rad2Deg, -18f, 32f);
            head.Face(transform.rotation * Quaternion.Euler(
                Mathf.Lerp(19f, pitch, snap) - 4f * (snap - follow) + 1.5f * shiver,
                Mathf.Lerp(-13f, maskYaw, snap) + shiver,
                -28f + 32f * snap - 9f * follow + 5f * shiver));
            Mouth(.12f + .19f * snap + .59f * snarl - .08f * recoil + .045f * shiver);
            badge.Turn(-lean - 5f - 17f * (snarl - recoil), 0f, 9f * coil - 6f * shiver);
            tails.Turn(10f + 9f * snarl, -8f * follow, 2f * shiver);
            foreach (var limb in sides)
            {
                float s = limb.sign;
                float throwArm = limb.sleeved ? snarl : .38f * Ease(1.02f, 1.49f, t);
                limb.strand.Turn(-3f - 12f * (snap - follow) + 3f * shiver,
                                 -turn * .25f * (snap - follow), 8f * coil - 3f * snarl + 3f * s * shiver);
                limb.plant = transform.position + transform.rotation * new Vector3(.091f*s, .07f, .106f*s - .023f);
                limb.sole = transform.rotation;
                PlantLeg(limb, transform.forward);
                limb.arm.Turn(-lean - 13f - 67f * throwArm + 3f * recoil, -s * (6f + 7f * throwArm),
                              s * (18f - 9f * throwArm + 2f * shiver));
                limb.lower.Turn(-14f - 20f * coil - 8f * throwArm, 5f * s, -s * (14f + 8f * throwArm));
                limb.hand.Turn(12f + 16f * throwArm - 7f * shiver, -s * (47f + 29f * throwArm), 22f*s);
            }
            BlendFilm(weight);
        }
        // Run after the director moves the actual hinge. The pull follows the
        // nickel handle during BOTH the rattle and the full 96-degree swing.
        // Consume one fresh pose per solve so pausing cannot accumulate twists.
        void LateUpdate()
        {
            if (!needsGrip || !Ready || !LockerDoor) return;
            needsGrip = false;
            var arm = sides[0].sign > 0 ? sides[0] : sides[1];
            Vector3 grip = LockerDoor.TransformPoint(new Vector3(.560f, 1.1265f, -.096f));
            Vector3 wrist = grip - LockerDoor.forward * .093f + transform.up * .070f;
            Vector3 shoulder = arm.arm.Position;
            float upper = Vector3.Distance(shoulder, arm.lower.Position);
            float fore = Vector3.Distance(arm.lower.Position, arm.hand.Position);
            Vector3 toward = wrist - shoulder;
            if (toward.sqrMagnitude < .0001f || upper < .01f || fore < .01f) return;
            float distance = Mathf.Clamp(toward.magnitude, Mathf.Abs(upper-fore)+.001f, upper+fore-.001f);
            Vector3 axis = toward.normalized;
            Vector3 outDown = transform.right*.46f - transform.up - transform.forward*.15f;
            Vector3 pole = Vector3.ProjectOnPlane(outDown, axis);
            if (pole.sqrMagnitude < .0001f) pole = Vector3.ProjectOnPlane(transform.right, axis);
            float along = (upper*upper + distance*distance - fore*fore) / (2*distance);
            float offset = Mathf.Sqrt(Mathf.Max(0, upper*upper - along*along));
            Vector3 elbowVector = axis * along + pole.normalized * offset;
            float weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.22f,openingTime));
            arm.arm.Aim(arm.lower.Position - shoulder, elbowVector, weight);
            arm.lower.Aim(arm.hand.Position - arm.lower.Position, shoulder + axis*distance - arm.lower.Position, weight);
            arm.hand.Aim(arm.hand.FingerAxis, grip - arm.hand.Position, weight);
        }

        // Two-link leg solve uses the real Blender knee and ankle offsets.
        // In stance the shoe stays level; in swing it lifts clear of the floor.
        static void Feet(Side limb, float dip, float advance, float lift)
        {
            const float a = .480051f, b = .460977f;
            float h = .940f - dip - lift;
            float z = advance - .023f;
            float d = Mathf.Clamp(Mathf.Sqrt(h*h+z*z), .05f, a+b-.00001f);
            float alpha = Mathf.Acos(Mathf.Clamp((a*a+d*d-b*b)/(2*a*d), -1,1));
            float bend = Mathf.Acos(Mathf.Clamp((d*d-a*a-b*b)/(2*a*b), -1,1));
            float thigh = (-Mathf.Atan2(z,h)-alpha)*Mathf.Rad2Deg + .8355f;
            float knee = bend*Mathf.Rad2Deg - 4.567f;
            limb.thigh.Turn(thigh);
            limb.shin.Turn(knee);
            limb.shoe.Turn(-thigh-knee + 23*lift);
        }

        void Mouth(float open)
        {
            open = Mathf.Clamp01(open);
            jaw.Offset(.006f*open,-.102f*open,.009f*open);
            jaw.Turn(11*open, 1.3f*open, -4.5f*open);
            throat.Stretch(1 + 1.63f*open);
        }

        // Stillness, snap and hold are deterministic for both locker and aisle catches.
        void FrightPose(float t)
        {
            float snap = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.108f,.32f,t));
            float hold = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.58f,t));
            float shake = hold * (.53f*Mathf.Sin(23*t) + .23f*Mathf.Sin(38*t));
            float lean = 13.7f + 9.4f*snap;
            float dip = .031f+.066f*snap;
            hips.Offset(0,-dip,.018f*snap);
            hips.Turn(0);
            coat.Turn(lean,0,1.2f*(1-snap));
            head.Offset(.012f*shake,.008f-.022f*snap,.006f+.06f*snap);
            head.Turn(-lean-1.3f+1.4f*shake,0,-15+14*snap+5*shake);
            Mouth(.19f+.79f*snap-.053f*hold+.064f*shake);
            badge.Turn(-lean-16);
            tails.Turn(6+9*snap);
            foreach (var limb in sides)
            {
                float s = limb.sign, ext = snap*(limb.sleeved ? 1 : .92f);
                Feet(limb,dip,.075f*s,0);
                limb.strand.Turn(-1-4*snap+shake,3.5f*s,6.5f*(1-snap)+s*6.6f*snap);
                limb.arm.Turn(-42-49*ext,-7*s,s*(21-14*ext));
                limb.lower.Turn(-27-16*ext,4*s,-s*(22+7*ext));
                limb.hand.Turn(22,-87*s,21*s);
            }
        }

        void OnGUI()
        {
            if (problem == null) return;
            GUI.depth = -10000;
            GUI.Box(new Rect(16,16,Mathf.Max(240,Screen.width-32),68),problem);
        }

        void OnDestroy()
        {
            foreach (var mat in finishes.Values) if (mat) Destroy(mat);
            if (visual) Destroy(visual.gameObject);
        }
    }
}
