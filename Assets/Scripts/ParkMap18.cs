using UnityEngine;
namespace LastShutter
{
    internal sealed partial class SliceDisplay
    {
        void ParkMap18(Vector3 p, Vector3 buddy,bool live)
        {
            float x=(w-920f)*.5f,y=(h-560f)*.5f;
            Vector2 MapPoint(float wx,float wz)=>new Vector2(x+52+(wx+34)*15f,y+484-(wz-13)*15f);
            void Puck(float wx,float wz,string t,Color color,int side=1)
            {
                var a=MapPoint(wx,wz);Fill(a.x-4,a.y-4,8,8,color);
                Text(side==1?a.x+9:a.x-144,a.y-11,135,22,t,13,color,true);
            }
            Fade(.86f);Fill(x,y,920,560,Night);Fill(x,y,920,3,Tide);
            Text(x+25,y+14,660,35,L10n.T("B2 / CAR PARK","B2 / TEMPAT LETAK KERETA"),24,Paper,true);
            Text(x+747,y+18,147,24,"M / ESC",15,Tide,true);
            Fill(x+24,y+63,872,1,Rim);
            var tl=MapPoint(-34,38);Fill(tl.x,tl.y,360,375,EastFloor);Fill(tl.x+2,tl.y+2,356,371,Dim);
            for(int i=0;i<4;i++) {var a=MapPoint(-30+i*5,14);var b=MapPoint(-30+i*5,33);Stroke(a,b,1f,Rim);}
            Puck(-23,35.5f,L10n.T("RAMP","TANJAKAN"),Gold);
            Puck(-28,28,"A",Tide);Puck(-23,28,"B",Tide);Puck(-18,28,"C",Tide);
            Puck(-28,17.5f,"CCTV",Paper);Puck(-18,16,L10n.T("LIFT","LIF"),Paper);
            if(live && buddy.y< -8.5f){var a=MapPoint(buddy.x,buddy.z);Diamond(a,13,CyanGuard);}
            var me=MapPoint(p.x,p.z);Diamond(me,13,RouteInk);
            float sx=x+456;Text(sx,y+95,440,28,L10n.T("VEHICLE EXIT / FREIGHT ACCESS","LALUAN KENDERAAN / LIF BARANG"),18,Tide,true);
            Text(sx,y+144,424,28,L10n.T("01   Inspect the CCTV station.","01   Periksa stesen CCTV."),16,Paper);
            Text(sx,y+184,424,28,L10n.T("02   Follow the signed gate posts.","02   Ikut tanda pada tiang pintu."),16,Paper);
            Text(sx,y+224,424,28,L10n.T("03   Cross the open ramp to escape.","03   Keluar melalui tanjakan terbuka."),16,Paper);
            Fit(sx,y+310,422,36,L10n.T("The freight lift returns to B1 at any time.","Lif barang boleh kembali ke B1 pada bila-bila masa."),14,Grey);
            Text(x+45,y+514,210,24,L10n.T("YOU","ANDA"),14,RouteInk,true);
            if(live)Text(x+245,y+514,186,24,L10n.T("PARTNER","RAKAN"),14,CyanGuard,true);
        }
    }
}
