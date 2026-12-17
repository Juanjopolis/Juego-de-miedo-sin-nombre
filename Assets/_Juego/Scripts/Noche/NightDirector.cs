using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El director de la noche: lleva la historia en orden fijo, de la cena de las 22:30
    /// hasta el screamer y los tres finales. Guarda solo al empezar cada momento clave.
    /// F12 abre un menú de prueba para saltar a cualquier momento.
    /// </summary>
    public class NightDirector : MonoBehaviour
    {
        public CasaRefs refs;

        public PlayerController P => refs.player;
        PhoneController Phone => refs.phone;
        GameState S => GameState.Current;

        Coroutine flow;
        Checkpoint current;
        int phaseToken;           // cambia en cada salto, para cortar esperas viejas
        bool requireRituals;      // sólo en la fase de los rituales
        bool requireDoorClosed;
        bool requireLampOn;
        bool requireSawMom;
        bool sawMom;
        bool abuChoice;
        bool abuChoiceMade;
        bool knockedMom;
        bool canDecideHallway;
        DevMenu devMenu;
        float baseWalk;

        // =====================================================================
        // Arranque
        // =====================================================================

        void Start()
        {
            if (GameState.Current == null)
            {
                // Se abrió la escena Casa directo desde el editor: partida de prueba sin slot
                GameState.Current = GameState.NewGame();
                GameState.CurrentSlot = -1;
            }
            PauseMenu.LockCursor(true);

            baseWalk = P.walkSpeed;
            P.CanLieDownCheck = LieDownCheck;
            refs.mirrorSpot.Changed += RitualsChanged;
            refs.chairSpot.Changed += RitualsChanged;
            refs.curtain.Changed += RitualsChanged;
            packageHome = (refs.package.transform.position, refs.package.transform.rotation);
            refs.frontDoor.overrideHook = refs.frontDoorHook;
            refs.momDoor.overrideHook = refs.momDoorKnock;
            Phone.AbuAudioChoice += play => { abuChoice = play; abuChoiceMade = true; };

            P.GotUp += OnGotUp;

            devMenu = gameObject.AddComponent<DevMenu>();
            devMenu.director = this;

            var start = GameState.PendingLoad ? S.Checkpoint : Checkpoint.Cena;
            GameState.PendingLoad = false;
            Jump(start);
        }

        void Update()
        {
            if (S != null && !PauseMenu.IsPaused) S.playSeconds += Time.unscaledDeltaTime;
        }

        public void Jump(Checkpoint c)
        {
            phaseToken++;
            StopAllCoroutines();
            Subtitles.Clear();
            Objective.Clear();
            Guide.Set(null);
            KeyHint.Clear();
            refs.sleep.ResetEyes();
            if (normalFov <= 0f) normalFov = P.playerCamera.fieldOfView;
            P.playerCamera.fieldOfView = normalFov;
            endingStarted = false;
            flow = StartCoroutine(Run(c));
        }

        IEnumerator Run(Checkpoint c)
        {
            ScreenFader.Instance.SetAlpha(1f);
            Setup(c);
            SaveSystem.SaveCheckpoint(c);
            int token = phaseToken;

            for (var cp = c; cp <= Checkpoint.CalmaFalsa; cp++)
            {
                if (cp != c)
                {
                    Setup(cp, fromPrevious: true);
                    SaveSystem.SaveCheckpoint(cp);
                }
                current = cp;
                if (cp != Checkpoint.Cena && cp != Checkpoint.MamaDesaparece) MomToBed();
                yield return Card(cp);
                yield return Phase(cp);
                if (token != phaseToken) yield break;
                if (endingStarted) yield break;
            }
        }

        bool endingStarted;

        /// <summary>Quién sos y cómo se juega, antes de arrancar. Con E o Espacio se saltea.</summary>
        IEnumerator Intro()
        {
            var fader = ScreenFader.Instance;
            fader.SetAlpha(1f);
            P.InputLocked = true;
            foreach (var (title, text, seconds) in new[]
            {
                ("", "Mejor con auriculares y la luz apagada.\nLa partida se guarda sola.", 3.5f),
                ("Sos Luis.", "Tenés 14 años y vivís con tu mamá.\nHace un tiempo que no dormís bien.", 4.5f),
                ("", "Esta noche tenés que intentarlo.", 3f),
            })
            {
                fader.SetCard(title, text);
                yield return null;
                for (float t = 0f; t < seconds && !Inp.Down(UnityEngine.InputSystem.Key.E) && !Inp.Down(UnityEngine.InputSystem.Key.Space); t += Time.deltaTime) yield return null;
                fader.SetCard("", "");
                yield return new WaitForSeconds(0.35f);
            }
            P.InputLocked = false;
        }

        int torchReminders;

        /// <summary>Las primeras veces que se levanta a oscuras, le recuerda la linterna.</summary>
        void OnGotUp()
        {
            if (current >= Checkpoint.Paquete && current < Checkpoint.CalmaFalsa && torchReminders < 3) StartCoroutine(RemindTorch());
        }

        IEnumerator RemindTorch()
        {
            yield return Wait(2.5f);
            if (P.IsLying || P.InputLocked || !Phone.HasPhone || Phone.FlashlightOn) yield break;
            torchReminders++;
            Hint("F: linterna del celular · Q: a dónde ir", 7f);
        }

        IEnumerator Card(Checkpoint c)
        {
            var fader = ScreenFader.Instance;
            if (fader.Alpha < 0.99f) yield return fader.FadeTo(1f, 1.2f);
            if (c == Checkpoint.Cena) yield return Intro();
            string label = GameState.CheckpointLabel(c);
            int dot = label.IndexOf('·');
            string time = dot > 0 ? label.Substring(0, dot).Trim() : label;
            string caption = dot > 0 ? label.Substring(dot + 1).Trim() : "";
            yield return fader.TimeCard(time, caption, 2.2f);
        }

        IEnumerator Phase(Checkpoint c) => c switch
        {
            Checkpoint.Cena => Cena(),
            Checkpoint.Rituales => Rituales(),
            Checkpoint.NoPuedoDormir => NoPuedoDormir(),
            Checkpoint.Silueta => Silueta(),
            Checkpoint.Paquete => Paquete(),
            Checkpoint.PorUnaCabeza => PorUnaCabeza(),
            Checkpoint.AguaYCampera => AguaYCampera(),
            Checkpoint.Tormenta => Tormenta(),
            Checkpoint.Gotera => Gotera(),
            Checkpoint.MamaDesaparece => MamaDesaparece(),
            Checkpoint.Pasillo => Pasillo(),
            _ => CalmaFalsa(),
        };

        // =====================================================================
        // Estado de la casa en cada momento (para cargar partida o saltar)
        // =====================================================================

        static readonly float[] Blur = { 0f, 0f, 0.25f, 0.5f, 0.25f, 0.3f, 0.35f, 0.4f, 0.45f, 0.5f, 0.6f, 0.35f };
        static readonly int[] Hours = { 22, 23, 0, 0, 1, 1, 2, 3, 3, 4, 4, 5 };
        static readonly int[] Minutes = { 30, 0, 0, 30, 0, 45, 15, 0, 45, 30, 45, 15 };

        void Setup(Checkpoint c, bool fromPrevious = false)
        {
            int i = (int)c;
            refs.clock.JumpTo(Hours[i], Minutes[i]);
            refs.sleep.SetBlurInstant(Blur[i]);
            requireRituals = requireDoorClosed = requireLampOn = requireSawMom = false;
            canDecideHallway = false;
            bool inBed = c >= Checkpoint.NoPuedoDormir;
            P.CanGetUp = !inBed; // en la cama, cada momento dice cuándo se puede levantar
            P.InputLocked = false;
            P.MovementLocked = false;
            P.Seated = false;
            PauseMenu.Blocked = false;
            P.walkSpeed = baseWalk;
            KeyHint.Clear();
            refs.sleep.AutoBlink = true;
            refs.curtain.Scripted = false;
            refs.luisSash.SetAngleInstant(0f);
            foreach (var d in new[] { refs.frontDoor, refs.momDoor, refs.momBathDoor, refs.bathDoor, refs.luisDoor }) d.Scripted = false;

            // Lo que se acomoda solo entre un momento y otro: mamá apaga las luces y cierra
            if (c >= Checkpoint.Rituales)
            {
                refs.diningSwitch.SetOn(false);
                refs.kitchenSwitch.SetOn(false);
                refs.livingSwitch.SetOn(false);
                refs.frontDoor.SetAngleInstant(0f);
                refs.frontDoor.locked = true;
                refs.frontDoor.lockedThought = "Es de noche. No voy a salir.";
            }
            if (inBed)
            {
                refs.hallSwitch.SetOn(false);
                refs.bathSwitch.SetOn(false);
                refs.luisRoomSwitch.SetOn(false);
                refs.luisRoomSwitch.usable = false;
                refs.bathDoor.SetAngleInstant(0f);
                refs.momDoor.SetAngleInstant(0f);
                refs.momDoor.locked = false;
                refs.momBathDoor.SetAngleInstant(0f);
                refs.glassShards.SetActive(c >= Checkpoint.Silueta);
                if (fromPrevious)
                {
                    if (refs.carry.Held != null) refs.carry.DropOnFloor();
                    if (!P.IsLying) { P.Teleport(refs.bed.standPoint.position, 0f); P.LieDown(refs.bed, true); }
                }
            }

            if (fromPrevious) return; // la escena ya está como la dejó la fase anterior

            // Personajes
            refs.mariana.Show(c == Checkpoint.Cena);
            refs.gordito.Show(false);
            refs.guardia.Show(false);
            refs.figura.Show(false);
            refs.mujer.SetActive(false);
            refs.hallSilhouette.SetActive(false);
            refs.windowHangingFigure.SetActive(false);
            refs.catSilhouette.SetActive(false);

            // Objetos
            refs.package.SetActive(c == Checkpoint.PorUnaCabeza && S.vioPaquete);
            if (!inBed) refs.glassShards.SetActive(false);
            refs.windowBranch.SetActive(true);
            refs.jacketReal.SetActive(true);
            refs.jacketMan.SetActive(false);
            refs.leakDrip.SetActive(c >= Checkpoint.Gotera);
            refs.leakSpot.gameObject.SetActive(c >= Checkpoint.Gotera);
            refs.peePuddle.SetActive(c >= Checkpoint.Gotera);
            refs.socksOnFloor.SetActive(c >= Checkpoint.Gotera && S.seSacoMedias);
            refs.phoneOnNightstand.transform.parent.gameObject.SetActive(false);
            refs.momPhoneHook.transform.parent.gameObject.SetActive(false);
            refs.plateHook.transform.parent.gameObject.SetActive(c == Checkpoint.Cena);
            refs.clothes.gameObject.SetActive(true);
            refs.morningSun.enabled = false;
            ClearHooks();
            refs.sinkTap.Run(false);
            DropPlateCopy();
            refs.shelfBowls[0].SetActive(c <= Checkpoint.Gotera);

            // Rituales
            refs.carry.ForceClear();
            bool ritualsDone = c >= Checkpoint.NoPuedoDormir;
            bool towelOn = ritualsDone && (c <= Checkpoint.Gotera || S.espejoTapado);
            bool clothesOn = ritualsDone && (c <= Checkpoint.Gotera || S.sillaConCosas);
            PlaceItem(refs.towel, refs.mirrorSpot, towelOn, refs.towelFloorPoint, c == Checkpoint.Cena || c == Checkpoint.Rituales);
            PlaceItem(refs.clothes, refs.chairSpot, clothesOn, refs.clothesFloorPoint, false);
            refs.curtain.SetClosed(ritualsDone);
            if (c >= Checkpoint.MamaDesaparece && S.bowlBajoGotera)
            {
                refs.bowl.gameObject.SetActive(true);
                refs.leakSpot.Put(refs.bowl);
            }
            else
            {
                if (refs.bowl.PlacedAt != null) { refs.bowl.PlacedAt.Placed = null; refs.bowl.PlacedAt = null; }
                refs.bowl.transform.SetParent(null, true);
                refs.bowl.gameObject.SetActive(false);
            }

            // Luces y clima
            refs.lamp.burned = false;
            refs.lamp.usable = c >= Checkpoint.Silueta;
            refs.lamp.SetOn(c >= Checkpoint.Silueta && c <= Checkpoint.AguaYCampera);
            if (c >= Checkpoint.Tormenta) refs.lamp.SetBurnedInstant();
            LightSwitch.SetHousePower(c < Checkpoint.Tormenta);
            refs.diningSwitch.SetOn(c == Checkpoint.Cena);
            refs.kitchenSwitch.SetOn(c == Checkpoint.Cena);
            refs.livingSwitch.SetOn(c == Checkpoint.Cena);
            refs.hallSwitch.SetOn(c <= Checkpoint.Rituales);
            refs.luisRoomSwitch.SetOn(c == Checkpoint.Rituales);
            refs.luisRoomSwitch.usable = c <= Checkpoint.Rituales;
            refs.kitchenSwitch.usable = true;
            SetTv(false);
            refs.weather.SetStorm(c >= Checkpoint.Tormenta, true);
            if (c == Checkpoint.CalmaFalsa) refs.weather.Calm(1f);
            refs.momSash.SetAngleInstant(0f);
            refs.momCurtain.flapping = false;
            refs.momCurtain.SetClosed(true);

            // Puertas
            refs.luisDoor.SetAngleInstant(c <= Checkpoint.Rituales ? -85f : c == Checkpoint.NoPuedoDormir ? -38f : 0f);
            refs.momDoor.SetAngleInstant(0f);
            refs.momDoor.locked = false;
            refs.momDoor.lockedThought = "Mejor toco.";
            refs.momBathDoor.SetAngleInstant(0f);
            // El baño de mamá no se abre a mano: si no, se pierde el susto de cuando sale
            refs.momBathDoor.locked = true;
            refs.momBathDoor.lockedThought = "No. Mejor no.";
            refs.bathDoor.SetAngleInstant(0f);
            refs.bathSwitch.SetOn(false);
            refs.frontDoor.SetAngleInstant(0f);
            refs.frontDoor.locked = true;
            refs.frontDoor.lockedThought = "Es de noche. No voy a salir.";

            // Celular
            Phone.ForceLower();
            Phone.HasPhone = c < Checkpoint.NoPuedoDormir || c > Checkpoint.NoPuedoDormir;
            Phone.Wifi = c < Checkpoint.Tormenta;
            Phone.SetBattery(64f - i * 4.5f);
            Phone.ClearChats();
            Phone.AddMessage(true, "Tiago", "che mañana metemos unos jueguitos?", false);
            Phone.AddMessage(true, "Luis", "dale, cuando estés avisame y me meto al ds", false);
            Phone.AddMessage(true, "Luis", "[Sticker: pulgar arriba]", false);
            Phone.AddOld(false, "Abu", "Lu, cómo andás? Mañana te llamo", "Hace 2 meses");
            Phone.AddOld(false, "Abu", "[Audio 0:41]", null);
            if (c > Checkpoint.NoPuedoDormir)
            {
                Phone.AddMessage(true, "Tiago", "me voy a ver unos tiktoks a ver si me da sueño", false);
            }

            // Luis
            if (c == Checkpoint.Cena) { P.Teleport(refs.dinnerSeat.position, refs.dinnerSeat.eulerAngles.y); P.Seated = true; }
            else if (c == Checkpoint.Rituales) P.Teleport(new Vector3(2.9f, 3.02f, 3.3f), 200f);
            else
            {
                if (P.IsLying) P.GetUp();
                P.Teleport(refs.bed.standPoint.position, 0f);
                P.LieDown(refs.bed, true);
            }
            foreach (var z in FindObjectsByType<ZoneTrigger>(FindObjectsInactive.Exclude)) z.Recheck(P.transform.position);
        }

        void PlaceItem(CarryItem item, CarrySpot spot, bool onSpot, Transform floor, bool startPose)
        {
            if (item.PlacedAt != null) { item.PlacedAt.Placed = null; item.PlacedAt = null; }
            spot.Placed = null;
            if (onSpot) { spot.Put(item); return; }
            item.PlaceAt(floor);
            if (startPose && item == refs.towel)
            {
                // Al principio la toalla está sobre los pies de la cama
                item.transform.position = refs.bed.transform.position + new Vector3(0f, 0.655f, 0.68f);
                item.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
        }

        void ClearHooks()
        {
            foreach (var h in FindObjectsByType<InteractableHook>(FindObjectsInactive.Include)) h.Clear();
        }

        void RitualsChanged()
        {
            if (S == null) return;
            S.espejoTapado = refs.mirrorSpot.IsFilled;
            S.sillaConCosas = refs.chairSpot.IsFilled;
            S.cortinaCerrada = refs.curtain.isClosed;
        }

        string LieDownCheck()
        {
            if (requireRituals)
            {
                var missing = new System.Collections.Generic.List<string>();
                if (!refs.mirrorSpot.IsFilled) missing.Add("tapar el espejo con la toalla");
                if (!refs.curtain.isClosed) missing.Add("cerrar la cortina");
                if (!refs.chairSpot.IsFilled) missing.Add("poner la ropa en la silla");
                if (missing.Count > 0) return "Antes de acostarme tengo que " + string.Join(", ", missing) + ".";
                if (refs.luisRoomSwitch.isOn) return "La luz. Qué pajero.";
            }
            if (requireDoorClosed && !refs.luisDoor.IsFullyClosed) return "Primero cierro la puerta.";
            if (requireLampOn && !refs.lamp.isOn) return "Prendo la lamparita. Aunque no alumbre una bosta.";
            if (requireSawMom && !sawMom) return "Posta, qué raro que no se haya despertado con los golpes.";
            if (!refs.curtain.isClosed) return "Uh, dejé la cortina abierta.";
            return null;
        }

        // =====================================================================
        // Helpers de la historia
        // =====================================================================

        static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Until(Func<bool> cond)
        {
            while (!cond()) yield return null;
        }

        /// <summary>Espera hasta que pase algo, recordándole al jugador qué hacer si se queda trabado.</summary>
        IEnumerator UntilHint(Func<bool> cond, string hint, float firstDelay = 35f, float every = 55f, Func<Vector3> where = null)
        {
            if (cond()) yield break;
            Objective.Set(hint);
            Guide.Set(where);
            float t = 0f, next = Mathf.Min(firstDelay, 25f);
            while (!cond())
            {
                t += Time.deltaTime;
                if (t >= next && !string.IsNullOrEmpty(hint))
                {
                    // Si el cartel está apagado en Opciones, Luis lo piensa en voz alta; si no, el cartel titila
                    if (GameSettings.ShowObjectives) Objective.Pulse();
                    else Subtitles.Think(hint);
                    next += Mathf.Min(every, 40f);
                }
                yield return null;
            }
            Guide.Set(null);
            Objective.Clear();
        }

        IEnumerator Think(string line) { yield return Wait(Subtitles.Think(line) + 0.2f); }
        IEnumerator LuisSays(string line) { yield return Wait(Subtitles.Say("Luis", line) + 0.2f); }
        IEnumerator Say(Npc npc, string line) { yield return Wait(npc.Say(line) + 0.25f); }

        static void Hint(string line, float seconds = 7f) => KeyHint.Show(line, seconds);

        /// <summary>Mamá habla con Luis: no se puede ir caminando en el medio, pero sí mirar.</summary>
        void Talking(bool on) => P.MovementLocked = on;

        void Sfx(string clip, Vector3 pos, float vol = 1f, float minDist = 2f) =>
            GameAudio.PlayAt(SynthSounds.Get(clip), pos, SoundCategory.Efectos, vol, minDist);

        void Scare(string clip, float vol = 1f) => GameAudio.Play2D(SynthSounds.Get(clip), SoundCategory.Sustos, vol);

        bool InRoom => refs.luisRoomZone.PlayerInside;

        // A dónde señala la guía (tecla Q)
        static Func<Vector3> To(Component c) => () => c.transform.position;
        static Func<Vector3> To(Vector3 p) => () => p;

        /// <summary>La cama, o lo que falte hacer antes de poder acostarse.</summary>
        Vector3 WayToBed()
        {
            if (requireSawMom && !sawMom) return refs.momBedPoint.position;
            if (requireDoorClosed && !refs.luisDoor.IsFullyClosed) return refs.luisDoor.handles[0].position;
            if (requireLampOn && !refs.lamp.isOn) return refs.lamp.transform.position + Vector3.up * 0.3f;
            if (InRoom && !refs.curtain.isClosed) return refs.curtain.cloth.position;
            return refs.bed.headPoint.position;
        }

        /// <summary>El próximo ritual que falta.</summary>
        Vector3 NextRitual()
        {
            var held = refs.carry.Held;
            if (!refs.mirrorSpot.IsFilled && held != refs.clothes) return held == refs.towel ? refs.mirrorSpot.transform.position : refs.towel.transform.position;
            if (!refs.chairSpot.IsFilled) return held == refs.clothes ? refs.chairSpot.transform.position : refs.clothes.transform.position;
            if (!refs.curtain.isClosed) return refs.curtain.cloth.position;
            if (refs.luisRoomSwitch.isOn) return refs.luisRoomSwitch.transform.position;
            return refs.bed.headPoint.position;
        }

        IEnumerator WaitLyingDown(string hint)
        {
            P.CanGetUp = true;
            yield return UntilHint(() => P.IsLying, hint, 40f, 60f, WayToBed);
            P.CanGetUp = false; // ya está: ahora intenta dormir
        }

        IEnumerator FadeOutToNext()
        {
            P.InputLocked = true;
            KeyHint.Clear();
            Phone.ForceLower();
            yield return refs.sleep.CloseEyes(1.6f);
            yield return ScreenFader.Instance.FadeTo(1f, 1.2f);
            yield return refs.sleep.OpenEyes(0.01f);
            P.InputLocked = false;
        }

        IEnumerator Calm(float seconds)
        {
            // Momento de calma: sólo sonidos de la casa
            if (P.IsLying) Objective.Set("Quedate acostado e intentá dormir. (Espacio: cerrar los ojos)");
            float t = 0f;
            while (t < seconds)
            {
                float step = UnityEngine.Random.Range(9f, 16f);
                yield return Wait(step);
                t += step;
                if (UnityEngine.Random.value < 0.4f) Sfx("crujido", P.transform.position + UnityEngine.Random.onUnitSphere * 4f, 0.25f);
            }
            Objective.Clear();
        }

        void SetTv(bool on)
        {
            refs.tv.SetOn(on, Moves.Instant);
        }

        // =====================================================================
        // 22:30 · La cena
        // =====================================================================

        IEnumerator Cena()
        {
            var m = refs.mariana;
            m.Place(refs.momDinnerSeat.position, refs.momDinnerSeat.eulerAngles.y);
            m.Face(P.transform.position, true);
            plateTaken = false;
            Hint("Mouse: mirar");
            yield return Wait(2f);
            yield return Say(m, "¿Te gustó, Lu? Mañana seguramente comamos milanesas.");
            yield return LuisSays("Sí, ma, estuvo rico.");
            yield return Say(m, "Hoy llamó tu papá...");
            yield return LuisSays("Ah... ¿y?");
            yield return Say(m, "Bueno. Lo de siempre. Dice que el sábado no puede.");
            yield return LuisSays("Estaba cantado igual.");
            yield return Say(m, "No le des bola. Llevá el plato y andá a acostarte, que se hace tarde.");
            refs.plateHook.Set("Llevar el plato a la cocina", _ => { plateTaken = true; refs.plateHook.Clear(); });
            Hint("E: usar lo que mirás", 9f);
            yield return UntilHint(() => plateTaken, "Llevá el plato a la cocina: mirá el plato de la mesa y apretá E.", 15f, 40f, To(refs.plateHook));
            heldPlate = Moves.Copy(refs.plateHook.transform.parent);
            refs.plateHook.transform.parent.gameObject.SetActive(false);
            Sfx("vaso", P.transform.position + Vector3.up, 0.12f);
            StartCoroutine(Moves.Glide(heldPlate, P.playerCamera.transform, new Vector3(0.2f, -0.27f, 0.46f), Quaternion.Euler(-6f, 0f, 4f), 0.6f, 0.05f));
            // Se para y sale de la silla
            P.Seated = false;
            yield return P.GuideTo(refs.dinnerStand.position, refs.dinnerStand.position + new Vector3(-2f, 1.35f, 1.6f), 1.5f);
            Hint("WASD: caminar · Mouse: mirar · Esc: pausa", 10f);
            yield return UntilHint(() => refs.kitchenZone.PlayerInside, "Llevá el plato a la bacha de la cocina (la puerta de la izquierda).", 20f, 40f, To(refs.sinkHook));
            yield return UntilHint(() => Vector3.Distance(Flat(P.transform.position), Flat(refs.sinkHook.transform.position)) < 1.5f, "Dejá el plato en la bacha de la cocina.", 20f, 40f, To(refs.sinkHook));
            var sink = refs.dirtyPlate.transform;
            yield return Moves.Glide(heldPlate, null, sink.position, sink.rotation, 0.7f, 0.12f);
            Sfx("vaso", refs.sinkHook.transform.position, 0.3f);
            refs.dirtyPlate.SetActive(true);
            DropPlateCopy();
            yield return Think("Lo dejo en la bacha.");
            // Mamá se levanta de la mesa y viene a la cocina
            m.Place(refs.momStand.position, 270f);
            var coming = StartCoroutine(m.GoTo(new Vector3(3.1f, 0f, 2.7f), 1.5f));
            yield return LuisSays("¿Querés que lave, ma?");
            yield return Say(m, "No, tranqui, Lu, dejá ahí que ya los lavo yo. Andá a acostarte, mejor.");
            yield return coming;
            m.Face(P.transform.position);
            Talking(true);
            yield return P.TurnToward(m.transform.position + Vector3.up * 1.5f, 0.8f);
            yield return LuisSays("Ma... me da un poco de cagazo dormir. Estoy un toque incómodo con todo.");
            yield return Say(m, "Tranquilo, hijito. Vos tratá de cerrar los ojos y descansá.");
            yield return Say(m, "Cualquier cosa me despertás, o te venís a acostar conmigo.");
            yield return LuisSays("Ya sé, ya sé. Pero igual estoy medio grande para eso.");
            yield return Say(m, "Sí, ya sé, pero no está de más decírtelo. Buenas noches, Lu, que descanses.");
            Talking(false);
            StartCoroutine(WashDishes(m));
            Hint("Shift: caminar más rápido · Tab: celular · F: linterna · Q: a dónde ir", 12f);
            yield return UntilHint(() => InRoom, "Andá a tu pieza: arriba, por la escalera del living. Es la primera puerta del pasillo.", 25f, 45f, To(new Vector3(1.8f, 4f, 2.4f)));
        }

        bool plateTaken;
        Transform heldPlate;

        void DropPlateCopy()
        {
            if (heldPlate != null) Destroy(heldPlate.gameObject);
            heldPlate = null;
        }

        /// <summary>Se sirve agua: el vaso va abajo del chorro, se llena, Luis toma y lo deja donde estaba.</summary>
        IEnumerator DrinkWater()
        {
            Phone.ForceLower();
            var tap = refs.sinkTap;
            var spout = new Vector3(tap.stream.position.x, 0f, tap.stream.position.z);
            var home = refs.waterGlass;
            yield return P.GuideTo(refs.sinkStand.position, spout + Vector3.up * 0.95f, 0.5f);
            P.InputLocked = true;
            var glass = Moves.Copy(home);
            var waterHome = home.Find("Agua");
            waterHome.GetComponent<MeshRenderer>().enabled = true;
            var water = Moves.Copy(waterHome);
            waterHome.GetComponent<MeshRenderer>().enabled = false;
            water.SetParent(glass, true);
            var part = water.GetChild(0);
            part.localScale = Vector3.one;
            var full = Vector3.one;
            water.localScale = new Vector3(full.x, 0.001f, full.z);
            SetRenderers(home, false);
            yield return Moves.Glide(glass, null, spout + Vector3.up * 0.925f, home.rotation, 0.6f, 0.06f);
            tap.Run(true);
            Sfx("agua", spout + Vector3.up, 0.6f);
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                water.localScale = new Vector3(full.x, full.y * Mathf.Clamp01((t - 0.3f) / 1.5f), full.z);
                yield return null;
            }
            tap.Run(false);
            yield return Wait(0.25f);
            var cam = P.playerCamera.transform;
            StartCoroutine(P.TurnToward(refs.jacketPoint.position + new Vector3(1.4f, 1.35f, 0.4f), 0.9f));
            yield return Moves.Glide(glass, cam, new Vector3(0.02f, -0.17f, 0.2f), Quaternion.Euler(-20f, 0f, 0f), 0.8f);
            P.InputLocked = true;
            GameAudio.Play2D(SynthSounds.Get("trago"), SoundCategory.Efectos, 0.5f);
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                glass.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, -62f, k), 0f, 0f);
                water.localScale = new Vector3(full.x, full.y * (1f - 0.8f * k), full.z);
                yield return null;
            }
            yield return Moves.Glide(glass, null, home.position, home.rotation, 0.7f, 0.05f);
            Sfx("vaso", home.position, 0.06f);
            SetRenderers(home, true);
            Destroy(glass.gameObject);
            P.InputLocked = false;
        }

        static void SetRenderers(Transform t, bool on)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) if (r.name != "Agua") r.enabled = on;
        }

        /// <summary>Mamá se queda lavando los platos mientras Luis sube.</summary>
        IEnumerator WashDishes(Npc m)
        {
            yield return Wait(0.6f);
            yield return m.GoTo(refs.sinkStand.position, 1.2f);
            m.Face(refs.sinkHook.transform.position);
            refs.sinkTap.Run(true);
            while (current == Checkpoint.Cena)
            {
                yield return Wait(UnityEngine.Random.Range(2.2f, 3.2f));
                if (UnityEngine.Random.value < 0.4f) Sfx("vaso", refs.sinkHook.transform.position, 0.08f);
            }
        }

        /// <summary>Mamá vuelve a su pieza caminando: sube, abre la puerta, entra, cierra y se acuesta.</summary>
        IEnumerator MomGoesToBed(float speed = 1.35f)
        {
            var m = refs.mariana;
            var inside = new Vector3(9.3f, 3f, 3.35f);
            yield return m.GoTo(inside, speed);
            if (!m.ArrivedAt(inside)) yield break; // la historia siguió sin esperarla
            if (refs.momDoor.OpenAmount > 0.1f) refs.momDoor.SetOpen(false);
            yield return m.GoTo(new Vector3(8.4f, 3f, 2.7f), speed);
            while (refs.momDoor.IsMoving) yield return null;
            MomToBed();
        }

        /// <summary>Camina hasta un lugar y desaparece (el Gordito, la figura...).</summary>
        IEnumerator WalkAndHide(Npc npc, Vector3 target, float speed = -1f)
        {
            yield return npc.GoTo(target, speed);
            npc.Show(false);
        }

        void MomToBed()
        {
            var m = refs.mariana;
            m.voiceClip = "voz_mujer";
            m.Show(true);
            m.PlaceLying(refs.momBedPoint.position, refs.momBedPoint.eulerAngles.y);
        }

        // =====================================================================
        // 23:00 · Los rituales
        // =====================================================================

        IEnumerator Rituales()
        {
            requireRituals = true;
            refs.luisRoomSwitch.SetOn(true); // entró y prendió la luz
            yield return Think("Bueno. Pero antes de acostarme...");
            yield return Think("Tapar el espejo con la toalla. Cerrar la cortina. Algo arriba de la silla.");
            bool saidChair = false;
            Guide.Set(NextRitual);
            float t = 0f;
            while (!P.IsLying)
            {
                t += Time.deltaTime;
                if (!saidChair && refs.chairSpot.IsFilled)
                {
                    saidChair = true;
                    Subtitles.Say("Luis", "Si dejás una silla vacía, estás invitando a que alguien se siente. No sé si es real, pero ni en pedo me arriesgo.");
                }
                Objective.Set(RitualList());
                if (t > 40f)
                {
                    t = 0f;
                    if (GameSettings.ShowObjectives) Objective.Pulse();
                    else Subtitles.Think(LieDownCheck() ?? "Ya está. Me acuesto.");
                }
                yield return null;
            }
            Objective.Clear();
            Guide.Set(null);
            requireRituals = false;
            RitualsChanged();
            // Deja el celular cargando en la mesa de luz
            Phone.HasPhone = false;
            Phone.NoPhoneThought = "Lo dejé cargando en la mesa de luz.";
            refs.phoneOnNightstand.transform.parent.gameObject.SetActive(true);
            yield return PutPhoneDown();
            refs.luisDoor.SetAngleInstant(-38f);
            yield return Think("La puerta la dejo un toque abierta, así entra el Gordito.");
            yield return Wait(2f);
            yield return FadeOutToNext();
        }

        /// <summary>El celular viaja de la mano a la mesa de luz.</summary>
        IEnumerator PutPhoneDown()
        {
            var prop = refs.phoneOnNightstand.transform.parent;
            var copy = Moves.Copy(prop);
            var cam = P.playerCamera.transform;
            prop.gameObject.SetActive(false);
            copy.SetPositionAndRotation(cam.TransformPoint(new Vector3(0.15f, -0.3f, 0.35f)), cam.rotation);
            yield return Moves.Glide(copy, null, prop.position, prop.rotation, 0.9f, 0.08f);
            Sfx("paso", prop.position, 0.12f);
            prop.gameObject.SetActive(true);
            Destroy(copy.gameObject);
        }

        string RitualList()
        {
            static string Item(bool done, string text) => done ? $"\n<color=#8fc48f>  ■  {text}</color>" : $"\n  □  {text}";
            bool rituals = refs.mirrorSpot.IsFilled && refs.curtain.isClosed && refs.chairSpot.IsFilled;
            return "Los rituales antes de dormir:"
                + Item(refs.mirrorSpot.IsFilled, "Tapá el espejo con la toalla (está sobre la cama)")
                + Item(refs.curtain.isClosed, "Cerrá la cortina de la ventana")
                + Item(refs.chairSpot.IsFilled, "Poné la ropa del piso arriba de la silla")
                + Item(rituals && !refs.luisRoomSwitch.isOn, "Apagá la luz (llave al lado de la puerta)")
                + Item(false, "Acostate (E en la cama)");
        }

        // =====================================================================
        // 00:00 · No puedo dormir
        // =====================================================================

        IEnumerator NoPuedoDormir()
        {
            P.CanGetUp = false;
            refs.phoneOnNightstand.transform.parent.gameObject.SetActive(true);
            Phone.HasPhone = false;
            yield return Wait(4f);
            Sfx("perro", new Vector3(-20, 1, 15), 0.4f, 6f);
            yield return Calm(20f);
            Sfx("moto", new Vector3(20, 1, 30), 0.5f, 8f);
            yield return Wait(6f);
            yield return Think("No puedo dormir.");
            yield return Think("Bueno. Un ratito de celu.");
            StartCoroutine(Moves.Pocket(refs.phoneOnNightstand.transform.parent, P.playerCamera));
            Sfx("tela", refs.phoneOnNightstand.transform.position, 0.3f);
            refs.phoneOnNightstand.transform.parent.gameObject.SetActive(false);
            Phone.HasPhone = true;
            Hint("Tab: sacar o guardar el celular · con el celular en la mano: 1 Tiago, 2 Abu, 3 videos", 12f);
            yield return UntilHint(() => Phone.IsRaised, "Sacá el celular (Tab).", 20f, 40f);

            // Chat con Tiago que se va apagando
            yield return Wait(3f);
            Phone.AddMessage(true, "Tiago", "estas despierto?");
            yield return Wait(7f);
            Phone.AddMessage(true, "Luis", "si, no me puedo dormir");
            yield return Wait(6f);
            Phone.AddMessage(true, "Tiago", "jaja yo tampoco");
            yield return Wait(9f);
            Phone.AddMessage(true, "Tiago", "bueno");
            yield return Wait(8f);
            Phone.AddMessage(true, "Tiago", "me voy a ver unos tiktoks a ver si me da sueño");
            yield return Wait(4f);
            Phone.AddMessage(true, "Luis", "dale");
            yield return Wait(4f);
            yield return Think("Qué triste que no haya nadie jugando a nada en el Discord.");

            // El audio de Abu
            abuChoiceMade = false;
            Phone.AbuChoicePending = true;
            yield return Think("El chat del abu... y yo nunca escuché su último audio.");
            yield return UntilHint(() => abuChoiceMade, "Abrí el chat de Abu (con el celular, tecla 2) y elegí: 1 reproducir el audio, 2 no reproducirlo.", 25f, 45f);
            S.decidioAudioAbu = true;
            if (abuChoice)
            {
                S.escuchoAudioAbu = true;
                yield return PlayAbuAudio();
                yield return Wait(2f);
                yield return Think("...");
            }
            else
            {
                yield return Think("No. Hoy no.");
            }
            yield return Wait(3f);

            // El vaso
            Sfx("vaso", refs.glassBreakPoint.position, 1f, 5f);
            refs.glassShards.SetActive(true);
            P.AddShake(0.25f);
            yield return Wait(1.2f);
            yield return Think("¿Qué fue eso?");
            yield return Think("Algo se rompió abajo.");
            yield return Think("No bajo ni en pedo.");
            yield return Wait(3f);

            // La figura en la puerta, mientras mira la pantalla
            yield return UntilHint(() => Phone.IsRaised && Phone.RaisedSeconds > 0f, "Mirá videos para distraerte (Tab y después 3).", 15f, 30f);
            Phone.ResetCounters();
            Objective.Set("Mirá videos para distraerte (Tab y después 3).");
            yield return Until(() => Phone.IsRaised && Phone.RaisedSeconds > 6f);
            Objective.Clear();
            yield return FigureRun();
            yield return Wait(0.6f);
            Scare("latido", 0.8f);
            yield return LuisSays("¡Ay, la puta que me parió!");
            yield return Think("Estoy flasheando. Estoy cansado, pero no tengo sueño.");
            P.CanGetUp = true;
            requireDoorClosed = true;
            requireLampOn = true;
            refs.lamp.usable = true;
            yield return Think("Mejor cierro la puerta. Y prendo la lamparita.");
            // Está acostado: tiene que levantarse a cerrar la puerta de verdad
            yield return UntilHint(() => P.IsLying && refs.luisDoor.IsFullyClosed && refs.lamp.isOn,
                "Levantate (E), cerrá la puerta de tu pieza, prendé la lamparita de la mesa de luz y acostate.", 30f, 45f, WayToBed);
            P.CanGetUp = false;
            requireDoorClosed = requireLampOn = false;
            yield return Wait(3f);
            yield return FadeOutToNext();
        }

        IEnumerator PlayAbuAudio()
        {
            string[] lines =
            {
                "Hola, Lu. Mirá, yo sé que por ahí no tenés la mejor relación con tu papá...",
                "pero el cariño de tus abuelos nunca lo vas a perder.",
                "Tu papá no tiene que ser el puente entre nosotros, el cariño es inmenso.",
                "La verdad... es que ya estoy grande y me gustaría verte.",
                "Ah, te mandé por Mercado Libre la campera de cuero, esa que siempre te gustó y la querías.",
                "Bueno... ojalá nos veamos pronto. No hay nada que quiera más que abrazarte,",
                "comernos un buen asado y escucharte tocar la guitarra.",
            };
            var voice = GameAudio.PlayAt(SynthSounds.Get("voz_abu"), Phone.phone.position, SoundCategory.Voces, 0.45f, 0.5f);
            foreach (var l in lines)
            {
                float d = Subtitles.Say("Abu", l);
                yield return Wait(d);
                if (voice == null || !voice.isPlaying)
                    voice = GameAudio.PlayAt(SynthSounds.Get("voz_abu"), Phone.phone.position, SoundCategory.Voces, 0.45f, 0.5f);
            }
            if (voice != null) voice.Stop();
        }

        IEnumerator FigureRun()
        {
            var f = refs.figura;
            f.Show(true);
            f.Place(refs.doorwayRunPathA.position, 270f);
            for (int k = 0; k < 4; k++) Sfx("paso_madera", refs.doorwayRunPathA.position + Vector3.left * k * 1.2f, 0.5f);
            yield return f.WalkTo(refs.doorwayRunPathB.position, 6.5f);
            f.Show(false);
        }

        // =====================================================================
        // 00:30 · La ventana (la silueta en el techo)
        // =====================================================================

        IEnumerator Silueta()
        {
            refs.sleep.targetBlur = 0.4f;
            refs.curtain.Scripted = true; // la cortina queda como está hasta que pase
            yield return Calm(12f);
            Sfx("golpes_ventana", refs.luisWindow.transform.position, 0.35f);
            yield return Wait(1.5f);
            yield return Think("¿Qué es eso? ¿La ventana?");
            // Media cabeza y los deditos, asomados por el hueco que deja la cortina
            refs.windowBranch.SetActive(false);
            refs.windowHangingFigure.SetActive(true);
            var fig = refs.windowHangingFigure.transform.position;
            float looked = 0f;
            Objective.Set("Mirá hacia la ventana, por el borde de la cortina (a tu izquierda).");
            while (Vector3.Angle(P.playerCamera.transform.forward, fig - P.playerCamera.transform.position) > 16f && looked < 16f)
            {
                looked += Time.deltaTime; // si no mira, los ojos se le van solos
                yield return null;
            }
            Objective.Clear();

            // Se queda duro: no puede ni moverse ni dejar de mirar hasta que pestañee
            Phone.ForceLower();
            refs.sleep.AutoBlink = false;
            P.InputLocked = true;
            yield return P.TurnToward(fig, 1.1f);
            refs.sleep.targetBlur = 0.12f;
            Scare("latido", 0.9f);
            bool blinked = false;
            void OnBlink()
            {
                blinked = true; // pasa con los ojos cerrados: al abrirlos, era la rama
                refs.windowHangingFigure.SetActive(false);
                refs.windowBranch.SetActive(true);
            }
            refs.sleep.PlayerBlinked += OnBlink;
            Subtitles.Think("Hay alguien. Hay alguien ahí afuera, mirándome.");
            float stare = 0f, beat = 3.2f;
            var eyeCam = P.playerCamera;
            float fov = eyeCam.fieldOfView;
            while (!blinked)
            {
                stare += Time.deltaTime;
                // No puede sacarle los ojos de encima: la vista se le va cerrando sobre la ventana
                eyeCam.fieldOfView = Mathf.Lerp(fov, 30f, Mathf.SmoothStep(0f, 1f, stare / 7f));
                if (stare > 2.2f)
                {
                    KeyHint.Show("Espacio: pestañear", 0f);
                    Objective.Set("No te podés mover. Pestañeá (Espacio).");
                }
                beat -= Time.deltaTime;
                if (beat <= 0f) { beat = Mathf.Max(0.9f, 2.4f - stare * 0.06f); Scare("latido", Mathf.Min(0.9f, 0.35f + stare * 0.03f)); }
                yield return null;
            }
            refs.sleep.PlayerBlinked -= OnBlink;
            KeyHint.Clear();
            Objective.Clear();
            refs.sleep.targetBlur = 0f;
            yield return Wait(1.8f); // se ve bien la rama
            for (float t = 0, from = eyeCam.fieldOfView; t < 1.6f; t += Time.deltaTime)
            {
                eyeCam.fieldOfView = Mathf.Lerp(from, fov, Mathf.SmoothStep(0f, 1f, t / 1.6f));
                yield return null;
            }
            eyeCam.fieldOfView = fov;
            yield return Think("Es la rama. Es la rama del árbol, boludo.");
            P.InputLocked = false;
            refs.sleep.AutoBlink = true;
            refs.sleep.targetBlur = 0.25f;
            refs.curtain.Scripted = false;
            yield return Think("Qué cagazo. Ya estoy re perseguido.");
            yield return Calm(25f);
            yield return FadeOutToNext();
        }

        // =====================================================================
        // 01:00 · El paquete (idea de Tiago)
        // =====================================================================

        IEnumerator Paquete()
        {
            yield return Wait(4f);
            bool answered = false;
            refs.frontDoorHook.Set("Abrir la puerta", _ => { answered = true; refs.frontDoorHook.Clear(); });
            StartCoroutine(KnockUntil(() => answered));
            yield return Wait(2f);
            P.AddShake(0.2f);
            yield return Think("¡¿Ey, ey, qué pasa?! ¿Quién golpea así a esta hora?");
            P.CanGetUp = true;
            yield return Think("Es la puerta de entrada.");
            yield return UntilHint(() => answered, "Bajá a la puerta de entrada (planta baja, del lado del living) y abrí con E.", 30f, 45f, To(refs.frontDoorHook));
            // Desde acá hasta que el guardia se va, la puerta la maneja la historia
            refs.frontDoor.Scripted = true;
            Phone.ForceLower();
            P.InputLocked = true;
            var g = refs.guardia;
            g.Show(true);
            g.Place(refs.guardPoint.position, 180f);
            var box = refs.package.transform;
            var hands = g.transform.position + new Vector3(0, 1.02f, -0.35f);
            refs.package.SetActive(true);
            box.SetPositionAndRotation(hands, packageHome.rot);
            var face = g.transform.position + Vector3.up * 1.62f;
            var front = new Vector3(refs.frontDoor.transform.position.x - 0.62f, P.transform.position.y, 9.62f);
            StartCoroutine(OpenAfter(refs.frontDoor, 0.45f));
            yield return P.GuideTo(front, face, 0.9f);
            yield return Wait(0.5f);
            yield return Say(g, "Buenas noches. Disculpe la hora. Seguridad del barrio.");
            yield return Say(g, "Llegó esto para ustedes, de Mercado Libre.");
            yield return LuisSays("¿A esta hora? ¿Y hacía falta golpear así?");
            float bye = g.Say("Se lo dejo acá. Buenas noches.");
            // Luis agarra la caja y la apoya al lado de la puerta
            var arms = P.playerCamera.transform.position + (face - P.playerCamera.transform.position).normalized * 0.75f + Vector3.down * 0.35f;
            StartCoroutine(P.TurnToward(arms, 0.8f));
            yield return MoveBox(box, arms, 1.1f, 0.1f);
            StartCoroutine(P.TurnToward(packageHome.pos, 1f));
            yield return MoveBox(box, packageHome.pos, 1.1f, 0.15f);
            Sfx("paso", packageHome.pos, 0.5f);
            S.vioPaquete = true;
            yield return Wait(Mathf.Max(0f, bye - 2.2f));
            StartCoroutine(g.WalkTo(refs.guardPoint.position + new Vector3(0.6f, 0, 5f), 1.6f));
            yield return P.TurnToward(refs.guardPoint.position + Vector3.up * 1.5f, 0.8f);
            refs.frontDoor.SetOpen(false);
            while (refs.frontDoor.IsMoving) yield return null;
            g.Show(false);
            refs.frontDoor.Scripted = false;
            P.InputLocked = false;
            yield return Think("Qué tipo raro. ¿Y mi mamá no se despertó con eso?");
            // Mamá durmiendo, con la puerta entreabierta
            MomToBed();
            refs.momDoor.SetAngleInstant(-30f);
            sawMom = false;
            requireSawMom = true;
            StartCoroutine(WatchMom());
            yield return WaitLyingDown("Andá a ver a mamá (la última puerta del pasillo, a la derecha). Después volvé a tu cama.");
            requireSawMom = false;
            refs.momDoor.SetAngleInstant(0f);
            yield return Calm(15f);
            yield return FadeOutToNext();
        }

        (Vector3 pos, Quaternion rot) packageHome;
        float normalFov;

        IEnumerator OpenAfter(Door door, float seconds)
        {
            yield return Wait(seconds);
            door.SetOpen(true);
        }

        IEnumerator MoveBox(Transform box, Vector3 to, float seconds, float arc)
        {
            Vector3 from = box.position;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                box.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
                yield return null;
            }
            box.position = to;
        }

        IEnumerator KnockUntil(Func<bool> stop)
        {
            while (!stop())
            {
                Sfx("golpes_puerta", refs.frontDoor.transform.position + Vector3.up * 1.2f, 1f, 6f);
                P.AddShake(0.05f);
                yield return Wait(UnityEngine.Random.Range(3.5f, 6f));
            }
        }

        IEnumerator WatchMom()
        {
            var momPos = refs.momBedPoint.position;
            yield return Until(() => (refs.momDoorZone.PlayerInside || refs.momRoomZone.PlayerInside)
                                     && P.IsLookingAt(momPos, 30f, 6f, refs.mariana.transform));
            sawMom = true;
            yield return Think("Va, ni se inmutó. Bueno, fue.");
        }

        // =====================================================================
        // 01:45 · Por una cabeza (la tele)
        // =====================================================================

        IEnumerator PorUnaCabeza()
        {
            yield return Calm(10f);
            // La tele explota a todo volumen
            var music = GameAudio.Loop(refs.tvSpeaker.gameObject, SynthSounds.Get("musica_tele"), SoundCategory.Musica, 1.6f, 0.8f, 9f);
            SetTv(true);
            var cat = refs.gordito;
            cat.Show(true);
            cat.Place(refs.catOnSofaPoint.position, refs.catOnSofaPoint.eulerAngles.y);
            refs.package.SetActive(false); // ya no está (Luis todavía no lo sabe)
            P.AddShake(0.3f);
            yield return Wait(1f);
            yield return LuisSays("¡¿Qué carajo?!");
            P.CanGetUp = true;
            yield return Think("¡La tele! ¡Va a despertar a todo el barrio!");
            bool off = false;
            refs.tvHook.Set("Apagar la tele", _ => { off = true; refs.tvHook.Clear(); });
            yield return UntilHint(() => off, "Bajá al living y apagá la tele (E).", 25f, 40f, To(refs.tvHook));
            refs.tvHook.Clear();
            GameAudio.StopLoop(refs.tvSpeaker.gameObject);
            Sfx("tele_off", refs.tvSpeaker.position, 0.6f);
            SetTv(false);
            yield return Wait(0.8f);
            yield return Think("Gordito... te acostaste arriba del control.");
            Sfx("maullido", cat.transform.position, 0.5f);
            yield return Wait(1f);

            // Mamá aparece
            var m = refs.mariana;
            m.Show(true);
            m.Place(new Vector3(6.6f, 1.5f, 7.2f), 0f);
            Talking(true);
            yield return m.GoTo(new Vector3(5.3f, 0f, 9.7f), 1.7f);
            m.Face(P.transform.position);
            float q = m.Say("¿Qué estás haciendo?");
            yield return Wait(0.5f);
            yield return P.TurnToward(m.transform.position + Vector3.up * 1.5f, 0.7f);
            yield return Wait(Mathf.Max(0f, q - 1.1f));
            yield return LuisSays("Nada, el Gordito se acostó arriba del control y se prendió la tele.");
            yield return LuisSays("¿En serio te despertaste con la música y no con el guardia?");
            yield return Say(m, "¿Qué guardia?");
            yield return LuisSays("Trajo un paquete de Mercado Libre, lo dejé ahí, mirá...");
            yield return P.TurnToward(packageHome.pos, 0.8f);
            yield return Wait(1.2f);
            yield return Think("No hay nada.");
            yield return LuisSays("Va... lo habré soñado.");
            yield return Say(m, "Andá a dormir, Lu. Es tardísimo.");
            Talking(false);
            StartCoroutine(MomGoesToBed());
            StartCoroutine(WalkAndHide(cat, new Vector3(0.9f, 0f, 3.9f)));
            yield return WaitLyingDown("Volvé a tu cama y acostate.");
            yield return Calm(12f);
            yield return FadeOutToNext();
        }

        // =====================================================================
        // 02:15 · Agua y campera (+ 02:30 se quema el foco, 02:45 primer indicio)
        // =====================================================================

        IEnumerator AguaYCampera()
        {
            refs.lamp.SetOn(true);
            yield return Wait(4f);
            P.CanGetUp = true;
            yield return Think("Tengo la boca seca. Voy a buscar agua.");
            bool water = false;
            refs.sinkHook.Set("Servir un vaso de agua", _ => { water = true; refs.sinkHook.Clear(); });
            refs.kitchenSwitch.usable = false;
            refs.kitchenSwitch.notUsableThought = "No, si prendo todo me desvelo. Con lo que se ve, alcanza.";
            refs.jacketReal.SetActive(false);
            refs.jacketMan.SetActive(true);
            yield return UntilHint(() => refs.kitchenZone.PlayerInside, "Bajá a la cocina a buscar agua.", 30f, 45f, To(refs.sinkHook));
            yield return Think("¿Y esto? El vaso... El Gordito, otra vez.");

            // El hombre sonriendo al fondo: se ve mientras busca el agua (si mira para ese lado)
            var jacketWatch = StartCoroutine(JacketMan());
            yield return UntilHint(() => water && !jacketTalking, "Servite agua en la canilla de la cocina (E).", 20f, 40f, To(refs.sinkHook));
            StopCoroutine(jacketWatch);
            refs.jacketMan.SetActive(false);
            refs.jacketReal.SetActive(true);
            refs.kitchenSwitch.usable = true;
            refs.sinkHook.Clear();
            yield return DrinkWater();
            yield return Think("Listo. A la cama. La estoy pasando como el orto.");
            yield return WaitLyingDown("Volvé a tu cama y acostate.");

            // 02:30 · Se quema el foco
            refs.clock.JumpTo(2, 30);
            yield return Wait(8f);
            yield return refs.lamp.BurnOut();
            P.AddShake(0.08f);
            yield return Think("Nah, bueno. Lo que faltaba.");
            yield return Think("Se quemó. La puta madre.");
            yield return Calm(15f);

            // 02:45 · Primer indicio
            refs.clock.JumpTo(2, 45);
            yield return Think("Tengo ganas de irme a acostar con mi mamá y que todo esto se termine.");
            yield return Wait(2f);
            yield return Think("Pero es poco serio tener 14 y seguir durmiendo con mi mamá. Pincho.");
            yield return Think("Tengo que aprender a dormir solo. Todo tiene explicación.");
            yield return Calm(15f);
            yield return FadeOutToNext();
        }

        bool jacketTalking;

        IEnumerator JacketMan()
        {
            var corner = refs.jacketPoint.position + Vector3.up * 1.6f;
            bool spotted = false;
            while (true)
            {
                float dist = Vector3.Distance(P.playerCamera.transform.position, corner);
                bool looking = P.IsLookingAt(corner, 25f, 8f, refs.jacketMan.transform);
                if (looking && !spotted && dist > 2.4f)
                {
                    spotted = true;
                    Scare("latido", 0.8f);
                    Subtitles.Comment("¿Hay... alguien ahí? En el rincón...");
                }
                if (looking && dist <= 2.4f) break;
                yield return null;
            }
            jacketTalking = true;
            refs.jacketMan.SetActive(false);
            refs.jacketReal.SetActive(true);
            yield return Think("Es la campera del abuelo.");
            yield return Think("La puta madre... es la campera colgada.");
            jacketTalking = false;
        }

        // =====================================================================
        // 03:00 · Tormenta (Gordito en la ventana, el pis)
        // =====================================================================

        IEnumerator Tormenta()
        {
            refs.weather.SetStorm(true);
            LightSwitch.SetHousePower(false);
            Phone.Wifi = false;
            yield return Wait(3f);
            yield return refs.weather.Strike(true, 1.2f);
            yield return Wait(2f);
            yield return Think("Se cortó la luz. Y el wifi.");
            yield return Think("¿Y el Gordito? Se debe estar mojando, pobre.");
            yield return Think("¿Gordito?");
            yield return Calm(15f);

            // Golpes en la ventana
            bool stop = false;
            StartCoroutine(WindowKnocks(() => stop));
            yield return Wait(1f);
            Scare("latido", 0.7f);
            P.CanGetUp = true;
            yield return Think("Alguien está golpeando la ventana. Como si quisiera abrirla.");
            var glass = refs.luisWindow.transform.position;
            yield return UntilHint(() => !refs.curtain.isClosed && P.IsLookingAt(glass, 25f, 4f, refs.luisWindow.transform),
                "Abrí la cortina (E) y mirá la ventana.", 25f, 40f, To(refs.luisWindow));
            stop = true;
            refs.curtain.Scripted = true; // que no la cierre justo ahora
            Talking(true);
            StartCoroutine(P.TurnToward(glass, 0.5f));
            refs.catSilhouette.SetActive(true);
            yield return Wait(0.6f);
            yield return refs.weather.Strike(false, 0.8f);
            Scare("violonchelo", 0.7f);
            P.AddShake(0.25f);
            yield return Wait(0.8f);
            yield return LuisSays("¡La puta madre!");
            yield return refs.weather.Strike(false, 2f);
            yield return Think("Es... es el Gordito. Está todo mojado.");
            bool opened = false;
            Talking(false);
            refs.luisWindow.Set("Abrir la ventana", _ => { opened = true; refs.luisWindow.Clear(); });
            yield return UntilHint(() => opened, "Abrile la ventana al Gordito (E en la ventana).", 15f, 30f, To(refs.luisWindow));
            refs.luisWindow.Clear();
            S.abrioVentanaGordito = true;
            refs.luisSash.SetOpen(true);
            yield return Wait(0.5f);
            refs.catSilhouette.SetActive(false);
            Sfx("maullido", glass, 0.6f);
            // Entra por la ventana, salta al piso y se mete abajo de la cama
            var cat = refs.gordito;
            cat.Show(true);
            cat.Place(new Vector3(-0.15f, 3.95f, 2.1f), 90f);
            Subtitles.Think("Vení, vení. Pobrecito.");
            yield return cat.WalkTo(new Vector3(0.08f, 3.95f, 2.1f), 0.5f);
            yield return MoveBox(cat.transform, new Vector3(0.75f, 3.0f, 2.45f), 0.45f, 0.25f);
            Sfx("paso", cat.transform.position, 0.3f);
            yield return Wait(1.2f);
            refs.peePuddle.SetActive(true);
            yield return Wait(0.8f);
            yield return cat.WalkTo(new Vector3(0.33f, 3.0f, 1.7f), 1.3f);
            yield return cat.WalkTo(new Vector3(1.0f, 3.0f, 1.15f), 1.3f);
            cat.Show(false);
            refs.luisSash.SetOpen(false);
            refs.curtain.Scripted = false;

            // El pis
            float walked = 0f;
            Vector3 last = P.transform.position;
            // Con cartel: si uno se queda quieto, o se fue al baño, igual sabe cómo seguir. El pis está en la pieza, no vale pisarlo en otro lado
            yield return UntilHint(() =>
            {
                if (InRoom) walked += Vector3.Distance(last, P.transform.position);
                last = P.transform.position;
                return refs.peeZone.PlayerInside || (InRoom && walked > 1.5f) || P.IsLying;
            }, "Cerrá la cortina y acostate.", 15f, 30f, WayToBed);
            if (!P.IsLying)
            {
                Sfx("pis", P.transform.position, 0.6f);
                yield return Think("¿Qué...? Está mojado.");
                yield return Think("Qué asco. El Gordito se hizo pis.");
                yield return Think("Bueno, mañana lo limpio.");
                S.seSacoMedias = true;
                refs.socksOnFloor.SetActive(true);
                yield return Think("Me saco las medias. Qué asco.");
            }
            yield return WaitLyingDown("Cerrá la cortina y acostate.");
            yield return Calm(15f);
            yield return FadeOutToNext();
        }

        IEnumerator WindowKnocks(Func<bool> stop)
        {
            while (!stop())
            {
                Sfx("golpes_ventana", refs.luisWindow.transform.position, 0.8f);
                yield return Wait(UnityEngine.Random.Range(2.5f, 4.5f));
            }
        }

        // =====================================================================
        // 03:45 · La gotera (el bowl, mamá atrás, rituales rotos)
        // =====================================================================

        IEnumerator Gotera()
        {
            refs.leakDrip.SetActive(true);
            refs.leakSpot.gameObject.SetActive(true);
            yield return Wait(5f);
            yield return Think("¿Y eso? ...Gotea.");
            yield return Think("La puta madre, se va a mojar todo.");
            P.CanGetUp = true;
            yield return Think("Necesito algo para que caiga el agua. Un bowl de la cocina.");
            yield return Think("La cocina. A oscuras. Buenísimo.");

            bool grabbed = false;
            refs.bowlShelfHook.Set("Agarrar un bowl", _ => { grabbed = true; refs.bowlShelfHook.Clear(); });
            yield return UntilHint(() => grabbed, "Bajá a la cocina y agarrá un bowl de metal del estante (E).", 40f, 50f, To(refs.bowlShelfHook));
            refs.bowlShelfHook.Clear();

            // Se cae otro bowl con un estruendo
            Scare("bowl", 1f);
            P.AddShake(0.2f);
            var bowl = refs.bowl;
            bowl.Locked = false;
            bowl.gameObject.SetActive(true);
            bowl.transform.SetParent(null, true);
            // El que manotea se le resbala del estante
            var slip = refs.shelfBowls[0];
            bowl.transform.SetPositionAndRotation(slip.transform.position, Quaternion.identity);
            slip.SetActive(false);
            StartCoroutine(Roll(bowl.transform, refs.bowlFallPoint.position));
            yield return Think("¡La puta madre! Voy a despertar a mi vieja.");

            // Rituales rotos mientras está abajo (no se avisa)
            BreakRituals();

            yield return UntilHint(() => refs.carry.Held == bowl, "Levantá el bowl que se cayó al piso (E).", 15f, 30f, To(refs.bowl));
            yield return Wait(1.2f);

            // Mamá pegadísima atrás
            var m = refs.mariana;
            var cam = P.playerCamera.transform;
            Vector3 spot = SpotBehind(cam);
            Phone.ForceLower();
            m.Show(true);
            m.Place(spot, 0f);
            m.Face(P.transform.position, true);
            P.InputLocked = true;
            Scare("violonchelo", 1.2f);
            yield return P.TurnToward(m.transform.position + Vector3.up * 1.55f, 0.35f);
            P.InputLocked = true;
            P.AddShake(0.35f);
            yield return Wait(0.8f);
            yield return Say(m, "¿Qué hacés despierto todavía?");
            yield return LuisSays("¡Mamá! Me... me re asustaste. Hay una gotera en mi pieza.");
            m.voiceClip = "balbuceo";
            yield return Say(m, "Se fue pero sigue con nosotros.");
            yield return LuisSays("¿Cómo? ¿Quién se fue?");
            yield return Say(m, "Se fue pero sigue con nosotros.");
            yield return LuisSays("Mamá, ¿qué estás diciendo?");
            m.voiceClip = "voz_mujer";
            yield return Say(m, "Ya fue. ¡Acostate y cerrá los ojos! Así podés intentar dormir.");
            P.InputLocked = false;
            StartCoroutine(MomGoesToBed());

            yield return UntilHint(() => refs.leakSpot.IsFilled, "Llevá el bowl a tu pieza y ponelo abajo de la gotera, en el rincón (E).", 40f, 50f, To(refs.leakSpot));
            S.bowlBajoGotera = true;
            bowl.Locked = true; // ya está en su lugar: que un E de más no lo levante
            var drip = refs.leakDrip.GetComponentInChildren<CategorizedSource>();
            if (drip != null) drip.FadeTo(0.35f, 1f);
            yield return Think("Listo. Por lo menos no se moja todo.");
            yield return WaitLyingDown("Acostate.");
            RitualsChanged();
            yield return Calm(20f);
            yield return FadeOutToNext();
        }

        /// <summary>Un lugar pegado a la espalda de Luis que no quede adentro de una pared o un mueble.</summary>
        Vector3 SpotBehind(Transform cam)
        {
            Vector3 back = -new Vector3(cam.forward.x, 0, cam.forward.z).normalized;
            Vector3 feet = P.transform.position;
            foreach (float dist in new[] { 0.62f, 0.5f })
                foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 130f, -130f })
                {
                    Vector3 s = feet + Quaternion.Euler(0, turn, 0) * back * dist;
                    bool hit = false;
                    foreach (var c in Physics.OverlapCapsule(s + Vector3.up * 0.4f, s + Vector3.up * 1.4f, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                        if (!(c is CharacterController) && c.GetComponentInParent<Npc>() == null && c.GetComponentInParent<CarryItem>() == null) hit = true;
                    if (!hit) return s;
                }
            return feet + back * 0.55f;
        }

        void BreakRituals()
        {
            if (refs.mirrorSpot.IsFilled)
            {
                var towel = refs.mirrorSpot.Placed;
                towel.PlacedAt = null;
                refs.mirrorSpot.Placed = null;
                towel.PlaceAt(refs.towelFloorPoint);
            }
            if (refs.chairSpot.IsFilled)
            {
                var clothes = refs.chairSpot.Placed;
                clothes.PlacedAt = null;
                refs.chairSpot.Placed = null;
                clothes.PlaceAt(refs.clothesFloorPoint);
            }
            RitualsChanged();
        }

        IEnumerator Roll(Transform t, Vector3 to)
        {
            Vector3 from = t.position;
            to.y = 0.05f;
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.4f)
            {
                float e = 1f - (1f - k) * (1f - k);
                t.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Abs(Mathf.Sin(k * 9f)) * 0.15f * (1 - k);
                t.rotation = Quaternion.Euler(0, k * 500f, Mathf.Sin(k * 20f) * 15f * (1 - k));
                yield return null;
            }
            t.position = to;
            t.rotation = Quaternion.identity;
        }

        // =====================================================================
        // 04:30 · Mamá desaparece
        // =====================================================================

        IEnumerator MamaDesaparece()
        {
            refs.mariana.Show(false); // la cama está vacía: mamá está en el baño
            yield return Wait(4f);
            yield return Think("Se fue pero sigue con nosotros.");
            yield return Think("¿Qué quiso decir? No me lo puedo sacar de la cabeza.");
            yield return Think("Estoy todo cagado. Voy a ver a mi mamá.");
            P.CanGetUp = true;
            refs.momDoor.SetAngleInstant(-30f);
            refs.momCurtain.SetClosed(false);
            refs.momCurtain.flapping = true;
            refs.momSash.SetAngleInstant(75f);
            yield return UntilHint(() => refs.momRoomZone.PlayerInside, "Andá a la pieza de mamá, al fondo del pasillo.", 30f, 45f, To(refs.momBedPoint));
            yield return Wait(0.6f);
            Scare("latido", 0.9f);
            yield return LuisSays("¿Ma?");
            yield return Wait(1.2f);
            refs.weather.StartCoroutine(refs.weather.Strike(true, 1f));
            yield return LuisSays("¡¿Mami?!");
            yield return Think("La cama vacía. La ventana abierta...");
            yield return Wait(2.5f);

            var m = refs.mariana;
            // Sale del baño de golpe, con un susto
            m.Show(true);
            m.Place(new Vector3(refs.momBathPoint.position.x, 3f, 1.25f), 0f);
            m.Face(P.transform.position, true);
            Talking(true);
            refs.momBathDoor.SetOpen(true);
            Scare("violonchelo", 1f);
            P.AddShake(0.35f);
            yield return P.TurnToward(m.transform.position + Vector3.up * 1.5f, 0.45f);
            yield return m.WalkTo(refs.momBathPoint.position, 1.1f);
            m.Face(P.transform.position);
            yield return Say(m, "¿Qué te pasa, Lu? Dejá de dar tantas vueltas, hijo, que ya es re tarde.");
            yield return LuisSays("No sé... tengo miedo.");
            yield return Say(m, "A ver, tranquilo. Tratá de respirar.");
            yield return Say(m, "Andá a tu cama e intentá dormir, como hablamos en la cena.");
            yield return Say(m, "Si te sigue dando mucho miedo, venís para mi pieza y vemos qué hacemos.");
            refs.momCurtain.flapping = false;
            refs.momCurtain.SetClosed(true);
            refs.momSash.SetOpen(false);
            Talking(false);
            StartCoroutine(MomBackToBed(m));
            yield return WaitLyingDown("Volvé a tu pieza y acostate.");
            MomToBed();
            refs.momDoor.SetAngleInstant(0f);
            refs.momBathDoor.SetAngleInstant(0f);
            yield return Calm(15f);
            yield return FadeOutToNext();
        }

        /// <summary>Espera a que Luis salga de la pieza y se acuesta.</summary>
        IEnumerator MomBackToBed(Npc m)
        {
            yield return Until(() => !refs.momRoomZone.PlayerInside || m.IsLying);
            if (m.IsLying) yield break;
            yield return m.GoTo(new Vector3(8.3f, 3f, 2.7f), 1.1f);
            yield return Wait(0.5f);
            MomToBed();
        }

        // =====================================================================
        // 04:45 · El pasillo (se decide el final bueno)
        // =====================================================================

        IEnumerator Pasillo()
        {
            yield return Wait(5f);
            yield return Think("No aguanto más.");
            P.CanGetUp = true;
            yield return Think("Me voy con mamá.");
            refs.momDoor.SetAngleInstant(0f);
            refs.momDoor.locked = true;
            refs.momDoor.lockedThought = "Mejor toco.";
            knockedMom = false;
            refs.momDoorKnock.Set("Tocar la puerta de mamá", _ => { knockedMom = true; refs.momDoorKnock.Clear(); }, () => canDecideHallway);

            yield return UntilHint(() => refs.hallZone.PlayerInside, "Salí al pasillo y andá hacia la pieza de mamá.", 30f, 45f, To(refs.momDoorKnock));
            refs.sleep.targetBlur = 0.75f;
            Sfx("bostezo", P.transform.position + Vector3.up * 1.5f, 0.6f);
            P.walkSpeed = baseWalk * 0.6f;

            // La silueta al fondo
            var sil = refs.hallSilhouette;
            sil.SetActive(true);
            Objective.Set("Seguí por el pasillo hacia la pieza de mamá.");
            yield return Until(() => P.IsInView(sil.transform.position + Vector3.up) || P.transform.position.x > 7f);
            yield return Wait(1.2f);
            sil.SetActive(false);
            StartCoroutine(refs.sleep.Blink(0.18f, 0.15f, 0.4f));

            // El chistido antes de llegar
            yield return Until(() => P.transform.position.x > 6.8f || !refs.hallZone.PlayerInside);
            if (refs.hallZone.PlayerInside)
            {
                GameAudio.PlayAt(SynthSounds.Get("chistido"), P.transform.position + new Vector3(-2f, 1.5f, 0.6f), SoundCategory.Sustos, 1f, 2f);
                P.AddShake(0.15f);
                yield return Wait(1.2f);
                yield return Think("La puta madre...");
                yield return Think("¿Qué hago? ¿Me voy con mi mamá, o me vuelvo a mi pieza, prendo la linterna y cierro?");
                GameAudio.PlayAt(SynthSounds.Get("voz_hombre_extrana"), P.transform.position + new Vector3(-1.5f, 1.6f, 0.5f), SoundCategory.Voces, 0.8f, 2f);
                yield return Wait(Subtitles.Say("¿?", "No te recomiendo entrar ahí.") + 0.3f);
            }
            // La música sube y la cámara se pone inquieta hasta que el jugador decide
            var tension = new GameObject("Tension_Pasillo");
            var tensionSrc = GameAudio.Loop(tension, SynthSounds.Get("tension"), SoundCategory.Musica, 0.05f, 0f);
            var heart = new GameObject("Latido_Pasillo");
            var heartSrc = GameAudio.Loop(heart, SynthSounds.Get("latido"), SoundCategory.Sustos, 0.1f, 0f);
            float decideT = 0f;
            canDecideHallway = true;
            requireDoorClosed = true;
            P.CanGetUp = true;
            Objective.Set("Elegí: tocá la puerta de mamá (E)...\no volvé a tu pieza, cerrá la puerta y acostate.");
            while (!knockedMom && !P.IsLying)
            {
                decideT += Time.deltaTime;
                float k = Mathf.Clamp01(decideT / 45f);
                tensionSrc.baseVolume = Mathf.Lerp(0.05f, 0.9f, k);
                heartSrc.baseVolume = Mathf.Lerp(0.1f, 0.8f, k);
                tensionSrc.Apply(); heartSrc.Apply();
                heart.GetComponent<AudioSource>().pitch = Mathf.Lerp(0.9f, 1.7f, k);
                P.AddShake(Mathf.Lerp(0.004f, 0.03f, k));
                yield return null;
            }
            P.CanGetUp = false;
            Destroy(tension);
            Destroy(heart);
            Objective.Clear();
            P.walkSpeed = baseWalk;
            requireDoorClosed = false;
            refs.momDoorKnock.Clear();
            refs.momDoor.locked = false;
            if (knockedMom)
            {
                endingStarted = true;
                S.eligioMama = true;
                SaveSystem.Save(GameState.CurrentSlot, S);
                yield return GoodEnding();
                yield break;
            }
            refs.sleep.targetBlur = 0.4f;
            yield return Think("¿Quién carajo dijo eso? Bueno, ya fue, se terminó. La puerta está cerrada.");
            yield return Calm(10f);
            yield return FadeOutToNext();
        }

        // =====================================================================
        // 05:15 · Calma falsa y screamer
        // =====================================================================

        IEnumerator CalmaFalsa()
        {
            refs.weather.Calm(25f);
            refs.sleep.targetBlur = 0.35f;
            // El screamer sale en un momento al azar, entre 2 y 3 minutos después de que empieza la calma
            float screamerAt = Time.time + UnityEngine.Random.Range(120f, 180f);
            yield return Wait(6f);
            yield return Think("Ya casi no llueve.");
            yield return Calm(45f);
            yield return Think("Ya debe estar por amanecer. ¿Qué hora es?");
            // Agarra el celular para ver la hora
            if (P.IsLying && Phone.HasPhone)
            {
                Phone.ShowBriefly(true);
                yield return Wait(3.5f);
                Phone.ShowBriefly(false);
            }
            yield return Calm(Mathf.Max(0f, screamerAt - Time.time - 16f));
            if (P.IsLying) Objective.Set("Quedate acostado e intentá dormir.");
            while (Time.time < screamerAt) yield return null;
            Objective.Clear();

            // Screamer, sin aviso
            bool fixedRituals = refs.mirrorSpot.IsFilled && refs.chairSpot.IsFilled;
            S.espejoTapado = refs.mirrorSpot.IsFilled;
            S.sillaConCosas = refs.chairSpot.IsFilled;
            endingStarted = true;
            PauseMenu.Blocked = true;
            P.InputLocked = true;
            yield return Screamer();
            ScreenFader.Instance.SetAlpha(1f);
            Subtitles.Clear();
            yield return Wait(2.5f);
            if (fixedRituals) yield return AlternativeEnding();
            else yield return BadEnding();
        }

        IEnumerator Screamer(float hold = 0.9f)
        {
            var w = refs.mujer.transform;
            var cam = P.playerCamera.transform;
            refs.mujer.SetActive(true);
            Vector3 fwd = cam.forward;
            w.position = cam.position + fwd * 0.75f - Vector3.up * 2.05f;
            w.rotation = Quaternion.LookRotation(new Vector3(-fwd.x, 0, -fwd.z));
            var flash = new GameObject("Luz_Screamer").AddComponent<Light>();
            flash.type = LightType.Point;
            flash.transform.position = cam.position + Vector3.up * 0.2f;
            flash.intensity = 3f;
            flash.range = 3f;
            flash.color = new Color(0.9f, 0.95f, 1f);
            Scare("screamer", 1.3f);
            for (float t = 0; t < hold; t += Time.deltaTime)
            {
                P.AddShake(0.5f);
                w.position += -w.forward * 0f + (cam.position - (w.position + Vector3.up * 2.05f)) * Time.deltaTime * 2f;
                yield return null;
            }
            Destroy(flash.gameObject);
            refs.mujer.SetActive(false);
            ScreenFader.Instance.SetAlpha(1f);
        }

        // =====================================================================
        // Finales
        // =====================================================================

        IEnumerator GoodEnding()
        {
            PauseMenu.Blocked = true;
            P.InputLocked = true;
            Sfx("golpes_puerta", refs.momDoor.transform.position + Vector3.up, 0.15f);
            yield return Wait(1.5f);
            Phone.ForceLower();
            refs.momDoor.Scripted = true;
            var m = refs.mariana;
            m.Show(true);
            m.Place(new Vector3(9.35f, 3f, 3.1f), 0f);
            Candle.Give(m.transform, new Vector3(0.2f, 1.12f, 0.36f)); // sigue cortada la luz
            StartCoroutine(OpenAfter(refs.momDoor, 0.7f));
            yield return P.GuideTo(new Vector3(9.4f, 3f, 4.75f), m.transform.position + Vector3.up * 1.5f, 1.2f);
            yield return Wait(0.8f);
            yield return Say(m, "¿Lu?");
            yield return LuisSays("Ma... ¿me puedo quedar con vos?");
            yield return Say(m, "Obvio, hijito. Vení.");
            refs.sleep.targetBlur = 0f;
            refs.weather.Calm(6f);
            yield return ScreenFader.Instance.FadeTo(1f, 3f);
            yield return Wait(1.5f);
            yield return Wait(Subtitles.Say("Mariana", "Ya está, Lu. Ya pasó. Dormí tranquilo.") + 0.5f);
            yield return Wait(Subtitles.Think("Por fin.") + 1f);
            yield return EndCards("Final: con mamá", "Luis se durmió. La noche terminó ahí, en paz.");
        }

        IEnumerator AlternativeEnding()
        {
            yield return Wait(Subtitles.Think("Uy, qué cagazo. Mansa pesadilla.") + 0.2f);
            yield return Wait(Subtitles.Think("Bueno, igual ya se está por hacer de día, así que mejor sigo durmiendo antes de que me tenga que ir al colegio.") + 1f);
            var fader = ScreenFader.Instance;
            yield return fader.TimeCard("07:40", "A la mañana", 2.2f);
            fader.SetAlpha(1f);

            // La mañana: no hay paquete, la silla vacía, no hay pis, tiene las medias puestas
            refs.weather.SetStorm(false, true);
            refs.weather.Calm(0.1f);
            LightSwitch.SetHousePower(true);
            refs.morningSun.enabled = true;
            refs.sleep.SetBlurInstant(0f);
            refs.package.SetActive(false);
            refs.peePuddle.SetActive(false);
            refs.socksOnFloor.SetActive(false);
            refs.glassShards.SetActive(false);
            refs.clothes.gameObject.SetActive(false);
            refs.chairSpot.Placed = null;
            refs.curtain.SetClosed(false);
            refs.windowHangingFigure.SetActive(false);
            refs.windowBranch.SetActive(true);
            refs.frontDoor.lockedThought = "Todavía no es hora de salir para el colegio.";
            refs.luisRoomSwitch.usable = true;
            refs.momDoor.SetAngleInstant(-95f);
            refs.momDoor.locked = false;
            refs.gordito.Show(false);
            // Luz de día nublado en toda la casa (la escena se vuelve a cargar al salir al menú)
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.58f);
            RenderSettings.fog = false;
            P.playerCamera.clearFlags = CameraClearFlags.SolidColor; // de día no va el cielo de noche
            P.playerCamera.backgroundColor = new Color(0.62f, 0.68f, 0.75f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) // también las del otro piso, que pueden estar apagadas
                if (l.name.StartsWith("Relleno_")) { l.color = new Color(1f, 0.95f, 0.87f); l.intensity *= 1.8f; }
            refs.clock.JumpTo(7, 40);
            P.InputLocked = false;
            PauseMenu.Blocked = false;
            P.CanGetUp = true;
            yield return fader.FadeTo(0f, 2f);
            yield return Wait(1.5f);
            yield return Think("Ya es de día.");
            yield return Think("¿La silla...? ¿Y la ropa?");
            if (S.seSacoMedias) yield return Think("Tengo puestas las medias. ¿No me las había sacado?");
            yield return Think("Y el pis del Gordito... no hay nada. Qué raro... Mi mamá, seguro.");

            var m = refs.mariana;
            m.Show(true);
            m.Place(refs.sinkStand.position, 180f);
            yield return UntilHint(() => refs.kitchenZone.PlayerInside, "Bajá a la cocina.", 25f, 45f, To(refs.sinkHook));
            m.Face(P.transform.position);
            Talking(true);
            StartCoroutine(P.TurnToward(m.transform.position + Vector3.up * 1.5f, 0.8f));
            yield return Say(m, "Buen día, Lu. ¿Pudiste dormir?");
            yield return LuisSays("Más o menos. Ma, che, ¿viste al Gordito? Anoche se hizo pis en mi pieza.");
            yield return Say(m, "¿Gordito?");
            yield return LuisSays("El Gordito. El gato.");
            yield return Say(m, "¿Qué gato, Lu?");
            yield return Wait(2f);
            yield return Say(m, "Desayuná, que se te hace tarde. Tengo que hacer un llamado.");

            // Mamá se va al comedor y habla por teléfono, de espaldas. Luis la escucha.
            var momPhone = refs.momPhoneHook.transform.parent;
            refs.momPhoneHook.Clear();
            var tableParent = momPhone.parent;
            momPhone.gameObject.SetActive(true);
            momPhone.SetParent(m.transform, false);
            momPhone.localPosition = new Vector3(0.135f, 1.53f, 0.03f);
            momPhone.localRotation = Quaternion.LookRotation(new Vector3(0, 1f, -0.25f), Vector3.right);
            Talking(false);
            yield return m.GoTo(new Vector3(8.9f, 0, 3.0f));
            m.Face(new Vector3(20f, 0, 3.0f));
            yield return UntilHint(() => P.transform.position.x > 5.1f && P.transform.position.z < 5.2f, "Mamá se fue al comedor. Andá con ella.", 15f, 30f, To(m));
            Objective.Clear();
            yield return Wait(0.5f);
            string[] call =
            {
                "Hola. Sí, soy yo. ...No, escuchame un segundo.",
                "Anoche otra vez. Estuvo toda la noche despierto.",
                "Me habló de un guardia, de un paquete. De un gato. Nosotros nunca tuvimos gato.",
                "Sí, la está tomando. Pero la doctora dice que hay que ajustar la dosis.",
                "Desde lo de tu papá que está así... y vos no aparecés.",
                "No te estoy pidiendo nada para mí. Es tu hijo.",
                "...",
                "Está bien. Chau.",
            };
            foreach (var line in call) yield return Say(m, line);
            GameAudio.PlayAt(SynthSounds.Get("balbuceo"), m.transform.position + Vector3.up * 1.5f, SoundCategory.Voces, 0.6f, 2f, 0.8f);
            yield return Wait(Subtitles.Say("Mariana", "<i>(llora)</i>", 4f) + 1f);

            // Deja el celular en la mesa, prendido, y se va
            Vector3 table = new Vector3(7.87f, 0.761f, 2.5f); // sobre el borde de la mesa, entre las dos sillas
            m.Face(table);
            yield return Wait(0.5f);
            momPhone.SetParent(tableParent, true);
            momPhone.SetPositionAndRotation(table, Quaternion.Euler(0, 90, 0));
            var chat = MomPhoneChat.Create(table, Vector3.left);
            yield return Wait(0.8f);
            StartCoroutine(MomLeaves(m));
            yield return Wait(2.5f);
            yield return Think("Dejó el celular prendido.");
            yield return UntilHint(() => Vector3.Distance(Flat(P.transform.position), Flat(table)) < 1.25f, "Acercate al celular de mamá, en la mesa del comedor.", 20f, 40f, To(table));
            Objective.Clear();

            // Luis no lo agarra: se inclina y lee unos segundos
            PauseMenu.Blocked = true;
            P.InputLocked = true;
            Phone.ForceLower();
            P.enabled = false;
            var eye = P.playerCamera.transform;
            Vector3 fromPos = eye.position, toPos = table + new Vector3(0.03f, 0.125f, 0);
            Quaternion fromRot = eye.rotation, toRot = Quaternion.LookRotation(table - toPos, Vector3.left);
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 2.2f);
                eye.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
                yield return null;
            }
            eye.SetPositionAndRotation(toPos, toRot);
            yield return Wait(5f);
            chat.Typing(true);
            yield return Wait(3f);
            chat.Typing(false); // empezó a contestar y se arrepintió
            yield return Wait(2.5f);
            yield return fader.FadeTo(1f, 2.5f);
            yield return EndCards("Final alternativo", "");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        IEnumerator MomLeaves(Npc m)
        {
            yield return m.GoTo(new Vector3(9.3f, 3f, 3.35f));
            refs.momDoor.SetOpen(false);
            yield return m.GoTo(new Vector3(8.4f, 3f, 2.7f));
        }

        /// <summary>Salta directo a la mañana del final alternativo (para probarla).</summary>
        public void JumpToMorning()
        {
            phaseToken++;
            StopAllCoroutines();
            Subtitles.Clear();
            Objective.Clear();
            Setup(Checkpoint.CalmaFalsa);
            endingStarted = true;
            StartCoroutine(AlternativeEnding());
        }

        IEnumerator BadEnding()
        {
            // Se despierta sin poder moverse, con la mujer todavía ahí
            var fader = ScreenFader.Instance;
            refs.sleep.SetBlurInstant(0.5f);
            var w = refs.mujer.transform;
            var head = refs.bed.headPoint;
            Vector3 foot = refs.bed.transform.position + refs.bed.transform.forward * 1.6f;
            refs.mujer.SetActive(true);
            w.position = foot;
            w.rotation = Quaternion.LookRotation(new Vector3(head.position.x - foot.x, 0, head.position.z - foot.z));
            var breath = GameAudio.Play2D(SynthSounds.Get("respiracion"), SoundCategory.Efectos, 0.8f);
            P.InputLocked = true;
            yield return fader.FadeTo(0f, 1.5f);
            Scare("latido", 1f);
            yield return Wait(Subtitles.Think("No me puedo mover.") + 0.3f);
            yield return Wait(Subtitles.Think("No me puedo mover. No me puedo mover.") + 0.3f);
            Vector3 start = w.position;
            Vector3 end = head.position + (foot - head.position).normalized * 0.75f;
            end.y = start.y;
            for (float t = 0; t < 7f; t += Time.deltaTime)
            {
                w.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, t / 7f));
                if (UnityEngine.Random.value < 0.01f) Scare("latido", 0.9f);
                yield return null;
            }
            yield return Wait(1.2f);
            Scare("screamer", 1.4f);
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                P.AddShake(0.6f);
                w.position = Vector3.Lerp(w.position, head.position + (foot - head.position).normalized * 0.35f - Vector3.up * 1.9f, Time.deltaTime * 6f);
                yield return null;
            }
            fader.SetAlpha(1f);
            refs.mujer.SetActive(false);
            if (breath != null) breath.Stop();
            yield return Wait(3f);
            yield return EndCards("Final: parálisis del sueño", "");
        }

        IEnumerator EndCards(string title, string sub)
        {
            PauseMenu.Blocked = true;
            Debug.Log("[Final] " + title);
            var fader = ScreenFader.Instance;
            if (fader.Alpha < 0.99f) yield return fader.FadeTo(1f, 2f);
            Subtitles.Clear();
            fader.SetCard("Fin", title + (string.IsNullOrEmpty(sub) ? "" : "\n" + sub));
            yield return Wait(5f);
            fader.SetCredits(Credits.Text);
            yield return Wait(9f);
            fader.SetCard("", "");
            PauseMenu.Blocked = false;
            GameState.Current = null;
            PauseMenu.LockCursor(false);
            SceneManager.LoadScene("MenuPrincipal");
        }

    }
}
