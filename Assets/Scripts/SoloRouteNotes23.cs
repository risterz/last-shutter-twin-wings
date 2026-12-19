using System;
namespace LastShutter
{
    // Shift-local reading aid. No Unity, input, movement, scene, networking or save dependencies.
    internal sealed class SoloRouteNotes23
    {
        internal const float First=25f, Second=60f;
        int phase=-1;
        float seconds;
        internal int Tier => seconds>=Second?2:seconds>=First?1:0;
        internal bool Tripped {get;private set;}
        internal void See(int current,bool free,float dt)
        {
            if(current!=phase){phase=current;seconds=0;Tripped=false;}
            if(free && dt>0 && !float.IsInfinity(dt))
                seconds=Math.Min(Second,seconds+Math.Min(dt,.35f));
        }
        internal void RelayTripped(){if(phase==4)Tripped=true;}

        // Distinct steps of the actual B1/B2 exit branch prevent an old hint from sending
        // a guard away from the open gate. B2 retains a distinct phase for each call.
        internal static int Phase(int leg,bool b1,bool b2,bool gate,bool dispatch,int calls)
        {
            if(b2) return calls>=3?15:9+Math.Min(2,Math.Max(0,calls))*2+(dispatch?1:0);
            if(b1)return gate?8:7;
            return Math.Min(6,Math.Max(0,leg));
        }
        static string S(bool ms,string en,string bm){return ms?bm:en;}
        internal static string Place(int p,int night,bool ms)
        {
            if(p==0)return S(ms,"L2 · Dispatch","Aras 2 · Dispatch");
            if(p==1||p==2){
                if(night==0)return S(ms,"L2 · West gallery","Aras 2 · Galeri barat");
                if(night==1)return S(ms,"L2 · Stores entrance","Aras 2 · Pintu stor");
                if(night==2)return S(ms,"L2 · Stores east aisle","Aras 2 · Lorong timur stor");
                return S(ms,"L2 · Stores","Aras 2 · Stor");
            }
            if(p==3||p==4)return S(ms,"G · Cinema Walk, west wing","G · Cinema Walk, sayap barat");
            if(p==5)return S(ms,"G · Style & Tech, east wing","G · Style & Tech, sayap timur");
            if(p==6)return S(ms,"G · South shutter or east lift","G · Pintu gulung selatan atau lif timur");
            if(p==7||p==8)return S(ms,"B1 · Loading dock","B1 · Dok pemunggahan");
            if(p==15)return S(ms,"B2 · Vehicle ramp","B2 · Tanjakan kenderaan");
            return ((p-9)&1)==0?S(ms,"B2 · CCTV booth","B2 · Pondok CCTV"):S(ms,"B2 · Lane posts","B2 · Tiang lorong");
        }
        internal static string Landmark(int p,int night,bool upper,bool ms)
        {
            if(p<=2&&!upper)return S(ms,"At the atrium, the west escalator carries you up.","Di atrium, naik eskalator sebelah barat.");
            if(p>=3&&p<=6&&upper)return S(ms,"The east escalator returns to the ground floor.","Eskalator timur turun ke aras bawah.");
            switch(p){
            case 0:return S(ms,"From the upper landing, look for the Dispatch counter ahead.","Dari pelantar atas, cari kaunter Dispatch di hadapan.");
            case 1:case 2:
                if(night==0)return S(ms,"Check the cabinet by the gallery seats, left of Dispatch.","Cari kabinet dekat tempat duduk galeri, di kiri Dispatch.");
                if(night==1)return S(ms,"Look outside Stores, on the left of its doorway.","Cari di luar stor, di sebelah kiri pintu.");
                if(night==2)return S(ms,"Follow the aisle to the back right of Stores.","Ikut lorong ke bahagian belakang kanan stor.");
                return S(ms,"Beyond Dispatch, Stores is at the far end of the upper gallery.","Selepas Dispatch, stor berada di hujung galeri atas.");
            case 3:return S(ms,"Look for the power distribution stand in the west wing.","Cari panel agihan kuasa di sayap barat.");
            case 4:return S(ms,"The three numbered switches are next to the fuse panel.","Tiga suis bernombor terletak di sebelah panel fius.");
            case 5:return S(ms,"Cross the atrium from Cinema Walk to the security return desk.","Dari Cinema Walk, seberangi atrium ke kaunter pemulangan kad.");
            case 6:return S(ms,"For the main way out, head back towards the entrance where your shift began.","Untuk laluan utama, kembali ke pintu masuk tempat syif bermula.");
            case 7:return S(ms,"Find the hand crank beside the loading shutter.","Cari engkol tangan di sebelah pintu gulung dok.");
            case 8:return S(ms,"The raised shutter exposes the street doors beyond it.","Pintu gulung yang terangkat membuka laluan ke pintu jalan.");
            case 15:return S(ms,"The striped ramp is beyond the vehicle barrier.","Tanjakan berjalur terletak selepas palang kenderaan.");
            default:return ((p-9)&1)==0?S(ms,"The dispatch monitor is in the booth near the freight lift.","Monitor arahan berada di pondok berhampiran lif barang."):S(ms,"Match the booth's call to a letter on the row of posts.","Padankan panggilan dari pondok dengan huruf pada tiang lorong.");
            }
        }
        internal static string Detail(int p,bool ms)
        {
            switch(p){
            case 0:return S(ms,"The feed diagram stands beside the counter. Taking the pass copies the order to your map.","Rajah urutan suis ada di sebelah kaunter. Apabila pas diambil, urutan itu dicatat pada peta.");
            case 1:return S(ms,"Face the cabinet from the aisle. Use the pass to open it before taking the fuse.","Berdiri di hadapan kabinet. Gunakan pas untuk membukanya sebelum mengambil fius.");
            case 2:return S(ms,"The door is unlocked. Look inside the cabinet for the spare cartridge.","Pintu kabinet sudah dibuka. Cari kartrij fius gantian di dalamnya.");
            case 3:return S(ms,"The empty socket and the numbered switches are separate. Fit the fuse first.","Soket kosong dan suis bernombor ialah dua bahagian berbeza. Pasang fius dahulu.");
            case 4:return S(ms,"The Dispatch note is still on your map. The panel remembers correct contacts if you step away.","Nota Dispatch masih ada pada peta. Suis yang betul kekal aktif jika anda beredar.");
            case 5:return S(ms,"Look for the small badge in its tilted cradle, not the CCTV monitor.","Cari kad kecil pada pemegang yang condong, bukan pada monitor CCTV.");
            case 6:return S(ms,"Your card also opens the east lift to B1. That longer route is optional.","Kad anda juga membuka lif timur ke B1. Laluan yang lebih jauh itu tidak wajib.");
            case 7:return S(ms,"The ratchet holds when you let go. The return lift is still available.","Engkol tidak berpusing balik apabila dilepaskan. Lif pulang masih boleh digunakan.");
            case 8:return S(ms,"Go through the opening to reach the exit, not back to the crank.","Lalui bukaan itu untuk ke pintu keluar. Tak perlu kembali ke engkol.");
            case 15:return S(ms,"Wait until the barrier is fully up, then cross to the marked ramp.","Tunggu palang terangkat sepenuhnya, kemudian pergi ke tanjakan bertanda.");
            default:return ((p-9)&1)==0?S(ms,"Working alone, you can send the CCTV call and answer it yourself.","Dalam mod solo, anda boleh hantar panggilan CCTV dan jawab sendiri."):S(ms,"A wrong post does not erase completed calls. Return to the booth after a match.","Tiang yang salah tidak memadam panggilan yang selesai. Kembali ke pondok selepas padanan betul.");
            }
        }
        internal static string Recovery(bool ms){return S(ms,"The feeds tripped. Only the switches reset; you still have the fuse and Dispatch note.","Bekalan terputus. Hanya suis ditetapkan semula; fius dan nota Dispatch masih ada.");}
    }
}
