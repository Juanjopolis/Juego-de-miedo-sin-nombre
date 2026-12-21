using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Personaje en bloques grises (Mariana, Gordito, el guardia...). Camina por las puertas y la escalera
    /// (HouseMap), mira hacia algo y "habla" con un murmullo 3D mientras salen los subtítulos.
    /// </summary>
    public class Npc : MonoBehaviour
    {
        public string displayName = "Mariana";
        public string voiceClip = "voz_mujer";
        public float walkSpeed = 1.2f;
        [Tooltip("Los pasos suenan y el cuerpo se balancea al caminar.")]
        public bool footsteps = true;

        AudioSource voice;
        Transform body;         // todo lo que se ve: se balancea al caminar sin mover al personaje
        Collider[] solids;
        int walkToken;          // cambia cada vez que se le pide otra cosa, para cortar la caminata vieja
        float faceYaw = float.NaN;
        float gait, gaitAmount, stepTimer;
        bool walking, lying;
        float pushed;           // cuánto hace que Luis quiere pasar por donde está parado
        static PlayerController player;

        void Awake()
        {
            body = new GameObject("Cuerpo_Visible").transform;
            body.SetParent(transform, false);
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i) != body) transform.GetChild(i).SetParent(body, false);
            solids = GetComponentsInChildren<Collider>(true);

            var v = new GameObject("Voz");
            v.transform.SetParent(transform, false);
            v.transform.localPosition = Vector3.up * 1.5f;
            voice = v.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.minDistance = 1.5f;
            voice.maxDistance = 20f;
            voice.dopplerLevel = 0f;
            var cat = v.AddComponent<CategorizedSource>();
            cat.category = SoundCategory.Voces;
            cat.baseVolume = 0.8f;
        }

        public bool IsWalking => walking;
        public bool IsLying => lying;
        bool Near(Vector3 p) => (transform.position - p).sqrMagnitude < 0.09f;
        /// <summary>¿Llegó? (si en el medio la historia la puso en otro lado, no).</summary>
        public bool ArrivedAt(Vector3 p) => !lying && Near(p);

        RigAnimador rig;
        /// <summary>Qué hace con el cuerpo cuando no camina (lavar, hablar, sentarse...).</summary>
        public void SetPose(RigAnimador.Pose p)
        {
            if (rig == null) rig = GetComponentInChildren<RigAnimador>(true);
            if (rig != null) rig.pose = p;
        }
        RigAnimador.Pose Pose { get { if (rig == null) rig = GetComponentInChildren<RigAnimador>(true); return rig != null ? rig.pose : RigAnimador.Pose.Quieta; } }

        public void Show(bool visible)
        {
            if (!visible) StopWalking();
            gameObject.SetActive(visible);
        }

        public void StopWalking()
        {
            walkToken++;
            walking = false;
            faceYaw = float.NaN;
        }

        public void Place(Vector3 position, float yaw)
        {
            StopWalking();
            lying = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            transform.localScale = Vector3.one;
            SetSolid(true);
        }

        /// <summary>Acostada (para mamá durmiendo).</summary>
        public void PlaceLying(Vector3 position, float yaw)
        {
            StopWalking();
            lying = true;
            transform.SetPositionAndRotation(position, Quaternion.Euler(-90, yaw, 0));
            SetSolid(true);
        }

        /// <summary>Va hasta un lugar como una persona: por las puertas (las abre) y la escalera.</summary>
        public IEnumerator GoTo(Vector3 target, float speed = -1f)
        {
            var route = HouseMap.Route(transform.position, target);
            walkToken++;
            int token = walkToken;
            foreach (var p in route)
            {
                yield return Walk(p, speed, token);
                if (token != walkToken) yield break;
            }
            walking = false;
        }

        /// <summary>Camina en línea recta (para trayectos cortos donde no hay nada en el medio).</summary>
        public IEnumerator WalkTo(Vector3 target, float speed = -1f)
        {
            walkToken++;
            int token = walkToken;
            yield return Walk(target, speed, token);
            if (token == walkToken) walking = false;
        }

        IEnumerator Walk(Vector3 target, float speed, int token)
        {
            float s = speed > 0 ? speed : walkSpeed;
            lying = false;
            faceYaw = float.NaN;
            float waited = 0f;
            while (token == walkToken && (transform.position - target).sqrMagnitude > 0.0025f)
            {
                walking = true;
                Vector3 dir = target - transform.position;
                Vector3 flat = new Vector3(dir.x, 0, dir.z);
                if (flat.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 7f);

                // Una puerta cerrada adelante: la abre y espera
                var door = footsteps ? DoorAhead(flat) : null;
                if (door != null && !door.IsMoving && door.OpenAmount < 0.5f)
                {
                    door.SetOpen(true);
                    walking = false;
                    yield return new WaitForSeconds(0.7f);
                    continue;
                }
                // Luis en el medio: le da un momento para correrse y después pasa igual
                if (player == null) player = FindAnyObjectByType<PlayerController>();
                Vector3 toP = player != null ? player.transform.position - transform.position : Vector3.one * 99f;
                bool near = toP.magnitude < 0.95f;
                SetSolid(!near);
                if (near && toP.magnitude < 0.65f && waited < 1.5f && Vector3.Dot(new Vector3(toP.x, 0, toP.z).normalized, flat.normalized) > 0.5f)
                {
                    waited += Time.deltaTime;
                    walking = false;
                    yield return null;
                    continue;
                }
                transform.position = Vector3.MoveTowards(transform.position, target, s * Time.deltaTime);
                yield return null;
            }
            if (token == walkToken) SetSolid(true);
        }

        Door DoorAhead(Vector3 flat)
        {
            if (flat.sqrMagnitude < 0.0001f) return null;
            Vector3 p = transform.position + Vector3.up * 1f + flat.normalized * 0.45f;
            foreach (var c in Physics.OverlapSphere(p, 0.25f, ~0, QueryTriggerInteraction.Collide))
            {
                var d = c.GetComponentInParent<Door>();
                if (d != null) return d;
            }
            return null;
        }

        void SetSolid(bool solid)
        {
            foreach (var c in solids) if (c != null && c.isTrigger == solid) c.isTrigger = !solid;
        }

        void Update()
        {
            if (!float.IsNaN(faceYaw) && !lying && !walking)
            {
                float y = Mathf.MoveTowardsAngle(transform.eulerAngles.y, faceYaw, Time.deltaTime * 260f);
                transform.rotation = Quaternion.Euler(0, y, 0);
                if (Mathf.Abs(Mathf.DeltaAngle(y, faceYaw)) < 0.5f) faceYaw = float.NaN;
            }
            if (!walking && !lying) LetPass();
            // Balanceo al caminar y respiración quieto
            gaitAmount = Mathf.MoveTowards(gaitAmount, walking ? 1f : 0f, Time.deltaTime * 4f);
            gait += Time.deltaTime * walkSpeed * 5.2f;
            float breath = Mathf.Sin(Time.time * 1.7f) * (1f - gaitAmount);
            body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(gait)) * 0.022f * gaitAmount, 0);
            body.localRotation = Quaternion.Euler(1.5f * gaitAmount + breath * 0.25f, 0, Mathf.Sin(gait) * 1.6f * gaitAmount);
            body.localScale = new Vector3(1f, 1f + breath * 0.004f, 1f);
            if (walking && footsteps)
            {
                stepTimer -= Time.deltaTime * walkSpeed;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.62f;
                    bool wood = transform.position.y > 0.2f;
                    GameAudio.PlayAt(SynthSounds.Get(wood ? "paso_madera" : "paso"), transform.position, SoundCategory.Efectos, 0.22f, 1f, Random.Range(0.85f, 0.98f));
                }
            }
        }

        /// <summary>Parado en un lugar angosto no puede encerrar a Luis: si él insiste en pasar, lo deja.</summary>
        void LetPass()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            Vector3 to = player.transform.position - transform.position;
            to.y = 0;
            float d = to.magnitude;
            if (d > 0.8f)
            {
                if (pushed > 0f) SetSolid(true);
                pushed = 0f;
                return;
            }
            if (pushed >= 0.5f) { SetSolid(false); return; } // ya lo está dejando pasar
            if (player.IsPushing) pushed += Time.deltaTime;
            if (pushed >= 0.5f) SetSolid(false);
        }

        /// <summary>Se da vuelta para mirar un punto (de a poco, o de golpe si recién aparece).</summary>
        public void Face(Vector3 point, bool instant = false)
        {
            Vector3 d = point - transform.position;
            d.y = 0;
            if (d.sqrMagnitude < 0.0001f) return;
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            if (instant) { faceYaw = float.NaN; transform.rotation = Quaternion.Euler(0, yaw, 0); }
            else faceYaw = yaw;
        }

        /// <summary>Habla: subtítulo + murmullo desde su boca. Devuelve cuánto falta para que termine.</summary>
        public float Say(string line, float duration = -1f)
        {
            if (string.IsNullOrEmpty(displayName)) return 0f;
            float own = duration > 0 ? duration : Subtitles.DurationFor(line);
            float d = Subtitles.Say(displayName, line, duration);
            bool silence = line.Trim('.', ' ').Length == 0;
            if (!string.IsNullOrEmpty(voiceClip) && gameObject.activeInHierarchy && !silence) StartCoroutine(Voice(d - own, own));
            if (gameObject.activeInHierarchy && !silence) StartCoroutine(Gesticula(d - own, own));
            return d;
        }

        IEnumerator Gesticula(float delay, float seconds)
        {
            if (delay > 0.02f) yield return new WaitForSeconds(delay);
            if (Pose != RigAnimador.Pose.Quieta || walking) yield break; // lavando o caminando no se pone a gesticular
            SetPose(RigAnimador.Pose.Hablar);
            yield return new WaitForSeconds(seconds);
            if (Pose == RigAnimador.Pose.Hablar) SetPose(RigAnimador.Pose.Quieta);
        }

        IEnumerator Voice(float delay, float seconds)
        {
            if (delay > 0.02f) yield return new WaitForSeconds(delay);
            voice.clip = SynthSounds.Get(voiceClip);
            voice.time = Random.Range(0f, Mathf.Max(0f, voice.clip.length - seconds - 0.1f));
            voice.Play();
            var mine = voice.clip;
            yield return new WaitForSeconds(Mathf.Max(0.3f, seconds - 0.5f));
            if (voice.clip == mine) voice.Stop();
        }
    }
}
