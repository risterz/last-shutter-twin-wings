using UnityEngine;
namespace LastShutter {
 public sealed partial class SliceDemo {
  readonly CoopSessionState bag18Solo=new CoopSessionState();
  CoopSessionState B18S => duo??bag18Solo;
  internal bool Bag18Started => B18S.bag18Evidence!=0;
  int Bag18Actor => duo==null ? 0 : guard;
  // Note: layout chooses world positions, board identity follows the immutable room seed as well.
  int Bag18Layout => Mathf.Clamp(Ah18EvidenceSeed,0,3);
  int Bag18Seed => unchecked((duo!=null?duo.seed:(NightShift?NightSeed:17))*31+Bag18Layout*131);
  static readonly string[] Bag18Names={"Nadia","Irfan","Mei Lin","Kumar"};
  static readonly Vector2[] Bag18East={new Vector2(18,14),new Vector2(16.6f,31),new Vector2(28,31),new Vector2(16.6f,25.5f)};
  static readonly Vector2[] Bag18West={new Vector2(-16.6f,31),new Vector2(-16.6f,25.5f),new Vector2(-28,31),new Vector2(-18,14)};
  Bag18Art bagArt; int bagLayoutShown=-1,bagChoice,bagReading=-1;float bagPageUntil;
  GUIStyle bagHead,bagInk,bagCaption;
  static int Bag18Spot(int id) {if(id>=123 && id<=126)return 3;return id==127?4:id-120;}
  static float Bag18Yaw(int spot,int l) => spot==2?90:spot==3?-90:spot==4?180:(spot==0?l==3:l==1)?180:0;
  internal static Vector3 Bag18Prop(int spot,int l) {
   if(spot==2)return new Vector3(19.385f,1.28f,27.7f);
   if(spot==3)return new Vector3(-19.385f,1.30f,27.7f);
   if(spot==4)return new Vector3(-2.11f,5.22f,36.285f);
   Vector2 p=spot==0?Bag18East[l]:Bag18West[l];float front=Bag18Yaw(spot,l)==0?1:-1;
   return new Vector3(p.x,.478f,p.y+.15f*front);
  }
  static Vector3 B18Face(int k,int l) {
   // Bench colliders extend higher than their visual seat. Validate to the
   // actual front edge/legitimate approach, rather than through the old collider.
   Vector3 d=(Quaternion.Euler(0,Bag18Yaw(k,l),0)*Vector3.forward);
   return Bag18Prop(k,l)+d*(k<2?.40f:k==4?.232f:.18f)+(k<2?Vector3.up*.20f:Vector3.zero);
  }
  float Bag18Range(int i,int spot) {
   if(spot<0||spot>4||!Guard17Able(i))return float.PositiveInfinity;
   Vector3 f=IsCoop?Feet(i):Here;if(Mathf.Abs(f.y-(spot==4?4:0))>.60f)return float.PositiveInfinity;
   Vector3 a=B18Face(spot,Bag18Layout),v=f-a,d=Quaternion.Euler(0,Bag18Yaw(spot,Bag18Layout),0)*Vector3.forward;
   float along=Vector3.Dot(v,d);float rr=v.x*v.x+v.z*v.z;
   if(along<-.05f||rr>1.8f*1.8f)return float.PositiveInfinity;
   return Physics.Linecast(f+Vector3.up*SlicePlayer.EyeHeight,a,1<<8,QueryTriggerInteraction.Ignore)?float.PositiveInfinity:rr;
  }
  int Bag18Target() {
   if(!Optional17Usable)return -1;
   int slot=-1;float best=float.PositiveInfinity;
   for(int k=0;k<5;k++){if(k==0&&B18S.bag18Outcome>0)continue;float d=Bag18Range(Bag18Actor,k);if(d<best){best=d;slot=k;}}
   return slot<0?-1:slot==3?123+bagChoice:slot==4?127:120+slot;
  }
  bool Bag18Apply(int actor,int id,int extra) {
   if(extra!=0||id<120||id>127||(IsCoop&&!IsHost)||float.IsInfinity(Bag18Range(actor,Bag18Spot(id))))return false;
   var s=B18S;return BagTrail18.Apply(ref s.bag18Evidence,ref s.bag18Outcome,Bag18Seed,actor,id,IsCoop);
  }
  static string B18(string en,string ms)=>L10n.T(en,ms);
  string Bag18BenchName(int k){
   int l=Bag18Layout;
   if(k==0) {
    if(l==0)return B18("East concourse, bench by the lifts","Ruang legar timur, bangku dekat lif");
    if(l==1)return B18("Style & Tech, inner north bench","Style & Tech, bangku utara sebelah dalam");
    if(l==2)return B18("Style & Tech, outer north bench","Style & Tech, bangku utara sebelah luar");
    return B18("Style & Tech, inner south bench","Style & Tech, bangku selatan sebelah dalam");
   }
   if(l==0)return B18("Cinema Walk, inner north bench","Cinema Walk, bangku utara sebelah dalam");
   if(l==1)return B18("Cinema Walk, inner south bench","Cinema Walk, bangku selatan sebelah dalam");
   if(l==2)return B18("Cinema Walk, outer north bench","Cinema Walk, bangku utara sebelah luar");
   return B18("West concourse, bench by the lifts","Ruang legar barat, bangku dekat lif");
  }
  static string B18Till(int c)=>((c&1)==0?"A":"B");
  static string B18Locker(int c)=>((c&2)==0?"12":"27");
  static string B18Stamp(int c)=>((c&4)==0?B18("circle","bulatan"):B18("star","bintang"));
  string B18Voice(int c) => B18("I left my bag on the bench. My claim stub has a "+B18Stamp(c)+" punched in it. Please leave the bag at Dispatch. I'll come back tomorrow.",
                                  "Saya tertinggal beg di bangku. Keratan tuntutan saya ditebuk dalam bentuk "+B18Stamp(c)+". Tolong tinggalkan beg di Dispatch. Saya akan datang semula esok.");
  string B18Sources(int e,int c) => B18("Till ","Kaunter ")+((e&1)>0?B18Till(c):"?")+"   /   "+B18("Locker ","Loker ")+((e&2)>0?B18Locker(c):"?")+"   /   "+B18("Punch ","Tebukan ")+((e&4)>0?B18Stamp(c):"?");
  string Bag18Lead() {
   var s=B18S;int e=s.bag18Evidence;string data=B18Sources(e,BagTrail18.Codes(Bag18Seed));
   if(s.bag18Outcome!=0)return Bag18Debrief()+(s.bag18Outcome==1?B18(" Optional: return it to L2 Dispatch, or escape now."," Pilihan: pulangkan di Dispatch Aras 2, atau keluar sekarang."):"");
   if(e==7)return data+B18(". Compare all four forms on the WEST directory.",". Bandingkan empat borang di direktori BARAT.");
   return (e==0?"":data+"\n")+((e&1)==0?B18("Receipt: ","Resit: ")+Bag18BenchName(0)+". ":"")+((e&2)==0?B18("Tag: ","Tag: ")+Bag18BenchName(1)+". ":"")+((e&4)==0?B18("Message: phone on the EAST directory.","Mesej: telefon di direktori TIMUR."):"");
  }
  internal string Bag18Debrief() {
   var s=B18S;if(s.bag18Evidence==0)return null;
   string who=Bag18Names[BagTrail18.Answer(Bag18Seed)];
   if(s.bag18Outcome==2)return B18("Bag returned to Dispatch for "+who+".","Beg dipulangkan ke Dispatch untuk "+who+".");
   if(s.bag18Outcome==1)return B18("Owner identified: "+who+". Bag not returned.","Pemilik dikenal pasti: "+who+". Beg belum dipulangkan.");
   return B18("Unclaimed bag: ","Beg tidak dituntut: ")+CoopSessionState.Bits(s.bag18Evidence)+B18("/3 clues logged; owner not confirmed.","/3 petunjuk dicatat; pemilik belum disahkan.");
  }
  string Bag18Prompt() {
   int id=Bag18Target();if(id<0)return null;
   if(id==120)return B18("Inspect the receipt tucked into the overnight bag","Periksa resit di dalam beg");
   if(id==121)return B18("Read the lost-property locker tag","Baca tag loker barang hilang");
   if(id==122)return B18("Play the concierge voicemail · transcript available","Mainkan mel suara kaunter · transkrip tersedia");
   if(id==127)return B18S.bag18Outcome==1?B18("Return the identified bag to Dispatch","Pulangkan beg ke Dispatch"):B18("Dispatch • property collection box","Dispatch • peti barang hilang");
   if(B18S.bag18Outcome!=0)return B18("Review the matched claim","Semak tuntutan yang sepadan");
   return B18("Compare claim: ","Bandingkan tuntutan: ")+Bag18Names[bagChoice]+B18("  •  [ / ] browse","  •  [ / ] semak");
  }
  void Bag18Tick(float dt) {
   if(!player)return;
   if(!bagArt){var g=new GameObject("GALERI SERI / lost property office");g.transform.SetParent(transform,false);bagArt=g.AddComponent<Bag18Art>();bagArt.Build();}
   int l=Bag18Layout;if(l!=bagLayoutShown){for(int i=0;i<5;i++)bagArt.Place(i,Bag18Prop(i,l),Bag18Yaw(i,l));bagArt.Stamp(BagTrail18.Codes(Bag18Seed));bagLayoutShown=l;bagReading=-1;bagChoice=0;}
   if(bagArt.props[0].activeSelf!=(B18S.bag18Outcome==0))bagArt.props[0].SetActive(B18S.bag18Outcome==0);
   if(bagArt.phone)bagArt.phone.mute=muted;
   if(!Optional17Usable){bagReading=-1;if(bagArt.phone&&bagArt.phone.isPlaying)bagArt.phone.Stop();return;}
   int id=TwOptional21?twHit21.id:Bag18Target();if(id>=123&&id<=126){
    if(MobileInput19.Down(KeyCode.LeftBracket))bagChoice=(bagChoice+3)%4;
    if(MobileInput19.Down(KeyCode.RightBracket))bagChoice=(bagChoice+1)%4;
    id=123+bagChoice;
   }
   if((!MobileInput19.Down(KeyCode.I)&&!TwOptional21)||id<120||id>127)return;
   if(id<=122) {
    int k=id-120;bagReading=k;bagPageUntil=Time.unscaledTime+(k==2?11f:6.5f);
    if(k==2){int s=(BagTrail18.Codes(Bag18Seed)>>2)&1;bagArt.phone.Stop();if(!muted&&bagArt.calls[s])bagArt.phone.PlayOneShot(bagArt.calls[s]);}
   } else if(id<=126) {
    if(B18S.bag18Outcome==0 && B18S.bag18Evidence!=7)Notify(B18("Missing evidence. The forms are still here when you return.","Bukti belum lengkap. Borang ini boleh disemak lagi nanti."),3f);
    else if(B18S.bag18Outcome==0 && id-123!=BagTrail18.Answer(Bag18Seed)) Notify(B18("Mismatch. Check all three entries; your notes are safe.","Tidak sepadan. Semak ketiga-tiga butiran; nota anda masih ada."),3.2f);
   } else if(B18S.bag18Outcome!=1) Notify(B18S.bag18Outcome==2?Bag18Debrief():B18("Only identified bags may be returned.","Hanya beg dengan pemilik yang telah dikenal pasti boleh dipulangkan."),3f);
  }
  internal void Bag18Draw() {
   if(!Optional17Usable||hud.Clean)return;
   int id=Bag18Target();bool board=id>=123&&id<=126;bool read=bagReading>=0&&Time.unscaledTime<bagPageUntil&&id==120+bagReading;
   if(!board&&!read)return;
   int seed=Bag18Seed,c=BagTrail18.Codes(seed);
   var matrix=GUI.matrix;var color=GUI.color;
   try{
    bool mobile19=MobileViewport19.Active;float k=mobile19?Mathf.Min(Screen.width/690f,Screen.height/435f):Mathf.Min(Screen.width/1050f,Screen.height/670f);if(k<=0)return;
    GUI.matrix=Matrix4x4.Scale(Vector3.one*k);GUI.color=Color.white;
    if(bagHead==null){
     bagHead=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold,wordWrap=true,padding=new RectOffset(0,0,0,0)};bagHead.normal.textColor=new Color32(232,208,150,255);
     bagInk=new GUIStyle(bagHead){fontStyle=FontStyle.Normal,fontSize=16};bagInk.normal.textColor=new Color32(232,232,216,255);
     bagCaption=new GUIStyle(bagInk){fontSize=14};bagCaption.normal.textColor=new Color32(174,206,194,255);
    }
    float w=mobile19?Mathf.Min(482f,Screen.width/k*.69f):428f;float x=mobile19?(Screen.width/k-w)*.5f:Screen.width/k-w-18,y=mobile19?Screen.height/k*.16f:82f;
    string body,title;
    if(board){
     title=B18("PROPERTY CLAIMS   /   COUNTER 04","TUNTUTAN BARANG   /   KAUNTER 04");
     var u=B18S;string rows="";for(int j=0;j<4;j++) {
      int b=BagTrail18.Record(seed,j); rows+=(j==bagChoice?"▸ ":"   ")+Bag18Names[j]+"     "+B18Till(b)+"   /   "+B18Locker(b)+"   /   "+B18Stamp(b)+"\n";
     }
     body=B18("Evidence: ","Bukti: ")+B18Sources(u.bag18Evidence,c)+"\n\n"+rows+"\n"+(u.bag18Outcome>0?Bag18Debrief():B18("[ / ]  Browse      I  Confirm claimant","[ / ]  Pilih      I  Sahkan pemilik"));
    }else if(bagReading==0){
     title=B18("THERMAL RECEIPT   /   21:46","RESIT TERMAL   /   21:46");
     body=B18("Rain sleeve  ×  1     RM 4.00\nCash till ","Sarung hujan  ×  1     RM 4.00\nKaunter tunai ")+B18Till(c)+B18("\nTucked into the green bag’s stitched handle.","\nTerselit pada pemegang beg hijau.");
    }else if(bagReading==1){
     title=B18("BRASS LOCKER TAG   /   LOST PROPERTY","TAG LOKER LOYANG   /   BARANG HILANG");
     body=B18("Locker ","Loker ")+B18Locker(c)+B18("\nBack engraving: return to the owner of the green overnight bag.","\nUkiran belakang: pulangkan kepada pemilik beg hijau.");
    }else{title=B18("CONCIERGE VOICEMAIL   /   TRANSCRIPT","MEL SUARA KAUNTER   /   TRANSKRIP");body="“"+B18Voice(c)+"”";}
    float h=43+Mathf.Max(48,bagInk.CalcHeight(new GUIContent(body),w-36))+17;
    CaseRect17(new Rect(x,y,w,h),new Color(.03f,.067f,.064f,.97f));CaseRect17(new Rect(x,y,3,h),new Color(.79f,.62f,.31f,1));
    GUI.Label(new Rect(x+16,y+9,w-31,28),title,bagHead);GUI.Label(new Rect(x+16,y+41,w-32,h-44),body,bagInk);
   }finally{GUI.color=color;GUI.matrix=matrix;}
  }
 }
}
