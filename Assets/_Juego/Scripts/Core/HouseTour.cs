using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Recorrida de fotos: si el juego se abre con "-recorrida carpeta" (y opcional "-solo regex"), saca una foto de
    /// cada rincón de la casa tal como se ve en el juego de verdad, y se cierra. No hace nada en una partida normal.
    /// </summary>
    public class HouseTour : MonoBehaviour
    {
        static readonly (string name, Vector3 pos, Vector3 euler)[] Lit =
        {
            ("luis_1_desde_puerta", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(14, 205, 0)),
            ("luis_2_escritorio", new Vector3(1.6f, 4.6f, 2.3f), new Vector3(16, 110, 0)),
            ("luis_3_puerta", new Vector3(1.5f, 4.6f, 0.9f), new Vector3(10, 10, 0)),
            ("luis_4_cama", new Vector3(2.2f, 4.3f, 1.6f), new Vector3(25, 235, 0)),
            ("luis_5_acostado", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(4, 12, 0)),
            ("luis_6_espejo", new Vector3(2.0f, 4.55f, 2.8f), new Vector3(5, 80, 0)),
            ("luis_7_ventana", new Vector3(2.6f, 4.55f, 2.4f), new Vector3(12, 270, 0)),
            ("luis_a_monitor", new Vector3(2.45f, 4.3f, 1.45f), new Vector3(12, 90, 0)),
            ("g_1_guitarra", new Vector3(2.1f, 4.1f, 1.35f), new Vector3(16, 135, 0)),
            ("g_2_guitarra_cerca", new Vector3(2.45f, 3.95f, 0.85f), new Vector3(18, 125, 0)),
            ("p_1_cocina_puerta", new Vector3(1.6f, 1.55f, 4.6f), new Vector3(10, 165, 0)),
            ("p_2_cocina_mesada", new Vector3(3.2f, 1.55f, 2.2f), new Vector3(16, 185, 0)),
            ("p_3_cocina_oeste", new Vector3(3.9f, 1.55f, 2.4f), new Vector3(10, 285, 0)),
            ("p_4_cocina_rincon", new Vector3(2.2f, 1.5f, 1.8f), new Vector3(6, 230, 0)),
            ("p_5_cocina_estante", new Vector3(2.6f, 1.55f, 3.6f), new Vector3(8, 120, 0)),
            ("q_1_comedor", new Vector3(5.5f, 1.6f, 4.5f), new Vector3(14, 125, 0)),
            ("q_2_comedor_sentado", new Vector3(7.5f, 1.2f, 1.15f), new Vector3(14, 0, 0)),
            ("q_3_comedor_este", new Vector3(9.4f, 1.6f, 1.0f), new Vector3(12, 300, 0)),
            ("r_1_living_puerta", new Vector3(1.6f, 1.6f, 5.3f), new Vector3(10, 25, 0)),
            ("r_2_living_tele", new Vector3(3.2f, 1.5f, 9.6f), new Vector3(10, 235, 0)),
            ("r_3_living_este", new Vector3(5.0f, 1.6f, 9.8f), new Vector3(10, 120, 0)),
            ("r_4_living_biblioteca", new Vector3(3.6f, 1.5f, 8.6f), new Vector3(6, 125, 0)),
            ("r_5_entrada", new Vector3(6.6f, 1.6f, 9.4f), new Vector3(12, 45, 0)),
            ("r_6_escalera", new Vector3(6.6f, 1.6f, 10.4f), new Vector3(-12, 180, 0)),
            ("r_7_living_noroeste", new Vector3(5.2f, 1.6f, 6.2f), new Vector3(10, 315, 0)),
            ("s_1_bano_puerta", new Vector3(4.6f, 4.6f, 3.8f), new Vector3(14, 180, 0)),
            ("s_2_bano_bacha", new Vector3(5.1f, 4.55f, 2.7f), new Vector3(10, 235, 0)),
            ("s_3_bano_inodoro", new Vector3(4.0f, 4.5f, 3.2f), new Vector3(22, 140, 0)),
            ("s_4_bano_vuelta", new Vector3(4.7f, 4.6f, 1.1f), new Vector3(12, 350, 0)),
            ("s_5_suite", new Vector3(8.9f, 4.6f, 1.65f), new Vector3(18, 165, 0)),
            ("t_1_mama_cama", new Vector3(8.9f, 4.6f, 3.7f), new Vector3(14, 235, 0)),
            ("t_2_mama_ventana", new Vector3(7.6f, 4.6f, 3.8f), new Vector3(10, 190, 0)),
            ("t_3_mama_placard", new Vector3(7.8f, 4.6f, 3.6f), new Vector3(8, 115, 0)),
            ("t_4_mama_comoda", new Vector3(7.9f, 4.5f, 1.8f), new Vector3(12, 240, 0)),
            ("t_5_pasillo_oeste", new Vector3(5.6f, 4.6f, 4.75f), new Vector3(8, 270, 0)),
            ("t_6_pasillo_este", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(8, 90, 0)),
            ("u_1_afuera_puerta", new Vector3(7.5f, 1.6f, 11.4f), new Vector3(4, 0, 0)),
            ("u_2_afuera_izquierda", new Vector3(7.5f, 1.6f, 12.2f), new Vector3(2, 325, 0)),
            ("u_3_ventana_comedor", new Vector3(7.6f, 1.6f, 0.35f), new Vector3(4, 180, 0)),
            ("u_4_ventana_cocina", new Vector3(0.75f, 1.6f, 2.7f), new Vector3(2, 270, 0)),
            ("u_5_ventana_luis", new Vector3(0.5f, 4.6f, 2.0f), new Vector3(8, 285, 0)),
            ("u_6_fachada", new Vector3(5f, 1.7f, 23f), new Vector3(-4, 180, 0)),
            ("luis_b_lampara", new Vector3(1.2f, 4.9f, 2.5f), new Vector3(-20, 130, 0)),
        };

        static readonly (string name, Vector3 pos, Vector3 euler)[] Dark =
        {
            ("noche_1_acostado", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(-25, 12, 0)),
            ("noche_2_pieza", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(8, 205, 0)),
            ("noche_3_pasillo", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(4, 90, 0)),
            ("noche_4_cocina", new Vector3(4.4f, 1.6f, 4.3f), new Vector3(6, 230, 0)),
            ("noche_5_comedor", new Vector3(9.3f, 1.6f, 4.4f), new Vector3(6, 215, 0)),
            ("noche_6_living", new Vector3(8.6f, 1.6f, 9.2f), new Vector3(6, 262, 0)),
            ("noche_7_mama", new Vector3(9.2f, 4.6f, 3.8f), new Vector3(8, 225, 0)),
            ("noche_8_bano", new Vector3(5.1f, 4.55f, 3.3f), new Vector3(8, 205, 0)),
        };

        string dir;
        Regex only;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-recorrida");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("Recorrida");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<HouseTour>();
            t.dir = args[i + 1];
            int s = Array.IndexOf(args, "-solo");
            t.only = new Regex(s >= 0 && s + 1 < args.Length ? args[s + 1] : ".");
            Directory.CreateDirectory(t.dir);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1f);
            GameState.Current = GameState.NewGame();
            GameState.CurrentSlot = -1;
            SceneManager.LoadScene("Casa");
            CasaRefs refs;
            while ((refs = FindAnyObjectByType<CasaRefs>()) == null) yield return null;
            yield return new WaitForSeconds(1f);
            foreach (var d in FindObjectsByType<NightDirector>()) { d.StopAllCoroutines(); d.enabled = false; }
            foreach (var c in FindObjectsByType<Canvas>()) if (c.renderMode == RenderMode.ScreenSpaceOverlay) c.enabled = false;
            foreach (var n in FindObjectsByType<Npc>()) n.gameObject.SetActive(false);
            refs.player.enabled = false;
            refs.player.GetComponent<CharacterController>().enabled = false;
            refs.player.transform.position = new Vector3(0, -20, 0);
            var main = refs.player.playerCamera;
            main.enabled = false;
            main.tag = "Untagged";
            var cam = new GameObject("Camara_Recorrida").AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.tag = "MainCamera";
            cam.enabled = false;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            // "-gi 2", "-luz 1.3": para probar valores sin volver a armar el juego
            float Arg(string k, float d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, k); return i >= 0 ? float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture) : d; }
            foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>())
            {
                if (v.profile.TryGet(out SurfaceCacheGIVolumeOverride g)) { g.intensity.value = Arg("-gi", g.intensity.value); if (Arg("-gi", 1f) <= 0f) g.enabled.value = false; }
                if (v.profile.TryGet(out ColorAdjustments ca)) ca.postExposure.value += Arg("-expo", 0f);
                if (Arg("-ssr", 1f) <= 0f && v.profile.TryGet(out ScreenSpaceReflectionVolumeSettings sr)) sr.mode.value = ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled;
            }
            RenderSettings.ambientLight *= Arg("-amb", 1f);
            LightSwitch.SetHousePower(true);
            foreach (var s in FindObjectsByType<LightSwitch>()) s.SetOn(true);
            refs.lamp.SetOn(true);
            foreach (var s in Lit) yield return Shot(cam, s.name, s.pos, s.euler);
            // Lo que se mueve, en pleno movimiento
            IEnumerator At(string name, Vector3 eye, Vector3 look) { yield return Shot(cam, name, eye, Quaternion.LookRotation(look - eye).eulerAngles); }
            if (only.IsMatch("y_tormenta"))
            {
                refs.weather.SetStorm(true, true);
                yield return new WaitForSeconds(3f);
                only = new Regex("y_");
                yield return At("y_lluvia_luis", new Vector3(1.3f, 4.6f, 2.5f), new Vector3(-2f, 4.5f, 2.4f));
                yield return At("y_lluvia_cocina", new Vector3(1.6f, 1.6f, 2.7f), new Vector3(-2f, 1.7f, 2.7f));
                yield return At("y_lluvia_puerta", new Vector3(7.5f, 1.6f, 11.4f), new Vector3(5f, 2.2f, 20f));
                refs.weather.sky.Flash();
                refs.weather.lightning.enabled = true;
                cam.transform.SetPositionAndRotation(new Vector3(1.3f, 4.6f, 2.5f), Quaternion.LookRotation(new Vector3(-3.3f, 0.5f, -0.1f)));
                yield return Shot(cam, "y_rayo", cam.transform.position, cam.transform.eulerAngles, 3);
            }
            if (only.IsMatch("z_nuevo"))
            {
                only = new Regex("z_|c_");
                yield return At("z_comida", new Vector3(7.5f, 1.2f, 1.45f), new Vector3(7.5f, 0.77f, 1.95f));
                yield return At("z_mesa", new Vector3(7.0f, 1.35f, 2.0f), new Vector3(7.5f, 0.77f, 2.8f));
                yield return At("z_gatera", new Vector3(1.3f, 1.1f, 1.7f), new Vector3(0f, 0.2f, 1.15f));
                yield return At("z_biblioteca", new Vector3(4.4f, 1.4f, 6.45f), new Vector3(5.7f, 0.85f, 6.45f));
                yield return At("z_puerta_calle", new Vector3(7.5f, 1.6f, 9.6f), new Vector3(7.5f, 1.5f, 11f));
                refs.glassShards.SetActive(true);
                yield return At("z_vidrios", new Vector3(2.5f, 1.2f, 1.9f), new Vector3(2.55f, 0f, 1.05f));
                yield return At("z_vidrios_cerca", new Vector3(2.55f, 0.5f, 1.45f), new Vector3(2.55f, 0f, 1.05f));
                var stand = new Vector3(1.28f, 3f, 2.45f);
                refs.feet.Show(stand, 270f);
                yield return At("z_pies_secos", stand + Vector3.up * 1.6f, stand + new Vector3(-0.42f, 0.02f, 0f));
                refs.peePuddle.SetActive(true); refs.feet.SetWet(1f);
                refs.gordito.gameObject.SetActive(true);
                refs.gordito.transform.SetPositionAndRotation(new Vector3(0.68f, 3f, 2.45f), Quaternion.Euler(-13f, 275f, 0f));
                yield return At("z_pies_pis", stand + Vector3.up * 1.6f, stand + new Vector3(-0.42f, 0.02f, 0f));
                refs.socksOnFloor.SetActive(true);
                foreach (var b in refs.feet.bare) b.enabled = true;
                foreach (var b in refs.feet.socks) b.enabled = false;
                yield return At("z_pies_descalzo", stand + Vector3.up * 1.6f, stand + new Vector3(-0.42f, 0.02f, 0f));
                refs.feet.Hide();
                yield return At("z_medias", new Vector3(1.6f, 3.9f, 2.2f), new Vector3(2.0f, 3f, 2.6f));
                // La casa con la luz cortada
                foreach (var s in FindObjectsByType<LightSwitch>()) s.SetOn(false);
                refs.lamp.SetOn(false);
                yield return At("c_0_pasillo_con_velador", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(9f, 4.2f, 4.75f));
                yield return At("c_0_escalera_con_velador", new Vector3(6.6f, 4.6f, 4.75f), new Vector3(6.6f, 1.5f, 8.5f));
                LightSwitch.SetHousePower(false);
                refs.weather.SetStorm(true, true);
                yield return new WaitForSeconds(2f);
                yield return At("c_1_pasillo", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(9f, 4.2f, 4.75f));
                yield return At("c_2_escalera", new Vector3(6.6f, 4.6f, 4.75f), new Vector3(6.6f, 1.5f, 8.5f));
                yield return At("c_3_pieza", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(1f, 3.6f, 1f));
                yield return At("c_4_living", new Vector3(8.6f, 1.6f, 9.2f), new Vector3(2f, 1.2f, 8f));
                yield return At("c_5_mama", new Vector3(9.2f, 4.6f, 3.8f), new Vector3(7f, 3.8f, 1.5f));
            }
            if (only.IsMatch("v_celular"))
            {
                // El celular, página por página, acostado y parado
                only = new Regex("v_");
                var ph = refs.phone;
                refs.luisDoor.SetOpen(true, false);
                foreach (var s in FindObjectsByType<LightSwitch>()) s.SetOn(false);
                refs.lamp.SetOn(true);
                refs.player.enabled = true;
                refs.player.InputLocked = refs.player.MovementLocked = false;
                refs.player.LieDown(refs.bed, true);
                ph.ClearChats(); ph.HasPhone = true; ph.Wifi = true;
                ph.AddMessage(true, "Tiago", "che mañana metemos unos jueguitos?", false);
                ph.AddMessage(true, "Luis", "dale, cuando estés avisame y me meto al ds", false);
                ph.AddMessage(true, "Luis", "[Sticker: pulgar arriba]", false);
                ph.AddOld(false, "Abu", "Lu, cómo andás? Mañana te llamo", "Hace 2 meses");
                ph.AddOld(false, "Abu", "[Audio 0:41]", null);
                Inp.Robot = true;
                IEnumerator Own(string name, float wait)
                {
                    for (float t = 0; t < wait; t += Time.deltaTime) yield return null;
                    yield return Shot(cam, name, main.transform.position, main.transform.eulerAngles);
                }
                IEnumerator Tap(UnityEngine.InputSystem.Key k) { Inp.Press(k); yield return null; yield return null; }
                yield return Tap(UnityEngine.InputSystem.Key.Tab);
                ph.AddMessage(true, "Tiago", "estas despierto?");
                yield return Own("v_1_inicio", 1.5f);
                yield return Tap(UnityEngine.InputSystem.Key.Enter);
                StartCoroutine(ph.Reply(4f, "si, no me puedo dormir", "no, estoy dormido"));
                yield return Own("v_2_chat", 1.5f);
                yield return new WaitForSeconds(3f);
                ph.TiagoTyping(true);
                yield return Own("v_3_escribiendo", 1f);
                yield return Tap(UnityEngine.InputSystem.Key.Digit2);
                ph.AbuChoicePending = true;
                yield return Own("v_4_abu", 1.8f);
                ph.AbuChoicePending = false;
                yield return Tap(UnityEngine.InputSystem.Key.Digit3);
                for (int i = 1; i <= 7; i++)
                {
                    yield return Own("v_5_clip_" + i, 2.5f);
                    yield return Tap(UnityEngine.InputSystem.Key.DownArrow);
                    yield return new WaitForSeconds(0.4f);
                }
                refs.lamp.SetOn(false);
                ph.Clips.GoLive(new Vector3(2.75f, 4.42f, 3.72f), main.transform.position + Vector3.down * 0.1f, main);
                yield return Own("v_6_en_vivo", 1.5f);
                ph.Wifi = false;
                yield return Own("v_7_sin_wifi", 0.5f);
                ph.Wifi = true;
                refs.player.GetUp();
                refs.hallSwitch.SetOn(true);
                yield return Tap(UnityEngine.InputSystem.Key.Digit1);
                yield return Own("v_8_parado", 1.5f);
                yield return Tap(UnityEngine.InputSystem.Key.F);
                yield return Own("v_9_linterna", 1.5f);
            }
            if (only.IsMatch("x_gestos"))
            {
                only = new Regex("x_");
                var k = refs.kitchenSwitch.transform.position;
                yield return At("x_llave_on", k + new Vector3(0.25f, 0.1f, -0.4f), k);
                refs.kitchenSwitch.SetOn(false); refs.livingSwitch.SetOn(false);
                yield return At("x_llave_off", k + new Vector3(0.25f, 0.1f, -0.4f), k);
                refs.kitchenSwitch.SetOn(true); refs.livingSwitch.SetOn(true);
                refs.sinkTap.Run(true);
                yield return At("x_canilla", new Vector3(3.15f, 1.4f, 0.95f), new Vector3(3.35f, 0.92f, 0.25f));
                foreach (var d in FindObjectsByType<Door>()) if (d.thing == "la heladera") { d.closeWhenFar = 0f; d.SetOpen(true, false); }
                yield return new WaitForSeconds(1.5f);
                yield return At("x_heladera", new Vector3(2.0f, 1.5f, 3.7f), new Vector3(0.5f, 0.85f, 4.4f));
                var h = refs.frontDoor.handles[0].position;
                yield return At("x_picaporte", h + new Vector3(0.25f, 0.2f, -0.4f), h);
                refs.tv.SetOn(true);
                refs.livingSwitch.SetOn(false);
                yield return At("x_tele", new Vector3(3.4f, 1.3f, 8.3f), new Vector3(0.1f, 1.15f, 8.0f));
                yield return At("x_tele_living", new Vector3(5f, 1.6f, 9.8f), new Vector3(1f, 1.0f, 7.5f));
                refs.livingSwitch.SetOn(true);
                yield return At("x_reloj_pie", new Vector3(8.7f, 1.6f, 7.5f), new Vector3(7.4f, 1.5f, 7.35f));
                yield return At("x_arbolito", new Vector3(1.9f, 1.5f, 8.9f), new Vector3(0.6f, 0.9f, 10.35f));
                var l = refs.lamp.transform.position;
                yield return At("x_lampara", l + new Vector3(0.45f, 0.45f, 0.55f), l + Vector3.up * 0.28f);
                refs.luisDoor.locked = true; refs.luisDoor.SetAngleInstant(0f);
                h = refs.luisDoor.handles[0].position;
                yield return At("x_picaporte_luis", h + new Vector3(0.3f, 0.2f, -0.5f), h);
            }
            foreach (var s in FindObjectsByType<LightSwitch>()) s.SetOn(false);
            refs.lamp.SetOn(false);
            foreach (var s in Dark) yield return Shot(cam, s.name, s.pos, s.euler);
            Debug.Log("[Recorrida] lista");
            Application.Quit();
        }

        IEnumerator Shot(Camera cam, string name, Vector3 pos, Vector3 euler, int frames = 45)
        {
            if (!only.IsMatch(name)) yield break;
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            // La luz que rebota se va juntando cuadro a cuadro
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                if (i > frames - 5) foreach (var m in FindObjectsByType<MirrorView>()) m.RenderNow();
                cam.Render();
            }
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Destroy(rt);
            Destroy(tex);
        }
    }
}
