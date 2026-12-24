using System;
using System.Collections;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión de las armas en primera persona sin manos: Frente1936.exe -armas DIR [-lista a,b,c] [-fases 0.2,0.5]
    /// Por cada malla: de cadera, apuntando, con la acción abierta y en varios momentos de la recarga. Sin -armas no hace nada.
    /// </summary>
    public sealed class RevisionArmas : MonoBehaviour
    {
        private const string Todas = "fusil_cerrojo_reglamentario,fusil_largo_bayoneta,fusil_cerrojo_antiguo,fusil_cerrojo_peine,fusil_semiauto_ancho,mosqueton_corto,carabina_cerrojo_bayoneta,"
            + "fusil_cerrojo_corto,fusil_largo_visor,fusil_cerrojo_tirador,fusil_antitanque,carabina_plegable,carabina_caballeria,carabina_pistolete,escopeta_palanca,carabina_tigre,escopeta_corredera,"
            + "escopeta_dos_canones,escopeta_recortada,subfusil_madera_largo,subfusil_tambor,subfusil_tubular,subfusil_plegable,ametralladora_plato,arma_apoyo_bipode,arma_apoyo_lateral,ametralladora_cinta_ligera,pistola_compacta";

        private static string Valor(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i < 0 || i + 1 >= a.Length ? null : a[i + 1];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Empieza()
        {
            if (Valor("-armas") != null) new GameObject("Revisión de armas").AddComponent<RevisionArmas>();
        }

        private IEnumerator Start()
        {
            string dir = Valor("-armas");
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(2f);
            GameSession session = FindFirstObjectByType<GameSession>();
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", (Valor("-escenario") ?? "training") + ".scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return new WaitForSecondsRealtime(1.5f);
            if (session.AwaitingDeploy) session.Deploy(-1);
            yield return new WaitForSecondsRealtime(3f);
            foreach (TrainingCoach c in FindObjectsByType<TrainingCoach>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (Hud hud in FindObjectsByType<Hud>(FindObjectsSortMode.None)) hud.enabled = false;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-perfil") >= 0)
            {
                yield return Perfiles(dir);
                Application.Quit(0);
                yield break;
            }
            string[] fases = (Valor("-fases") ?? "0.3,0.45,0.58").Split(',');
            foreach (string malla in (Valor("-lista") ?? Todas).Split(','))
            {
                HeldWeapon.PruebaMalla = malla;
                yield return Foto(dir, malla + "_0", -1f, 10f, false);
                yield return Foto(dir, malla + "_1", -1f, 10f, true);
                // La acción se abre según la cadencia del arma que lleve el soldado de la prueba.
                Soldier me = session.Sim.Soldiers[Mathf.Max(0, session.Seat.SoldierId)];
                yield return Foto(dir, malla + "_2", -1f, HeldWeapon.Ciclo(me.Weapon) * 0.44f, false);
                for (int k = 0; k < fases.Length; k++)
                    yield return Foto(dir, malla + "_" + (3 + k), float.Parse(fases[k], System.Globalization.CultureInfo.InvariantCulture), 10f, false);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }

        /// <summary>Cada arma sola, de perfil por la derecha, por la izquierda y desde arriba, sobre fondo liso.</summary>
        private static IEnumerator Perfiles(string dir)
        {
            const int ancho = 1500, alto = 460;
            Vector3 sitio = new Vector3(0f, 900f, 0f);
            Camera cam = new GameObject("Perfil").AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.66f, 0.7f);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 12f;
            RenderTexture rt = new RenderTexture(ancho, alto, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Texture2D hoja = new Texture2D(ancho, alto * 3, TextureFormat.RGB24, false);
            foreach (GameObject prefab in Resources.LoadAll<GameObject>("Galeria/Armas"))
            {
                GameObject nodo = new GameObject("Arma");
                nodo.transform.position = sitio;
                GameObject g = GaleriaMuneco.Colgar(prefab, nodo.transform);
                Bounds b = new Bounds();
                bool any = false;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
                {
                    if (!any) b = r.bounds; else b.Encapsulate(r.bounds);
                    any = true;
                }
                // En su modelo, el cañón apunta hacia -Y y las miras quedan hacia +Z.
                for (int k = 0; k < 3; k++)
                {
                    Vector3 mira = k == 0 ? Vector3.right : k == 1 ? Vector3.left : (Vector3.back * 1.3f + Vector3.right + Vector3.down * 0.35f).normalized;
                    cam.orthographicSize = Mathf.Max(b.size.y * 0.52f * alto / ancho, k < 2 ? b.size.z * 0.52f : (b.size.x + b.size.z) * 0.36f);
                    cam.transform.position = b.center - mira * 5f;
                    cam.transform.rotation = Quaternion.LookRotation(mira, Vector3.forward);
                    cam.Render();
                    RenderTexture.active = rt;
                    hoja.ReadPixels(new Rect(0, 0, ancho, alto), 0, alto * (2 - k));
                }
                hoja.Apply();
                File.WriteAllBytes(Path.Combine(dir, prefab.name + ".jpg"), hoja.EncodeToJPG(88));
                DestroyImmediate(nodo);
                yield return null;
            }
        }

        private static IEnumerator Foto(string dir, string name, float reload, float shot, bool aim)
        {
            HeldWeapon.PruebaRecarga = reload;
            HeldWeapon.PruebaDisparo = shot;
            HeldWeapon.PruebaApunta = aim;
            yield return new WaitForSecondsRealtime(0.38f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
