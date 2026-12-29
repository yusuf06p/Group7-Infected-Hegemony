using System.Collections.Generic;
using UnityEngine;
using Hegemony.Port;

// Biten odalar arasındaki geçişlerde açıkta kalan blokaj yüzeylerini kapatır:
// kapı söveleri, dış kapı üstü ve mührün yan yuvası. Eşya ve düşman blokları yerinde kalır.
internal sealed partial class HallKit
{
    internal static void Trim(Transform parent,List<Object> owned){
        var shader=Resources.Load<Shader>("HallKit");
        if(!shader)return;
        var kit=new HallKit(shader,owned);      // R9 enerjisiyle kararmayan ayrı malzeme
        // konum, ön yön, genişlik, yükseklik, öne ve arkaya derinlik
        kit.Reveal(2,23,90,2,3,1.02f,.46f);      // R2 → R3 bakım geçidi, ön yüz koridor
        kit.Reveal(7,18,180,2,3,.42f,.75f);      // R3 → R5
        kit.Reveal(7,16,180,2,3,.27f,.27f);
        kit.Reveal(14,20,90,2,3,.30f,.27f);      // R3 → R4
        kit.Reveal(14,56,90,4,3,.46f,.42f);      // R8 → R9
        kit.Reveal(-14,56,-90,4,3,.46f,.27f);    // R8 → R19, yalnızca söve
        kit.Reveal(25,46,0,2,3,.42f,.27f);       // R9 → R10
        kit.Reveal(28,62,0,4,3,.42f,.42f);       // R9 → R11
        kit.Reveal(34,67,90,2,2.6f,.42f,.42f);   // R11 → R12
        kit.Reveal(28,80,0,4,3,.42f,.27f);       // R11 → R13
        kit.ServiceLintel();
        kit.EntryLining();
        kit.Flush("Geçişler • Söve ve eşik",parent);
    }

    // Ön yüz: yaw 0 güney, 90 batı, 180 kuzey, -90 doğu.
    void Reveal(float x,float z,float yaw,float w,float h,float front,float back){
        At(new Vector3(x,0,z),yaw);
        float mid=(front-back)/2,depth=front+back;
        for(int s=-1;s<=1;s+=2){
            float face=s*(w/2-.04f);
            Part(face+s*.08f,h/2,mid,.16f,h,depth,Navy,.012f);
            // Yatay bağlantı saclarını sövenin boyuna dağıt.
            for(int j=0;j<4;j++){
                float y=.36f+j*(h-.72f)/3;
                Part(face,y,mid,.026f,.09f,depth-.10f,Steel);
                Part(face-s*.012f,y,mid,.014f,.03f,depth-.18f,Ink);
            }
            Part(face+s*.07f,h/2,front,.19f,h,.05f,Steel,.018f);
            Part(face+s*.07f,h/2,-back,.19f,h,.05f,Steel,.018f);
        }
        Part(0,h+.05f,mid,w+.16f,.16f,depth,Navy,.012f);
        Part(0,h+.045f,front,w+.22f,.19f,.05f,Steel,.018f);
        Part(0,h+.045f,-back,w+.22f,.19f,.05f,Steel,.018f);
        Part(0,h-.038f,mid,w*.46f,.026f,.09f,Edge);
        Part(0,.006f,mid,w-.06f,.024f,depth,Steel);
        for(int s=-1;s<=1;s+=2)Part(0,.02f,mid+s*(depth/2-.06f),w-.08f,.012f,.05f,Edge);
    }
    // Bakım kapısının koridora bakan üst alnı.
    void ServiceLintel(){
        At(new Vector3(2,0,23),90);
        Part(0,3.86f,.62f,2.02f,1.52f,.74f,Navy,.02f);
        Part(0,3.90f,1.0f,1.74f,1.02f,.07f,Steel,.09f);
        Part(0,3.90f,1.045f,1.50f,.78f,.05f,Ink,.07f);
        for(int j=0;j<6;j++)Part(0,3.62f+j*.112f,1.075f,1.34f,.045f,.05f,Navy);
        for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)Bolt(s*.80f,3.90f+k*.42f,1.04f,.034f);
    }
    // Dış kapı açılınca geçit tavanının üstünde kalan boşluk ve mührün yan yuvası.
    void EntryLining(){
        At(new Vector3(-2,0,-7.42f),0);
        Part(2,5.47f,0,11.4f,1.12f,.14f,Navy);
        for(int j=-3;j<=3;j++){
            float x=2+j*1.42f;
            Part(x,5.49f,.10f,1.30f,.82f,.09f,Steel,.08f);
            Part(x,5.49f,.15f,1.06f,.58f,.05f,Navy,.05f);
            for(int s=-1;s<=1;s+=2)Bolt(x+s*.57f,5.49f+.32f,.15f,.03f);
        }
        Part(2,5.0f,.15f,11.3f,.10f,.10f,Edge);
        Part(2,5.965f,.27f,11.4f,.06f,.56f,Navy);
        At(new Vector3(-2,0,0),0);
        for(int s=-1;s<=1;s+=2){
            // Eski duvarın yüzü ±3,75 m. Kaplama 6 mm önünde, mühür kanadının arkasında.
            Part(s*3.89f,2.25f,0,.292f,4.5f,1.30f,Navy);
            Part(s*3.80f,2.25f,-.58f,.20f,4.5f,.12f,Steel,.02f);
            Part(s*3.80f,2.25f,.49f,.20f,4.5f,.08f,Steel,.02f);
        }
        // Üst alın ince kalır, arkadaki KARANTİNA tabelasını kesmez.
        Part(0,4.98f,-.275f,8,.96f,.04f,Navy);
        Part(0,4.492f,-.02f,8,.014f,.54f,Navy);
        // Koğuş geçidinin dar duvar uçları ve üst alnı
        At(new Vector3(7,0,18),180);
        for(int s=-1;s<=1;s+=2)Part(s*.875f,1.5f,-.01f,.262f,3,.08f,Navy,.01f);
        At(new Vector3(7,0,16.27f),180);
        Part(0,3.28f,0,1.9f,.44f,.06f,Navy,.02f);
        Part(0,3.30f,.04f,1.3f,.12f,.03f,Steel,.03f);
    }
}
