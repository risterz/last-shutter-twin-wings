using UnityEngine;

namespace LastShutter
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class SlicePlayer : MonoBehaviour
    {
        public const float EyeHeight = 1.62f;
        const float WalkSpeed = 3.05f, SprintSpeed = 5.65f;
        CharacterController body;
        Camera view;
        Light flash;
        Vector3 planar;
        float pitch, stepPhase, bob, recoveryDelay;
        bool paused, hidden, exhausted, skipLook, flashOn;

        public bool IsSprinting { get; private set; }
        // Actual foot travel this frame, not displacement due to a powered belt.
        public float GroundDistanceThisFrame { get; private set; }
        public bool BatteryBoost { get; private set; }
        public bool ReducedMotion { get; set; }
        public float Stamina { get; private set; } = 1f;
        public bool Paused
        {
            get => paused;
            set
            {
                if (value == paused) return;
                paused = value;
                skipLook = true;
                if (paused) StopMotion();
            }
        }

        // The sequence director owns the camera while inside the locker.
        public bool Hidden
        {
            get => hidden;
            set
            {
                if (hidden == value) return;
                hidden = value;
                StopMotion();
                if (body) body.enabled = !hidden;
                if (flash) flash.enabled = flashOn && !hidden;
                if (!hidden && view) ResetView();
            }
        }

        public void Configure(Camera view, Light flash)
        {
            this.view = view;
            this.flash = flash;
            body = GetComponent<CharacterController>();
            if (!body) body = gameObject.AddComponent<CharacterController>();
            body.height = 1.81f;
            body.radius = .30f;
            body.center = Vector3.up * (body.height * .5f);
            body.skinWidth = .025f;
            body.stepOffset = .13f;
            body.minMoveDistance = 0f;
            body.enabled = true;
            hidden = paused = exhausted = false;
            flashOn = true;
            if (flash) flash.enabled = true;
            Stamina = 1f;
            recoveryDelay = stepPhase = 0f;
            StopMotion();
            if (view.transform.parent != transform) view.transform.SetParent(transform, false);
            ResetView();
        }

        // A spare powers the long-throw lamp; the original beam remains usable
        // for the entire route even when the optional shop is skipped.
        public void FitBattery()
        {
            if (BatteryBoost) return;
            BatteryBoost = true;
            if (flash) { flash.intensity *= 1.45f; flash.range *= 1.32f; }
            Stamina = 1f;
            exhausted = false;
            recoveryDelay = 0f;
        }

        internal void CoopPower(bool equipped)
        {
            if (BatteryBoost == equipped) return;
            if (equipped) { FitBattery(); return; }
            BatteryBoost = false;
            if (flash) { flash.intensity /= 1.45f; flash.range /= 1.32f; }
        }

        internal void Drink()
        {
            Stamina = 1f;
            recoveryDelay = 0f;
            exhausted = false;
        }

        public void Travel(Vector3 at)
        {
            if (!body || !view || hidden) return;
            StopMotion();
            body.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.identity);
            ResetView();
            stepPhase = 0f;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        void ResetView()
        {
            skipLook = true;
            pitch = bob = 0f;
            view.transform.localPosition = Vector3.up * EyeHeight;
            view.transform.localRotation = Quaternion.identity;
        }

        void StopMotion()
        {
            GroundDistanceThisFrame = 0f;
            planar = Vector3.zero;
            IsSprinting = false;
        }

        void Update()
        {
            GroundDistanceThisFrame = 0f;
            if (paused || !body || !view) return;
            float dt = Mathf.Min(Time.deltaTime, .0667f);
            if (dt <= 0f) return;
            if (hidden) { Recover(dt, .32f); return; }

            // Mouse axes are deltas, not rates. Multiplying these by dt changes sensitivity with FPS.
            if (!skipLook)
            {
                float keyYaw = (MobileInput19.Held(KeyCode.RightArrow) ? 1f : 0f) - (MobileInput19.Held(KeyCode.LeftArrow) ? 1f : 0f);
                float keyPitch = (MobileInput19.Held(KeyCode.UpArrow) ? 1f : 0f) - (MobileInput19.Held(KeyCode.DownArrow) ? 1f : 0f);
                var touchLook=MobileInput19.Look;
                transform.Rotate(0f, Input.GetAxisRaw("Mouse X") * 1.8f + keyYaw * 110f * dt + touchLook.x, 0f);
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 1.8f - keyPitch * 80f * dt + touchLook.y, -83f, 83f);
            }
            skipLook = false;
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            if (MobileInput19.Down(KeyCode.F) && flash) flash.enabled = flashOn = !flashOn;

            int x = (MobileInput19.Held(KeyCode.D) ? 1 : 0) - (MobileInput19.Held(KeyCode.A) ? 1 : 0);
            int z = (MobileInput19.Held(KeyCode.W) ? 1 : 0) - (MobileInput19.Held(KeyCode.S) ? 1 : 0);
            var stick=MobileInput19.Motion;
            var keys=new Vector2(x,z).normalized;
            var axes=Vector2.ClampMagnitude(keys+stick,1f);
            Vector3 direction=transform.forward*axes.y + transform.right*axes.x;
            MovePlayer(direction, MobileInput19.Held(KeyCode.LeftShift) || MobileInput19.Held(KeyCode.RightShift), dt);
        }

        // The same world-space movement drives walking on both storeys and both
        // escalators. The view stays parented; only actual footwork creates bob.
        private void MovePlayer(Vector3 direction, bool sprintHeld, float dt)
        {
            GroundDistanceThisFrame = 0f;
            if (dt <= 0f || paused || hidden || !body || !body.enabled || !view) return;
            dt = Mathf.Min(dt, .0667f);
            bool run = !exhausted && sprintHeld && direction.sqrMagnitude > 0f;
            float acceleration = direction.sqrMagnitude > 0f ? 29f : 36f;
            planar = Vector3.MoveTowards(planar, direction * (run ? SprintSpeed : WalkSpeed), acceleration * dt);
            float distance = Escalator.Move(body, planar, dt);
            GroundDistanceThisFrame = distance;
            IsSprinting = run && distance > (WalkSpeed + .1f) * dt;
            if (IsSprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - dt / 4.8f);
                exhausted = Stamina <= 0f;
                recoveryDelay = .7f;
            }
            else Recover(dt, .20f);

            // Tie steps to ground covered rather than held keys, including when running into the desk.
            stepPhase = Mathf.Repeat(stepPhase + distance * (IsSprinting ? 2.62f : 3.12f), 2f * Mathf.PI);
            float amplitude = Mathf.Clamp01(distance / (WalkSpeed * dt)) * (IsSprinting ? .019f : .011f);
            bob = ReducedMotion ? 0f : Mathf.MoveTowards(bob, amplitude, .10f * dt);
            view.transform.localPosition = new Vector3(.52f * bob * Mathf.Sin(stepPhase),
                EyeHeight + bob * Mathf.Sin(stepPhase * 2f), 0f);
        }

        void Recover(float dt, float rate)
        {
            recoveryDelay -= dt;
            if (recoveryDelay <= 0f) Stamina = Mathf.Min(1f, Stamina + dt * rate * (BatteryBoost ? 1.28f : 1f));
            if (Stamina >= .22f) exhausted = false;
        }
    }
}
