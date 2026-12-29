// Otomatik prova (yalnız "--aktarim-prova" argümanıyla): pompalıyla askerin kafasına,
// tabancayla yaratığa ateş eder, ekran görüntüsü alır (../Onizleme/Tam_*.png), sonucu yazar.
using System.Collections;
using System.IO;
using UnityEngine;

namespace Hegemony.Port
{
    public class PortProbe : MonoBehaviour
    {
        void Start()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--aktarim-prova") < 0) { enabled = false; return; }
            Application.runInBackground = true;
            PortPlayer.Instance.cam.gameObject.AddComponent<ReviewGun>();
            if (PortGame.Instance != null) PortGame.Instance.holdCombat = true;
            StartCoroutine(Run());
        }

        static string Dir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Onizleme")); } }

        IEnumerator Photo(string name)
        {
            yield return new WaitForEndOfFrame();
            ReviewShot.Save(PortPlayer.Instance.cam,"Tam_"+name);
        }

        void Look(PortPlayer p, Vector3 at)
        {
            Vector3 flat = at - p.transform.position; flat.y = 0f;
            p.transform.rotation = Quaternion.LookRotation(flat);
            p.cam.transform.LookAt(at);
        }

        IEnumerator Run()
        {
            var p = PortPlayer.Instance;
            var soldier = FindFirstObjectByType<PortSoldier>();
            var creature = FindFirstObjectByType<PortCreature>();
            yield return new WaitForSeconds(0.5f);
            yield return Photo("Baslangic");

            // 1) pompalı: askerin kafası
            var hb = soldier.Hitbox;
            Vector3 head = hb.ToWorld(new Vector3(hb.center.x + (hb.headX0 + hb.headX1) * 0.5f, hb.headLineY + 0.08f, 0f));
            Look(p, head);
            yield return null;
            yield return Photo("Asker_Nisan");
            Look(p,head);
            bool hs = soldier.IsHeadshotPoint(head);
            p.Shoot();
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.18f); yield return Photo("Asker_" + i); }
            yield return new WaitForSeconds(1.2f);
            yield return Photo("Asker_Son");

            // 2) tabanca: yaratığın kafası (iki kafa vuruşu = 100)
            p.ChangeState(PortPlayer.State.PISTOL);
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < 3 && creature.health > 0; i++)
            {
                var ch = creature.Hitbox;
                Vector3 ct = ch.ToWorld(new Vector3(ch.center.x + (ch.headX0 + ch.headX1) * 0.5f, ch.headLineY + 0.06f, 0f));
                Look(p, ct);
                yield return null;
                Look(p,ct);
                p.Shoot();
                yield return Photo("Yaratik_" + i);
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(1f);
            yield return Photo("Yaratik_Son");

            // 3) tüfek ve boş eller
            p.ChangeState(PortPlayer.State.RIFLE);
            yield return new WaitForSeconds(0.5f);
            yield return Photo("Tufek");
            p.ChangeState(PortPlayer.State.EMPTY_HANDS);
            yield return new WaitForSeconds(0.2f);
            yield return Photo("Eller");

            string result = "AKTARIM-PROVA asker_olu=" + soldier.isDead + " kafa=" + hs + " anim=" + soldier.sprite.anim.animation +
                            " yaratik_can=" + creature.health + " oyuncu_can=" + p.currentHealth;
            Debug.Log(result);
            File.WriteAllText(Path.Combine(Dir, "Tam_sonuc.txt"), result);
            Application.Quit(soldier.isDead && soldier.sprite.anim.animation == "head_shot" && creature.health <= 0 ? 0 : 1);
        }
    }
}

