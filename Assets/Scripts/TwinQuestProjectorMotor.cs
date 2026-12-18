using UnityEngine;

namespace LastShutter
{
    // The projector's two spindles carry different film loads, so matching film
    // speed implies unequal RPM. The quest owns power/state and the screen.
    [DisallowMultipleComponent]
    public sealed class TwinQuestProjectorMotor : MonoBehaviour
    {
        Transform supply,takeup;
        GameObject lens;
        float supplyDeg,takeupDeg;
        internal void Prepare(Transform a,Transform b,GameObject c)
        { supply=a;takeup=b;lens=c;enabled=false; }
        internal void Lamp(bool lit)
        { if(lens && lens.activeSelf!=lit)lens.SetActive(lit); }
        internal void Run(bool on)
        { Lamp(on);if(enabled!=on)enabled=on; }
        void Update()
        {
            float dt=Time.deltaTime;
            // 4-perf 35mm: 24 fps uses approx 0.456 m/s; r=0.133 / 0.088 m.
            supplyDeg=Mathf.Repeat(supplyDeg+196.5f*dt,360f);takeupDeg=Mathf.Repeat(takeupDeg-296.9f*dt,360f);
            if(supply)supply.localRotation=Quaternion.AngleAxis(supplyDeg,Vector3.right);
            if(takeup)takeup.localRotation=Quaternion.AngleAxis(takeupDeg,Vector3.right);
        }
    }
}
