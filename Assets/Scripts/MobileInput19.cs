// Local input sampling only. These are the same player inputs used by keyboard;
// the existing range, role, stage, stamina, and server checks remain the authority.
using UnityEngine;
using System.Runtime.InteropServices;
namespace LastShutter {
 internal static class MobileInput19 {
  [StructLayout(LayoutKind.Sequential)]
  struct Frame { public int enabled, held, down; public float x,z,yaw,pitch; }
  static Frame sample;
  static int lastFrame=-1, prevMode=-1, prevFlags=-1;
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern void TW19_ReadInput(out Frame f);
  [DllImport("__Internal")] static extern void TW19_SetView(int mode,int flags);
#endif
  static void Read() {
#if UNITY_WEBGL && !UNITY_EDITOR
   if(lastFrame==Time.frameCount)return;
   lastFrame=Time.frameCount; TW19_ReadInput(out sample);
#endif
  }
  internal static bool Active { get { Read();return sample.enabled!=0; } }
  internal static void View(int mode,int flags){
#if UNITY_WEBGL && !UNITY_EDITOR
   if(!Active){prevMode=prevFlags=-1;return;}
   if(mode!=prevMode||flags!=prevFlags){TW19_SetView(mode,flags);prevMode=mode;prevFlags=flags;}
#endif
  }
  static int Bit(KeyCode k){
   switch(k){case KeyCode.E:return 1<<0;case KeyCode.I:return 1<<1;case KeyCode.F:return 1<<2;
   case KeyCode.LeftShift:return 1<<3;case KeyCode.J:return 1<<4;case KeyCode.M:return 1<<5;
   case KeyCode.P:return 1<<6;case KeyCode.G:return 1<<7;case KeyCode.X:return 1<<8;case KeyCode.B:return 1<<9;
   case KeyCode.Q:return 1<<10;case KeyCode.R:return 1<<11;case KeyCode.T:return 1<<12;case KeyCode.Space:return 1<<13;
   case KeyCode.Alpha1:return 1<<14;case KeyCode.Alpha2:return 1<<15;case KeyCode.Alpha3:return 1<<16;case KeyCode.Alpha4:return 1<<17;
   case KeyCode.LeftArrow:return 1<<18;case KeyCode.RightArrow:return 1<<19;case KeyCode.LeftBracket:return 1<<20;case KeyCode.RightBracket:return 1<<21;
   case KeyCode.Tab:return 1<<22;case KeyCode.Return:return 1<<23;case KeyCode.Escape:return 1<<24;case KeyCode.V:return 1<<25;
   case KeyCode.H:return 1<<26;case KeyCode.N:return 1<<27;case KeyCode.C:return 1<<28;default:return 0;}
  }
  internal static bool LeaveRoom {get{Read();return sample.enabled!=0&&(sample.down&(1<<29))!=0;}}
  internal static bool Down(KeyCode key){if(Input.GetKeyDown(key))return true;Read();return sample.enabled!=0&&(sample.down&Bit(key))!=0;}
  internal static bool Held(KeyCode key){if(Input.GetKey(key))return true;Read();return sample.enabled!=0&&(sample.held&Bit(key))!=0;}
  internal static Vector2 Motion {get{Read();return new Vector2(sample.x,sample.z);}}
  internal static Vector2 Look {get{Read();return new Vector2(sample.yaw,sample.pitch);}}
 }
 public sealed partial class SliceDemo {
  // Notify the local touch HUD of presentation context only; never change gameplay here.
  void Touch19Context(){
   if(!MobileInput19.Active)return;
   int mode=0,flags=0; bool paired=duo!=null;
   if(paired)flags|=1;
   if(paired && IsHost) flags|=2;
   if(!reloading && stage!=Stage.Fault && CoopNetClient.AllowGameplay && (!paired || (CoopNetClient.Active && !CoopNetClient.LinkHeld))){
    if(EpilogueActive)mode=10;
    else if(paired && duo.result!=0){mode=9;if(SecretEnding)flags|=16;}
    else if(!paired && stage==Stage.Title){mode=1;if(NightShiftUnlocked)flags|=4;}
    else if(!paired && (stage==Stage.Caught||stage==Stage.Escaped)){mode=9;if(CanRetryDispatch)flags|=8;if(SecretEnding)flags|=16;}
    else if(ReadingRecord)mode=5;
    else if(paused){mode=6;if(Practice)flags|=32;if(muted)flags|=512;if(hud!=null&&hud.ReducedMotion)flags|=1024;}
    else if(mapOpen)mode=4;
    else if(Filming || (paired&&duo.movie!=0))mode=8;
    else if(paired&&Trapped)mode=7;
    else if(cctv!=null&&cctv.Viewing)mode=3;
    else if(Playing && player){
     if(player.Hidden)mode=11;else {
      mode=2;
      if(Time.unscaledTime<caseBookUntil)flags|=64;
      if(paired ? duo.installed&&!duo.Powered&&Reach(guard,CoopId.Breaker) : available==ActionPoint.Relay)flags|=128;
      if(Optional17Usable && Here.x< -17f && Here.x> -22f && Mathf.Abs(Here.z-27.7f)<2.5f && Mathf.Abs(Here.y)<.65f)flags|=256;
     }
    }
   }
   MobileInput19.View(mode,flags);
  }
 }
}
