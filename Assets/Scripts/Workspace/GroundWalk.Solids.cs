using UnityEngine;

// Çizimi olup çarpışması eksik kalan yerler: kayalıklar, gemi enkazı, cephe ayakları, koğuş köşesi.
// Yalnız görünmez kutu eklenir. Var olan hiçbir kutu ya da model değişmez.
public partial class GroundWalk
{
    // z -75'ten başlayan 1 m'lik dilimlerde kayanın oyuncuya bakan yüzü (|x|)
    static readonly float[] westRock={13.6f,15f,15.1f,15f,15.2f,15f,15.4f,15.6f,15.7f,15.4f,15f,15f,15.5f,15.3f,15.2f,16f,16f,15.8f,15.6f,15.4f,14.9f,15.5f,15.6f,14.7f,14.7f,14.9f,14.9f,15.2f,15.2f,14.9f,15f,15f,14.7f,14.8f,15.2f,15.2f,16f,15.2f,15.2f,15.8f,15.6f,15.3f,15.2f,15f,14.8f};
    static readonly float[] eastRock={14.4f,14.8f,15.2f,15f,14.8f,15f,15.4f,15.3f,15f,15f,14.7f,15.1f,15.4f,15.3f,15f,15.8f,15.7f,15.8f,15.4f,15f,14.8f,15.4f,15.1f,15.3f,15.4f,15.2f,15f,15.7f,16.3f,16.4f,16.6f,16.3f,16.6f,16.9f,17.1f,16.8f,17f,17.1f,17.1f,17f,16.9f,16.8f,15f,15f,15.6f};
    void BuildSolids(){
        Transform home=null;
        void Solid(float x0,float x1,float z0,float z1,float y0,float y1){
            var box=home.gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3((x0+x1)/2,(y0+y1)/2,(z0+z1)/2);
            box.size=new Vector3(x1-x0,y1-y0,z1-z0);
        }
        home=new GameObject("Dış saha • Çarpışma").transform;
        for(int i=0;i<westRock.Length;i++){
            float z=-75+i;
            Solid(-18.4f,-westRock[i],z,z+1,-3,9);
            Solid(eastRock[i],18.4f,z,z+1,-3,9);
        }
        // Yan duvarlar 2 m. Üstleri görünmez biçimde kapalı, çift zıplama sahanın dışına çıkamaz.
        for(int s=-1;s<=1;s+=2)Solid(Mathf.Min(s*15.75f,s*16.75f),Mathf.Max(s*15.75f,s*16.75f),-32,-8,2,9);
        // Sahanın dört yanında yüksek görünmez sınır. Enkazdan ya da kuleden atlayan da içeride kalır.
        Solid(-18.6f,-17.7f,-78.5f,-8,2,14);
        Solid(17.7f,18.6f,-78.5f,-8,2,14);
        Solid(-18.6f,18.6f,-78.6f,-77.5f,2,14);
        Solid(-18.6f,18.6f,-8.5f,-8,5.2f,14);
        Solid(-.1f,3.7f,-60.9f,-57.1f,-3,.46f);         // kopan pist parçası
        Solid(2.6f,3.7f,-60.4f,-58.7f,0,2.2f);          // birinci geminin sol kanadı
        Solid(7.3f,8.3f,-61.3f,-60.5f,-2,2.2f);
        Solid(10.2f,11.6f,-59.6f,-57.5f,-2,2.4f);
        Solid(10.2f,11.2f,-56.2f,-54.1f,-1,2.2f);
        Solid(11.2f,12.2f,-55.6f,-54.1f,-1,2.2f);
        Solid(-14.3f,-13.5f,-45.2f,-44.3f,0,2.2f);      // ikinci gemi
        Solid(-10.2f,-9.3f,-26.5f,-25.5f,0,3.4f);       // haberleşme direğinin kaidesi
        for(int s=-1;s<=1;s+=2){
            void Pair(float a,float b,float z0,float z1,float top){
                Solid(Mathf.Min(s*a,s*b),Mathf.Max(s*a,s*b),z0,z1,0,top);
            }
            Pair(4.7f,5.5f,-9.75f,-8,5);
            Pair(5.5f,6.7f,-10.45f,-8,5);
            Pair(6.7f,18,-8.72f,-8,5);
            Pair(10.1f,11.9f,-10.2f,-8.7f,5);
            Pair(15.1f,16.9f,-10.2f,-8.7f,5);
        }
        home=new GameObject("Kat 00 • Çarpışma").transform;
        Solid(4,6.42f,3.9f,8.36f,0,4);                  // koğuşun köşesi: duvarın arkası boşluktu
        Solid(13.27f,14,21,27.1f,0,1.1f);               // amirlik penceresinin tezgahı
        Solid(-4,-3.32f,68.6f,76,0,4);                  // kargo asansörünün iç kaplaması
        Solid(3.32f,4,68.6f,76,0,4);
        Solid(-3.32f,3.32f,75.32f,76,0,4);
    }
}
