using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Sonido del frente, sintetizado al arrancar: ningún archivo externo. Provisional.
    /// Disparos en 3D, pasos, impactos y viento de fondo. Todo estampido corresponde a algo que pasa en la batalla: en el menú y en el
    /// despliegue solo hay viento y pájaros.
    /// </summary>
    public sealed class BattleAudio : MonoBehaviour
    {
        private const int Voices = 32;

        /// <summary>Grupo de volumen de un sonido. Raw: ya viene con el suyo aplicado (pájaros).</summary>
        private enum Bus { Weapons, Actions, Vehicles, Interface, Raw }

        private static float Level(Bus bus)
        {
            if (bus == Bus.Raw) return 1f;
            if (bus == Bus.Interface) return Prefs.Interface;
            return Prefs.Effects * (bus == Bus.Weapons ? Prefs.Weapons : bus == Bus.Vehicles ? Prefs.Vehicles : Prefs.Actions);
        }

        /// <summary>Prioridad de la voz que suena: un paso nunca corta un disparo cercano ni una explosión.</summary>
        private readonly int[] rank = new int[Voices];
        private readonly float[] since = new float[Voices];
        private AudioLowPassFilter[] muffle;
        private AudioSource shots;
        private AudioSource water;
        private AudioClip[] soil, stone, floor;
        private AudioClip[] onWall, onSoil, onWood;
        private float[] strides = new float[0];
        private float nextNearStep;
        private float lastShotHeard = -100f;
        /// <summary>Quien escucha está bajo techo (se mira cuatro veces por segundo).</summary>
        private bool indoors;
        private float nextRoomCheck;

        private GameSession session;
        private CameraRig rig;
        private AudioSource[] pool;
        private AudioSource own;
        private AudioSource wind;
        private AudioSource hills;
        private int next;
        private AudioClip rifle;
        private AudioClip heavy;
        private AudioClip smg;
        private AudioClip carbine;
        // F03-037: grabaciones CC0 de fusil (Mosin Nagant) y subfusil (Carl Gustav M45), cerca y lejos, dos tomas.
        // Si falta alguna, suena la síntesis de siempre.
        private AudioClip[] rifleNear;
        private AudioClip[] rifleFar;
        private AudioClip[] smgNear;
        private AudioClip[] smgFar;
        // F03-038: mosquetón y carabinas (Springfield 1917), fusiles ametralladores (AK-47 tiro a tiro) y pistola (1911).
        private AudioClip[] carbineNear;
        private AudioClip[] carbineFar;
        private AudioClip[] lmgNear;
        private AudioClip[] lmgFar;
        private AudioClip[] pistolNear;
        private AudioClip[] pistolFar;
        /// <summary>Más cerca de esto, un disparo ajeno usa la toma cercana; más lejos, la de media distancia.</summary>
        private const float NearShot = 30f;
        private AudioClip pistolShot;
        private AudioClip holster;
        private AudioClip wrap;
        private AudioClip bolt;
        private AudioClip confirm;
        private AudioClip pain;
        /// <summary>Quejidos al recibir un tiro y gritos al caer, grabados; null: solo el golpe.</summary>
        private AudioClip[] moans, falls, metal;
        private float nextCry;
        private const float CryGap = 0.3f, CryRange = 70f;
        private bool recordedEngine;
        private AudioClip signal;
        private AudioClip snap;
        private AudioClip echo;
        private AudioClip blast;
        private AudioClip pin;
        private AudioClip woodHit;
        // Herramientas y faenas: martillo, saco que cae, cartuchos al repartir, tapa de caja y hierro del trípode.
        private AudioClip hammer, sack, rounds, lid, iron;
        private int workBeat;
        private AudioClip woodCrack;
        private AudioClip officerWhistle, ringing, inhale, swing;
        private bool shocked, holding;
        private AudioClip woodCollapse;
        private AudioClip woodDrag;
        private AudioClip zb;
        private AudioClip door;
        private AudioClip engineLoop;
        /// <summary>Un motor por camión (F03-023), creado al empezar la batalla.</summary>
        private AudioSource[] engines;
        private BattlefieldView view;
        private AudioClip chirp;
        private AudioClip chirp2;
        private float nextChirp;
        private readonly System.Collections.Generic.List<Later> later = new System.Collections.Generic.List<Later>();
        private float stride;

        /// <summary>Sonido que llega más tarde: el cerrojo tras el disparo o el eco en las lomas.</summary>
        private struct Later
        {
            public AudioClip Clip;
            public Vector3 At;
            public float When;
            public float Volume;
            public bool Own;
            public Bus Bus;
            /// <summary>Eco de las lomas: fuente propia, para cambiar de tono sin tocar los sonidos del jugador.</summary>
            public bool Hills;
            // F03-039: mecánica de un soldado. Suena en el tick de la animación, en su posición de ese momento,
            // y se descarta si muere, si cambia la batalla o si su recarga ya no es la que se programó.
            public bool Tracked;
            public Simulation Sim;
            public int Soldier;
            public float Tick;
            /// <summary>Recarga a la que pertenece (su ReloadUntil); 0 si no es de una recarga.</summary>
            public int ReloadEnd;
        }

        // F03-039: cerrojo y recarga grabados (CC0). Cada corte lleva su pico en milisegundos desde el inicio.
        private AudioClip boltOpen, boltClose, clipIn1, clipIn2, magOut, magIn, charge;
        // F03-040: escopeta de corredera (Winchester Model 12) y carabina de palanca (Winchester 1894), CC0.
        private AudioClip[] shotgunNear, shotgunFar, leverNear, leverFar;
        private AudioClip shellIn;
        /// <summary>Mezcla: más allá, la batalla lejana suena más baja y no más de FarVoices disparos cada FarWindow segundos.</summary>
        private const float FarShot = 80f;
        private const int FarVoices = 3;
        private const float FarWindow = 0.12f;
        private float farWindowStart;
        private int farInWindow;
        /// <summary>Más allá, la mecánica de un bot no se programa: no se oiría y ocuparía voces de disparo.</summary>
        private const float MechanicsRange = 40f;
        private float nextRumble;
        // Lanzallamas, fuego en el suelo y mortero, sintetizados como el resto.
        private AudioClip flameLoop, fireLoop, mortarShot, whistle, shellBlast;
        private AudioSource jetVoice, fireVoice;
        private float jetUntil;
        /// <summary>
        /// El eco es una sola grabación y suena sin posición: uno por disparo (unos cinco por segundo) se oía como un
        /// golpe repetido que tapaba los disparos. Ahora hay como mucho uno cada EchoGap segundos y cambia de tono.
        /// </summary>
        private const float EchoGap = 2.5f;
        private float nextEcho;
        /// <summary>Escribe en la consola qué ha sonado cada 10 s (menú Frente 1936 > Sonido del editor).</summary>
        public static bool Trace;
        public const string TraceKey = "sonido.registro";
        private readonly System.Collections.Generic.SortedDictionary<string, int> heardClips = new System.Collections.Generic.SortedDictionary<string, int>();
        private float nextTrace;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            rifle = Synth.Noise("Fusil", 0.6f, 12f, 0.22f, 70f, 1);
            carbine = Synth.Noise("Mosquetón", 0.4f, 17f, 0.26f, 85f, 11);
            wrap = Synth.Noise("Venda", 0.35f, 7f, 0.5f, 140f, 12);
            heavy = Synth.Noise("Fusil ametrallador DP", 0.23f, 25f, 0.34f, 82f, 2);
            // Pistola: disparo más seco y corto que el fusil; cambio de arma: roce y clic cortos.
            pistolShot = Synth.Noise("Pistola", 0.16f, 34f, 0.4f, 150f, 41);
            holster = Synth.Noise("Cambio de arma", 0.07f, 70f, 0.6f, 600f, 42);
            smg = Synth.Noise("Subfusil", 0.2f, 26f, 0.32f, 120f, 3);
            rifleNear = Recorded("RifleNear");
            rifleFar = Recorded("RifleFar");
            smgNear = Recorded("SmgNear");
            smgFar = Recorded("SmgFar");
            carbineNear = Recorded("CarbineNear");
            carbineFar = Recorded("CarbineFar");
            lmgNear = Recorded("LmgNear");
            lmgFar = Recorded("LmgFar");
            pistolNear = Recorded("PistolNear");
            pistolFar = Recorded("PistolFar");
            boltOpen = Resources.Load<AudioClip>("Audio/Weapons/RifleBoltOpen");
            boltClose = Resources.Load<AudioClip>("Audio/Weapons/RifleBoltClose");
            clipIn1 = Resources.Load<AudioClip>("Audio/Weapons/RifleClip1");
            clipIn2 = Resources.Load<AudioClip>("Audio/Weapons/RifleClip2");
            magOut = Resources.Load<AudioClip>("Audio/Weapons/SmgMagOut");
            magIn = Resources.Load<AudioClip>("Audio/Weapons/SmgMagIn");
            charge = Resources.Load<AudioClip>("Audio/Weapons/SmgCharge");
            shotgunNear = Recorded("ShotgunNear");
            shotgunFar = Recorded("ShotgunFar");
            leverNear = Recorded("LeverNear");
            leverFar = Recorded("LeverFar");
            shellIn = Resources.Load<AudioClip>("Audio/Weapons/ShellIn");
            bolt = Synth.Noise("Cerrojo", 0.09f, 60f, 0.7f, 900f, 4);
            // Pasos según lo que se pisa: tierra sorda, piedra seca y suelo de casa, dos tomas de cada uno.
            soil = new[] { Synth.Noise("Paso en tierra", 0.1f, 45f, 0.07f, 60f, 5), Synth.Noise("Paso en tierra 2", 0.11f, 40f, 0.09f, 54f, 65) };
            stone = new[] { Synth.Noise("Paso en piedra", 0.09f, 58f, 0.3f, 98f, 66), Synth.Noise("Paso en piedra 2", 0.09f, 62f, 0.26f, 108f, 67) };
            // Grabaciones CC0 de pasos; dentro de casa, la de piedra. Si falta alguna, queda la síntesis.
            soil = Takes("Pasos/Tierra", 6) ?? soil;
            AudioClip[] recordedStone = Takes("Pasos/Piedra", 6);
            stone = recordedStone ?? stone;
            onWall = Takes("Impactos/Muro", 4);
            onSoil = Takes("Impactos/Suelo", 4);
            onWood = Takes("Impactos/Madera", 4);
            floor = new[] { Synth.Noise("Paso en casa", 0.13f, 34f, 0.14f, 122f, 68), Synth.Noise("Paso en casa 2", 0.13f, 36f, 0.12f, 134f, 69) };
            floor = recordedStone ?? floor;
            pain = Synth.Noise("Impacto", 0.2f, 24f, 0.06f, 55f, 6);
            snap = Synth.Noise("Chasquido", 0.05f, 90f, 0.9f, 2500f, 7);
            echo = Synth.Noise("Eco", 1.4f, 3.2f, 0.03f, 40f, 9);
            // Explosión: golpe muy grave con ruido que decae despacio. Espoleta: tintineo metálico seco.
            blast = Synth.Noise("Explosión", 1.6f, 3.2f, 0.18f, 48f, 13);
            blast = Resources.Load<AudioClip>("Audio/Impactos/Explosion") ?? blast;
            pin = Synth.Noise("Espoleta", 0.12f, 38f, 0.8f, 1800f, 14);
            // Barricada: golpe seco de madera, crujidos cortos, derrumbe grave con ruido y arrastre.
            woodHit = Synth.Noise("Golpe de madera", 0.2f, 28f, 0.3f, 140f, 21);
            hammer = Synth.Noise("Martillazo", 0.15f, 34f, 0.55f, 430f, 71);
            officerWhistle = Synth.Tone("Silbato", 0.95f, 2350f, 2500f, 0.4f);
            ringing = Synth.Tone("Pitido de oídos", 2.6f, 3100f, 3050f, 0.12f);
            inhale = Synth.Noise("Aire", 0.4f, 6f, 0.25f, 300f, 76);
            swing = Synth.Noise("Golpe al aire", 0.18f, 16f, 0.2f, 180f, 77);
            sack = Synth.Noise("Saco terrero", 0.22f, 19f, 0.06f, 62f, 72);
            rounds = Synth.Noise("Cartuchos", 0.05f, 75f, 0.85f, 2100f, 73);
            lid = Synth.Noise("Tapa de caja", 0.13f, 32f, 0.32f, 210f, 74);
            iron = Synth.Noise("Hierro", 0.16f, 26f, 0.7f, 760f, 75);
            woodCrack = Synth.Noise("Crujido", 0.08f, 65f, 0.75f, 1300f, 22);
            woodCollapse = Synth.Noise("Derrumbe de madera", 1.1f, 4.5f, 0.2f, 62f, 23);
            woodDrag = Synth.Noise("Arrastre", 0.35f, 7f, 0.1f, 0f, 24);
            // Grabación comunitaria de la puerta, con el golpe generado como reserva.
            door = Resources.Load<AudioClip>("Audio/TruckDoor") ?? Synth.Noise("Puerta del camión", 0.22f, 26f, 0.3f, 105f, 31);
            AudioClip engineTake = Resources.Load<AudioClip>("Audio/Motor");
            recordedEngine = engineTake != null;
            engineLoop = engineTake ?? Synth.Engine("Motor");
            sack = Resources.Load<AudioClip>("Audio/Impactos/Pala") ?? sack;
            metal = Takes("Impactos/Metal", 3);
            moans = Takes("Voces/Dolor", 6);
            AudioClip[] deep = Takes("Voces/Caida", 3), high = Takes("Voces/Grito", 5);
            if (deep != null && high != null)
            {
                falls = new AudioClip[deep.Length + high.Length];
                deep.CopyTo(falls, 0);
                high.CopyTo(falls, deep.Length);
            }
            view = GetComponent<BattlefieldView>();
            zb = Synth.Noise("ZB 26", 0.26f, 22f, 0.24f, 105f, 10);
            chirp = Synth.Tone("Pájaro", 0.09f, 3600f, 2700f, 0.12f);
            chirp2 = Synth.Tone("Pájaro 2", 0.06f, 2900f, 4200f, 0.1f);
            confirm = Synth.Tone("Acierto", 0.07f, 1250f, 1250f, 0.35f);
            signal = Synth.Tone("Aviso", 0.7f, 440f, 660f, 0.35f);
            pool = new AudioSource[Voices];
            muffle = new AudioLowPassFilter[Voices];
            for (int i = 0; i < Voices; i++)
            {
                GameObject holder = new GameObject("Voz " + i);
                holder.transform.SetParent(transform, false);
                pool[i] = holder.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 1f;
                pool[i].rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i].minDistance = 6f;
                pool[i].maxDistance = 400f;
                pool[i].dopplerLevel = 0f;
                muffle[i] = holder.AddComponent<AudioLowPassFilter>();
                muffle[i].enabled = false;
            }
            own = gameObject.AddComponent<AudioSource>();
            own.playOnAwake = false;
            own.spatialBlend = 0f;
            // El arma propia va por su fuente para llevar su tono sin cambiar el de los demás sonidos del jugador.
            shots = gameObject.AddComponent<AudioSource>();
            shots.playOnAwake = false;
            shots.spatialBlend = 0f;
            rain = gameObject.AddComponent<AudioSource>();
            rain.clip = Synth.Rain("Lluvia", 6f);
            rain.loop = true;
            rain.spatialBlend = 0f;
            rain.volume = 0f;
            bell = Synth.Bell("Campana", 330f);
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = Synth.Wind("Viento", 23f);
            wind.loop = true;
            wind.spatialBlend = 0f;
            wind.volume = 0f;
            wind.Play();
            flameLoop = Synth.Fire("Chorro de llamas", 2f, 0.16f, 0f);
            fireLoop = Synth.Fire("Fuego", 3f, 0.05f, 1f);
            mortarShot = Synth.Noise("Disparo de mortero", 0.5f, 9f, 0.12f, 72f, 51);
            shellBlast = Resources.Load<AudioClip>("Audio/Impactos/ExplosionGrande");
            whistle = Synth.Tone("Silbido", 1.5f, 1500f, 480f, 0.3f);
            if (shellBlast == null) shellBlast = Synth.Noise("Explosión de mortero", 2.6f, 2.0f, 0.14f, 36f, 52);
            jetVoice = LoopVoice("Lanzallamas", flameLoop);
            fireVoice = LoopVoice("Fuego", fireLoop);
            water = LoopVoice("Agua", Synth.Water("Agua", 7f));
            water.minDistance = 3f;
            water.maxDistance = 45f;
            water.rolloffMode = AudioRolloffMode.Linear;
            Trace = PlayerPrefs.GetInt(TraceKey, 0) == 1;
            hills = gameObject.AddComponent<AudioSource>();
            hills.spatialBlend = 0f;
            hills.playOnAwake = false;
            session.Happened += OnEvent;
            // Lo que quedaba por sonar de una batalla no pasa a la siguiente ni al menú.
            session.BattleStarted += () => { later.Clear(); nextEcho = 0f; };
        }

        private AudioSource LoopVoice(string name, AudioClip clip)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            AudioSource a = holder.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 5f;
            a.maxDistance = 250f;
            a.dopplerLevel = 0f;
            return a;
        }

        /// <summary>El chorro suena mientras sale, y el fuego del suelo desde el foco más cercano a quien escucha.</summary>
        private void UpdateFireSound()
        {
            bool live = session.Sim != null && !session.Paused && !session.InMenu;
            Loop(jetVoice, live && Time.time < jetUntil ? Level(Bus.Weapons) : 0f, 14f);
            float best = float.MaxValue;
            if (live)
            {
                Vector3 ear = rig.CameraPosition;
                foreach (FirePatch f in session.Sim.Fires)
                {
                    Vector3 at = session.ToWorld(f.X, f.Y);
                    float d = Vector3.Distance(at, ear);
                    if (d >= best) continue;
                    best = d;
                    fireVoice.transform.position = at;
                }
            }
            Loop(fireVoice, best < 90f ? 0.7f * Level(Bus.Weapons) : 0f, 3f);
        }

        /// <summary>El agua se oye solo junto al arroyo o la acequia, desde el punto más cercano del cauce.</summary>
        private void UpdateWater()
        {
            float best = float.MaxValue;
            if (session.Sim != null && !session.Paused && !session.InMenu && !session.AwaitingDeploy)
            {
                Vector3 ear = rig.CameraPosition;
                double x = ear.x, y = session.Sim.World.Height - ear.z;
                foreach (Obstacle o in session.Scenario.Pieces)
                {
                    if (!o.Water) continue;
                    double px = System.Math.Max(o.X0, System.Math.Min(o.X1, x)), py = System.Math.Max(o.Y0, System.Math.Min(o.Y1, y));
                    float d = (float)System.Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d >= best) continue;
                    best = d;
                    water.transform.position = session.ToWorld(px, py);
                }
            }
            Loop(water, best < 45f ? Prefs.Music * (indoors ? 0.25f : 0.8f) : 0f, 0.8f);
        }

        private bool RoofOver(Vector3 at)
        {
            World world = session.Sim.World;
            double x = at.x, y = world.Height - at.z;
            return x > 0.0 && y > 0.0 && x < world.Width && y < world.Height && world.Covered(x, y);
        }

        private static void Loop(AudioSource a, float wanted, float speed)
        {
            a.volume = Mathf.MoveTowards(a.volume, wanted, Time.deltaTime * speed);
            if (a.volume > 0.001f)
            {
                if (!a.isPlaying) a.Play();
            }
            else if (a.isPlaying) a.Stop();
        }

        /// <summary>Las dos tomas de una grabación, o null si falta alguna: entonces se usa la síntesis.</summary>
        /// <summary>Tomas numeradas desde 1, o null si falta alguna.</summary>
        private static AudioClip[] Takes(string name, int count)
        {
            AudioClip[] takes = new AudioClip[count];
            for (int i = 0; i < count; i++)
            {
                takes[i] = Resources.Load<AudioClip>("Audio/" + name + (i + 1));
                if (takes[i] == null) return null;
            }
            return takes;
        }

        private static AudioClip[] Recorded(string name)
        {
            AudioClip[] takes = { Resources.Load<AudioClip>("Audio/Weapons/" + name + "1"), Resources.Load<AudioClip>("Audio/Weapons/" + name + "2") };
            return takes[0] != null && takes[1] != null ? takes : null;
        }

        /// <summary>Disparo grabado según la distancia, alternando tomas sin azar; la síntesis si no hay grabación.</summary>
        private static AudioClip ShotTake(AudioClip[] near, AudioClip[] far, AudioClip fallback, bool close, int tick)
        {
            AudioClip[] takes = close ? near : far;
            if (takes == null) takes = near ?? far;
            return takes == null ? fallback : takes[tick & 1];
        }

        /// <summary>
        /// Programa la recarga grabada del fusil (peine) o del subfusil (cargador). Devuelve false si no es una de
        /// esas armas o falta algún corte: entonces suena la síntesis de antes.
        /// </summary>
        private bool ReloadSequence(GameEvent e, Soldier who, int me, float scale)
        {
            if (who.Weapon.Sidearm) return false;
            int model = Gunsmith.ModelFor(who);
            float length = (float)who.Weapon.ReloadTicks / Simulation.TicksPerSecond;
            float volume = 0.55f * scale;
            if ((model == Gunsmith.Mauser || model == Gunsmith.Mosin) && boltOpen != null && boltClose != null && clipIn1 != null && clipIn2 != null)
            {
                // Abrir (el cerrojo sube del todo al 7,5 %), empujar el peine (42 % y 68 %) y cerrar: el cerrojo llega
                // adelante al 85 % y la manija baja hasta el 90 %; el golpe cae en medio (87,5 %).
                Mechanic(e, me, boltOpen, 80, 0.075f * length, volume, true);
                Mechanic(e, me, clipIn1, 100, 0.42f * length, volume, true);
                Mechanic(e, me, clipIn2, 100, 0.68f * length, volume, true);
                Mechanic(e, me, boltClose, 30, 0.875f * length, volume, true);
                return true;
            }
            if ((model == Gunsmith.Shotgun || model == Gunsmith.LeverCarbine) && shellIn != null && boltOpen != null && boltClose != null)
            {
                // F03-040: depósito tubular. Un cartucho por cada hueco (hasta seis) mientras la mano izquierda está en
                // la ventana de carga (25 %–75 %), y al final se acciona la corredera o la palanca (82 % y 90 %).
                int shells = Mathf.Clamp(who.Weapon.Rounds - who.Rounds, 1, 6);
                for (int i = 0; i < shells; i++)
                    Mechanic(e, me, shellIn, 120, (0.25f + 0.5f * (i + 0.5f) / shells) * length, volume, true);
                Mechanic(e, me, boltOpen, 80, 0.82f * length, volume, true);
                Mechanic(e, me, boltClose, 30, 0.9f * length, volume, true);
                return true;
            }
            if ((model == Gunsmith.Naranjero || model == Gunsmith.Mp28) && magOut != null && magIn != null && charge != null)
            {
                // Sacar el cargador (20 %), encajar el nuevo (70 %) y montar el arma (82 %).
                Mechanic(e, me, magOut, 140, 0.2f * length, volume, true);
                Mechanic(e, me, magIn, 40, 0.7f * length, volume, true);
                Mechanic(e, me, charge, 90, 0.82f * length, volume, true);
                return true;
            }
            // El resto de armas de cargador, y las de cerrojo que no son los dos fusiles de arriba.
            Weapon gun = who.Weapon;
            if (gun.Mortar || gun.Pellets > 1 || gun.Flame || boltOpen == null || boltClose == null) return false;
            if (gun.Automatic())
            {
                if (magOut == null || magIn == null || charge == null) return false;
                Mechanic(e, me, magOut, 140, 0.2f * length, volume, true);
                Mechanic(e, me, magIn, 40, 0.7f * length, volume, true);
                Mechanic(e, me, charge, 90, 0.85f * length, volume, true);
                return true;
            }
            if (clipIn1 == null || clipIn2 == null) return false;
            Mechanic(e, me, boltOpen, 80, 0.075f * length, volume, true);
            Mechanic(e, me, clipIn1, 100, 0.42f * length, volume, true);
            Mechanic(e, me, clipIn2, 100, 0.68f * length, volume, true);
            Mechanic(e, me, boltClose, 30, 0.875f * length, volume, true);
            return true;
        }

        /// <summary>Golpe suelto de una faena, con su retraso, junto a quien la hace. Lejos no se oye y no ocupa voz.</summary>
        private void Soon(AudioClip clip, GameEvent e, int me, float delay, float volume)
        {
            Vector3 at = session.ToWorld(e.X, e.Y) + Vector3.up * 0.6f;
            if (later.Count >= 32 || Vector3.Distance(at, rig.CameraPosition) > MechanicsRange) return;
            later.Add(new Later { Clip = clip, At = at, When = Time.time + delay, Volume = volume, Own = e.A == me, Bus = Bus.Actions });
        }

        /// <summary>
        /// Voz de quien recibe un tiro o cae. Como mucho una cada CryGap segundos y con la prioridad más baja: en plena
        /// batalla se oye a los de cerca, no un coro.
        /// </summary>
        private void Cry(AudioClip[] takes, GameEvent e, int me, float volume)
        {
            if (takes == null || Time.time < nextCry) return;
            Vector3 at = session.ToWorld(e.X, e.Y) + Vector3.up * 1.4f;
            if (e.A != me && Vector3.Distance(at, rig.CameraPosition) > CryRange) return;
            nextCry = Time.time + CryGap;
            // Cada soldado conserva su voz: el tono depende de quién es.
            AudioClip take = takes[(int)((e.Tick + e.A * 7) % takes.Length)];
            if (e.A == me) Own(take, volume, Bus.Actions);
            else At(take, at, volume, Bus.Actions, 1, 0.92f + e.A % 6 * 0.03f);
        }

        /// <summary>Lo que solo oye el jugador: el pitido tras una explosión cercana y su propio aire al contenerlo y soltarlo.</summary>
        private void Senses()
        {
            int id = rig.Subject();
            Soldier s = session.Sim == null || id < 0 ? null : session.Sim.Soldiers[id];
            bool now = s != null && s.Alive && !session.InMenu && session.Sim.Shocked(s);
            if (now && !shocked) Own(ringing, 0.35f, Bus.Actions);
            shocked = now;
            bool breath = s != null && s.Alive && s.HoldingBreath;
            if (breath != holding) Own(inhale, breath ? 0.25f : 0.35f, Bus.Actions);
            holding = breath;
        }

        /// <summary>
        /// Quien trabaja cerca se oye mientras trabaja: martillo (al compás del gesto, dos por segundo), sacos y vendas.
        /// </summary>
        private void NearWork()
        {
            Senses();
            int beat = Mathf.FloorToInt(Time.time / 0.5f);
            if (beat == workBeat) return;
            workBeat = beat;
            if (session.Sim == null || session.Paused || session.InMenu || session.AwaitingDeploy || session.Sim.Finished) return;
            int me = rig.Subject();
            foreach (Soldier s in session.Sim.Soldiers)
            {
                bool builds = s.RebuildTarget >= 0 && s.RebuildProgress > 0, heals = s.BandageProgress > 0;
                bool tangled = s.Alive && s.Speed > 0.2 && session.Sim.World.InWire(s.X, s.Y);
                if (!s.Alive || (!builds && !heals && !tangled) || later.Count >= 24) continue;
                Vector3 at = session.ToWorld(s.X, s.Y) + Vector3.up * 0.6f;
                if (Vector3.Distance(at, rig.CameraPosition) > 45f) continue;
                bool bags = builds && s.RebuildTarget >= Simulation.SandbagTarget && s.RebuildTarget < Simulation.BreakTarget;
                if ((bags || heals) && (beat + s.Id) % 3 != 0) continue;
                later.Add(new Later { Clip = heals ? wrap : bags ? sack : tangled || s.RebuildTarget >= Simulation.WireTarget ? iron : hammer, At = at, When = Time.time + (s.Id == me ? 0f : s.Id % 5 * 0.09f), Volume = heals ? 0.25f : 0.6f, Own = s.Id == me, Bus = Bus.Actions });
            }
        }

        /// <summary>
        /// Un golpe mecánico del soldado del evento: su pico ('peakMs' desde el inicio del corte) cae 'at'
        /// segundos después del evento. Los bots lejanos no se programan.
        /// </summary>
        private void Mechanic(GameEvent e, int me, AudioClip clip, int peakMs, float at, float volume, bool reload)
        {
            Soldier who = session.Sim.Soldiers[e.A];
            bool own = e.A == me;
            if (!own && (me < 0 || Vector3.Distance(session.ToWorld(who.X, who.Y), session.PositionOf(me)) > MechanicsRange)) return;
            if (!own && later.Count >= 48) return;
            float start = Mathf.Max(0f, at - peakMs / 1000f);
            later.Add(new Later
            {
                Clip = clip, Volume = volume, Tracked = true, Sim = session.Sim, Soldier = e.A,
                Tick = e.Tick + start * Simulation.TicksPerSecond,
                // El núcleo fija ReloadUntil = tick del evento + ReloadTicks; no se lee el estado actual por si el evento llega tarde.
                ReloadEnd = reload ? e.Tick + who.Weapon.ReloadTicks : 0,
            });
        }

        /// <summary>Un golpe programado sigue valiendo: misma batalla, soldado vivo y, si es de recarga, la misma.</summary>
        private bool StillDue(Later l)
        {
            if (l.Sim != session.Sim || l.Soldier < 0 || l.Soldier >= l.Sim.Soldiers.Length) return false;
            Soldier who = l.Sim.Soldiers[l.Soldier];
            if (!who.Alive) return false;
            // Una recarga cortada (cambio de arma) o ya rehecha no suena; el cerrojo tras el disparo no suena si empieza a recargar.
            return l.ReloadEnd > 0 ? who.ReloadUntil == l.ReloadEnd : who.ReloadUntil == 0;
        }

        /// <summary>
        /// Sonido en un punto. Usa una voz libre; si no hay, la más antigua de prioridad igual o menor, y si todas valen
        /// más, no suena. Antes se cortaba siempre la más antigua, aunque fuera una explosión y lo nuevo, un paso lejano.
        /// </summary>
        private void At(AudioClip clip, Vector3 position, float volume, Bus bus = Bus.Weapons, int priority = 2, float tone = 1f)
        {
            int chosen = -1;
            for (int k = 0; k < pool.Length && chosen < 0; k++)
            {
                int i = (next + k) % pool.Length;
                if (!pool[i].isPlaying) chosen = i;
            }
            if (chosen < 0)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    if (rank[i] > priority) continue;
                    if (chosen < 0 || rank[i] < rank[chosen] || (rank[i] == rank[chosen] && since[i] < since[chosen])) chosen = i;
                }
                if (chosen < 0) return;
            }
            Note(clip);
            next = (chosen + 1) % pool.Length;
            rank[chosen] = priority;
            since[chosen] = Time.time;
            AudioSource voice = pool[chosen];
            voice.transform.position = position;
            voice.pitch = (0.95f + (next % 5) * 0.025f) * tone;
            voice.clip = clip;
            voice.volume = Mathf.Min(1f, volume) * Level(bus);
            // De lejos se pierden los agudos, y con un muro por medio queda el golpe sordo.
            float away = Vector3.Distance(position, rig.CameraPosition);
            float cut = Mathf.Lerp(14000f, 3200f, Mathf.Clamp01((away - 50f) / 200f));
            bool under = session.Sim != null && RoofOver(position);
            if (under != indoors || (under && away > 14f)) cut = Mathf.Min(cut, away < 3f ? 9000f : 1900f);
            if (shocked) cut = Mathf.Min(cut, 1100f);
            muffle[chosen].enabled = cut < 13500f;
            muffle[chosen].cutoffFrequency = cut;
            voice.Play();
        }

        private AudioSource rain;
        private AudioClip bell;
        private int tolls;
        private float nextToll;
        private Vector3 tower;

        /// <summary>Al tomar la iglesia, su campana toca a rebato. Es ambientación inventada, no un hecho documentado.</summary>
        private void RingChurch(GameEvent e)
        {
            if (e.A < 0 || e.A >= session.Sim.World.Sectors.Length || session.Sim.World.Sectors[e.A].Name != "Iglesia") return;
            tolls = 9;
            nextToll = Time.time + 1.2f;
            tower = session.ToWorld(e.X, e.Y) + Vector3.up * 18f;
        }

        private int[] slid;

        /// <summary>Roce contra el suelo al empezar a deslizarse.</summary>
        private void Slides()
        {
            Simulation sim = session.Sim;
            if (sim == null || session.InMenu) return;
            if (slid == null || slid.Length != sim.Soldiers.Length) slid = new int[sim.Soldiers.Length];
            foreach (Soldier s in sim.Soldiers)
            {
                if (sim.Sliding(s) && s.Alive && slid[s.Id] != s.SlideTick)
                {
                    if (s.Id == rig.Subject()) Own(woodDrag, 0.5f, Bus.Actions);
                    else At(woodDrag, session.PositionOf(s.Id), 0.5f, Bus.Actions, 1);
                }
                slid[s.Id] = s.SlideTick;
            }
        }

        private void Toll()
        {
            if (tolls <= 0 || session.InMenu || Time.time < nextToll) return;
            tolls--;
            nextToll = Time.time + 1.15f;
            if (bell != null) At(bell, tower, 1f, Bus.Actions, 3, tolls % 2 == 0 ? 1f : 1.19f);
        }

        private void Own(AudioClip clip, float volume, Bus bus = Bus.Weapons)
        {
            Note(clip);
            own.PlayOneShot(clip, volume * Level(bus));
        }

        /// <summary>
        /// Tono propio de cada arma: las que más patean suenan más graves, y dentro de una familia cada una se aparta un
        /// poco. Con diez grabaciones, las 28 armas dejan de sonar igual que su vecina.
        /// </summary>
        private static float ToneOf(Weapon gun)
        {
            int mark = 0;
            foreach (char c in gun.Name) mark = (mark * 31 + c) % 9973;
            return Mathf.Lerp(1.06f, 0.86f, Mathf.Clamp01((float)gun.KickUp / 6f)) + (mark % 7 - 3) * 0.012f;
        }

        /// <summary>Eco en las lomas de un disparo o una explosión, espaciado y con otro tono cada vez.</summary>
        private void Echo(float delay, float volume)
        {
            if (Time.time < nextEcho || later.Count >= 24) return;
            nextEcho = Time.time + EchoGap;
            later.Add(new Later { Clip = echo, When = Time.time + delay, Volume = volume, Hills = true });
        }

        private void Note(AudioClip clip)
        {
            if (!Trace || clip == null) return;
            int count;
            heardClips.TryGetValue(clip.name, out count);
            heardClips[clip.name] = count + 1;
        }

        private void WriteTrace()
        {
            if (!Trace || Time.unscaledTime < nextTrace) return;
            nextTrace = Time.unscaledTime + 10f;
            string line = "";
            foreach (System.Collections.Generic.KeyValuePair<string, int> heard in heardClips) line += (line == "" ? "" : " · ") + heard.Key + " " + heard.Value;
            Debug.Log("[Sonido] " + (session.InMenu ? "menú" : session.AwaitingDeploy ? "despliegue" : "batalla") + ", últimos 10 s: " + (line == "" ? "nada, solo viento" : line));
            heardClips.Clear();
        }

        private void OnEvent(GameEvent e)
        {
            // La batalla de detrás del menú se ve, pero no se oye.
            if (session.InMenu) return;
            int me = rig.Subject();
            if (e.Type == GameEvent.SectorChange || e.Type == GameEvent.PhaseChange || e.Type == GameEvent.Secured)
            {
                Own(signal, 0.6f, Bus.Interface);
                if (e.Type != GameEvent.PhaseChange) RingChurch(e);
                return;
            }
            float scale = 1f;
            if (e.Type == GameEvent.Explosion)
            {
                // Atenuación por distancia igual que los disparos (fuente 3D en el punto de la explosión); a la
                // vez, un trueno propio amortiguado si está cerca de quien escucha.
                Vector3 burst = session.ToWorld(e.X, e.Y) + Vector3.up * 0.5f;
                bool shell = e.B == 1;
                At(shell ? shellBlast : blast, burst, 1f, Bus.Weapons, 4);
                lastShotHeard = Time.time;
                float away = me >= 0 ? Vector3.Distance(burst, session.PositionOf(me)) : 60f;
                float near = shell ? 80f : 40f;
                if (away < near) Own(shell ? shellBlast : blast, (shell ? 0.8f : 0.5f) * (1f - away / near));
                if (away > 60f) Echo(away / 340f, Mathf.Clamp01(away / 300f) * 0.4f);
                return;
            }
            if (e.Type == GameEvent.BarricadeHit || e.Type == GameEvent.BarricadeBroken || e.Type == GameEvent.BarricadeRebuilt)
            {
                OnBarricade(e, scale);
                return;
            }
            if (e.Type == GameEvent.StructureChanged || e.Type == GameEvent.StructureRepaired)
            {
                // Revisión 5: el mismo derrumbe que la barricada para muros y vallas; reparar suena a obra.
                OnBarricade(new GameEvent(e.Tick, e.Type == GameEvent.StructureRepaired ? GameEvent.BarricadeRebuilt : GameEvent.BarricadeBroken, e.A, e.B, e.X, e.Y), scale);
                return;
            }
            if (e.Type == GameEvent.Mounted || e.Type == GameEvent.Dismounted)
            {
                // Portezuela al subir o bajar: sonido propio si eres tú, 3D en el camión si no.
                Vector3 truck = session.ToWorld(e.X, e.Y) + Vector3.up;
                if (e.A == me) Own(door, 0.8f, Bus.Vehicles);
                else At(door, truck, 0.7f * scale, Bus.Vehicles, 1);
                return;
            }
            Soldier who = session.Sim.Soldiers[e.A];
            if (e.Type == GameEvent.Hit) Cry(moans, e, me, 0.55f);
            else if (e.Type == GameEvent.Death) Cry(falls, e, me, 0.7f);
            if (e.Type == GameEvent.Whistle)
            {
                Vector3 mouth = session.ToWorld(e.X, e.Y) + Vector3.up * 1.6f;
                if (e.A == me) Own(officerWhistle, 0.6f, Bus.Actions);
                else At(officerWhistle, mouth, 0.9f, Bus.Actions, 3);
                return;
            }
            if (e.Type == GameEvent.Melee)
            {
                Soon(swing, e, me, 0f, 0.7f);
                if (e.B >= 0) Soon(woodHit, e, me, 0.12f, 0.8f);
                return;
            }
            if (e.Type == GameEvent.ArmorHit)
            {
                At(metal != null ? metal[e.Tick % metal.Length] : iron, session.ToWorld(e.X, e.Y) + Vector3.up * 1.4f, 0.8f, Bus.Weapons, 2);
                return;
            }
            if (e.Type == GameEvent.ArmorDestroyed)
            {
                Vector3 wreck = session.ToWorld(e.X, e.Y) + Vector3.up;
                At(shellBlast, wreck, 1f, Bus.Weapons, 4);
                return;
            }
            if (e.Type == GameEvent.RallyBuilt || e.Type == GameEvent.RallyLost)
            {
                Soon(woodDrag, e, me, 0f, 0.7f);
                Soon(woodHit, e, me, 0.35f, 0.7f);
                return;
            }
            if (e.Type == GameEvent.WireCut)
            {
                for (int i = 0; i < 3; i++) Soon(metal != null ? metal[i] : iron, e, me, 0.12f * i, 0.6f);
                return;
            }
            if (e.Type == GameEvent.FlameShot)
            {
                jetUntil = Time.time + 0.18f;
                jetVoice.transform.position = session.ToWorld(who.X, who.Y) + Vector3.up;
                return;
            }
            if (e.Type == GameEvent.MortarFired)
            {
                if (e.A == me) Own(mortarShot, 1f);
                else At(mortarShot, session.ToWorld(who.X, who.Y) + Vector3.up, 1f, Bus.Weapons, 3);
                // El silbido acaba justo cuando el proyectil llega al suelo.
                float flight = (e.B - e.Tick) / (float)Simulation.TicksPerSecond;
                later.Add(new Later { Clip = whistle, At = session.ToWorld(e.X, e.Y) + Vector3.up * 3f, When = Time.time + Mathf.Max(0f, flight - 1.45f), Volume = 0.8f * scale });
                return;
            }
            if (e.Type == GameEvent.GunDeploy)
            {
                if (e.A == me) Own(woodDrag, 0.8f);
                else At(woodDrag, session.ToWorld(who.X, who.Y) + Vector3.up, 0.5f * scale);
                // Las patas y el cierre, repartidos mientras dura el montaje.
                for (int i = 0; i < 3; i++) Soon(iron, e, me, 0.35f + 0.45f * i, 0.5f);
                return;
            }
            if (e.Type == GameEvent.AmmoBoxPlaced)
            {
                Soon(woodHit, e, me, 0f, 0.6f);
                Soon(lid, e, me, 0.25f, 0.6f);
                return;
            }
            if (e.Type == GameEvent.Resupplied)
            {
                Soon(lid, e, me, 0f, 0.35f);
                for (int i = 0; i < 4; i++) Soon(rounds, e, me, 0.12f + 0.11f * i, 0.4f);
                return;
            }
            if (e.Type == GameEvent.SandbagsBuilt)
            {
                for (int i = 0; i < 3; i++) Soon(sack, e, me, 0.16f * i, 0.8f);
                return;
            }
            if (e.Type == GameEvent.Revived)
            {
                Soon(wrap, e, me, 0f, 0.5f);
                Soon(holster, e, me, 0.3f, 0.4f);
                return;
            }
            if (e.Type == GameEvent.Surrendered)
            {
                // El fusil al suelo.
                Soon(woodHit, e, me, 0.35f, 0.5f);
                Soon(iron, e, me, 0.42f, 0.35f);
                return;
            }
            if (e.Type == GameEvent.GrenadeThrown)
            {
                // La espoleta suelta su palanca al salir de la mano.
                Vector3 hand = session.ToWorld(who.X, who.Y) + Vector3.up * 1.4f;
                if (e.A == me) Own(pin, 0.7f);
                else At(pin, hand, 0.5f * scale);
                return;
            }
            if (e.Type == GameEvent.WeaponSwitch)
            {
                // F03-033: clic de funda o correa; el del propio jugador suena a su lado, el de otro apenas se oye.
                if (e.A == me) Own(holster, 0.7f);
                else At(holster, session.ToWorld(who.X, who.Y) + Vector3.up, 0.3f * scale, Bus.Weapons, 0);
                return;
            }
            if (e.Type == GameEvent.Shot)
            {
                int model = Gunsmith.ModelFor(who);
                bool alternative = !who.Weapon.Sidearm && (model == Gunsmith.Shotgun || model == Gunsmith.LeverCarbine);
                AudioClip clip = who.Weapon.Sidearm ? pistolShot : alternative ? carbine : who.Kind == 2 ? smg : model == Gunsmith.Mosqueton ? carbine : model == Gunsmith.Zb26 ? zb : who.Weapon.Automatic() ? heavy : rifle;
                Vector3 at = session.ToWorld(who.X, who.Y) + Vector3.up;
                float heard = me >= 0 ? Vector3.Distance(at, session.PositionOf(me)) : 60f;
                // F03-037/038: todas las armas suenan con grabaciones, también en manos de los bots; la síntesis es la reserva.
                bool close = e.A == me || (me >= 0 && heard < NearShot);
                // F03-040: mezcla en tres planos. Lo lejano (más de 80 m) baja y se limita para no tapar lo cercano.
                if (e.A != me && heard > FarShot)
                {
                    if (Time.time - farWindowStart > FarWindow)
                    {
                        farWindowStart = Time.time;
                        farInWindow = 0;
                    }
                    if (++farInWindow > FarVoices) return;
                    scale *= 0.7f;
                }
                // Cada arma suena por lo que es, no por la familia del modelo que la representa: escopetas como
                // escopeta, ráfagas de subfusil como subfusil, ametralladoras y fusiles ametralladores como tal.
                Weapon gun = who.Weapon;
                if (!gun.Sidearm)
                {
                    bool burst = gun.Automatic();
                    if (gun.Pellets > 1) { alternative = true; model = Gunsmith.Shotgun; }
                    else if (burst && gun.Name.Contains("Subfusil")) { alternative = false; clip = smg; }
                    else if (burst) { alternative = false; clip = heavy; }
                    else if (gun.Name.Contains("palanca")) { alternative = true; model = Gunsmith.LeverCarbine; }
                    else if (alternative) { alternative = false; clip = gun.Name.Contains("Carabina") || gun.Name.Contains("Mosquetón") ? carbine : rifle; }
                }
                if (alternative && model == Gunsmith.Shotgun) clip = ShotTake(shotgunNear, shotgunFar, carbine, close, e.Tick);
                else if (alternative) clip = ShotTake(leverNear, leverFar, carbine, close, e.Tick);
                else if (clip == rifle) clip = ShotTake(rifleNear, rifleFar, rifle, close, e.Tick);
                else if (clip == smg) clip = ShotTake(smgNear, smgFar, smg, close, e.Tick);
                else if (clip == carbine) clip = ShotTake(carbineNear, carbineFar, carbine, close, e.Tick);
                else if (clip == heavy || clip == zb) clip = ShotTake(lmgNear, lmgFar, clip, close, e.Tick);
                else if (clip == pistolShot) clip = ShotTake(pistolNear, pistolFar, pistolShot, close, e.Tick);
                // Tu disparo, delante de todo y sin espacializar.
                float tone = ToneOf(gun);
                if (e.A == me)
                {
                    Note(clip);
                    shots.pitch = tone;
                    shots.PlayOneShot(clip, Level(Bus.Weapons));
                }
                else At(clip, at, scale, Bus.Weapons, heard < NearShot ? 3 : heard > FarShot ? 1 : 2, tone);
                if (heard < 120f) lastShotHeard = Time.time;
                int cadence = gun.PlayerIntervalTicks > 0 && e.A == me ? gun.PlayerIntervalTicks : gun.IntervalTicks;
                bool handCycled = !gun.Automatic() && cadence >= 10 && gun.Pellets <= 1 || gun.Name.Contains("corredera");
                if (!handCycled) alternative = false;
                bool boltAction = handCycled && !who.Weapon.Sidearm && (model == Gunsmith.Mauser || model == Gunsmith.Mosin || model == Gunsmith.Mosqueton || model == Gunsmith.ScopedRifle);
                bool rifleman = handCycled && !who.Weapon.Sidearm && (model == Gunsmith.Mauser || model == Gunsmith.Mosin);
                if (alternative && boltOpen != null && boltClose != null)
                {
                    // F03-040: Gunsmith.Work lleva la corredera o la palanca atrás hasta 0,37 s y la cierra a 0,62 s.
                    Mechanic(e, me, boltOpen, 80, 0.26f, 0.45f * scale, false);
                    Mechanic(e, me, boltClose, 30, 0.58f, 0.45f * scale, false);
                }
                else if (rifleman && boltOpen != null && boltClose != null)
                {
                    // F03-039: Gunsmith.Work tira del cerrojo hacia 0,33 s tras el disparo; llega adelante a 0,745 s y
                    // la manija baja hasta 0,85 s. El golpe de cierre cae en medio (0,80 s).
                    Mechanic(e, me, boltOpen, 80, 0.33f, 0.45f * scale, false);
                    Mechanic(e, me, boltClose, 30, 0.80f, 0.45f * scale, false);
                }
                else if (boltAction) later.Add(new Later { Clip = bolt, At = at, When = Time.time + 0.45f, Volume = 0.3f * scale, Own = e.A == me });
                // Eco en las lomas, más fuerte cuanto más lejos queda el disparo.
                float distance = me >= 0 ? Vector3.Distance(at, session.PositionOf(me)) : 60f;
                if (distance > 25f) Echo(0.18f + distance / 900f, Mathf.Clamp01(distance / 200f) * 0.25f);
                if (who.Weapon.Pellets <= 1) BulletHit(e, who);
                // La bala que pasa cerca chasca.
                if (me >= 0 && e.A != me && session.Sim.Soldiers[me].Side != who.Side)
                {
                    Vector3 end = session.ToWorld(e.X, e.Y);
                    if (Vector3.Distance(end, session.PositionOf(me)) < 4f) Own(snap, 0.5f);
                }
            }
            else if (e.Type == GameEvent.Reload)
            {
                // F03-039: fusil y subfusil, cada golpe en el momento de su animación (Gunsmith.Work).
                if (!ReloadSequence(e, who, me, scale))
                {
                    if (e.A == me) Own(bolt, 0.7f);
                    else At(bolt, session.ToWorld(who.X, who.Y) + Vector3.up, 0.35f * scale);
                }
            }
            else if (e.Type == GameEvent.Bandaged)
            {
                // Tela y venda: más suave que un golpe, a la altura del herido.
                if (e.A == me) Own(wrap, 0.6f, Bus.Actions);
                else At(wrap, session.ToWorld(who.X, who.Y) + Vector3.up, 0.5f * scale, Bus.Actions, 1);
            }
            else if (e.Type == GameEvent.Hit)
            {
                if (e.B == me) Own(confirm, 0.7f, Bus.Interface);
                if (e.A == me) Own(pain, 1f, Bus.Actions);
            }
        }

        /// <summary>Sonido 3D en el centro de la barricada: impacto, rotura con crujidos y derrumbe, o martilleo y arrastre.</summary>
        private void OnBarricade(GameEvent e, float scale)
        {
            Vector3 at = session.ToWorld(e.X, e.Y) + Vector3.up * 1f;
            if (e.Type == GameEvent.BarricadeHit)
            {
                At(onWood != null ? onWood[e.Tick % onWood.Length] : woodHit, at, 0.8f * scale, Bus.Actions);
                if (later.Count < 24) later.Add(new Later { Clip = woodCrack, At = at, When = Time.time + 0.06f, Bus = Bus.Actions, Volume = 0.5f * scale });
            }
            else if (e.Type == GameEvent.BarricadeBroken)
            {
                At(woodCollapse, at, 1f * scale, Bus.Actions);
                At(woodHit, at, 1f * scale, Bus.Actions);
                for (int i = 0; i < 4 && later.Count < 24; i++) later.Add(new Later { Clip = woodCrack, At = at, When = Time.time + 0.05f + i * 0.09f, Bus = Bus.Actions, Volume = 0.8f * scale });
                if (later.Count < 24) later.Add(new Later { Clip = woodHit, At = at, When = Time.time + 0.55f, Bus = Bus.Actions, Volume = 0.7f * scale });
            }
            else
            {
                At(woodDrag, at, 0.7f * scale, Bus.Actions);
                for (int i = 0; i < 3 && later.Count < 24; i++) later.Add(new Later { Clip = woodHit, At = at, When = Time.time + 0.3f + i * 0.28f, Bus = Bus.Actions, Volume = 0.8f * scale });
            }
        }

        /// <summary>
        /// Motor de cada camión con conductor: zumbido grave cuyo tono sube con la velocidad (de 0,8 a 2,1 veces),
        /// en 3D sobre el camión con la misma caída con la distancia que los demás sonidos.
        /// </summary>
        private void UpdateEngines()
        {
            if (session.Sim == null) return;
            Vehicle[] fleet = session.Sim.World.Vehicles;
            if (engines == null || engines.Length != fleet.Length || (engines.Length > 0 && engines[0] == null))
            {
                if (engines != null) foreach (AudioSource old in engines) if (old != null) Destroy(old.gameObject);
                engines = new AudioSource[fleet.Length];
                for (int i = 0; i < engines.Length; i++)
                {
                    GameObject holder = new GameObject("Motor " + i);
                    holder.transform.SetParent(transform, false);
                    AudioSource a = holder.AddComponent<AudioSource>();
                    a.clip = engineLoop;
                    a.loop = true;
                    a.playOnAwake = false;
                    a.spatialBlend = 1f;
                    a.rolloffMode = AudioRolloffMode.Logarithmic;
                    a.minDistance = 6f;
                    a.maxDistance = 400f;
                    a.dopplerLevel = 0f;
                    engines[i] = a;
                }
            }
            if (view == null) view = GetComponent<BattlefieldView>();
            bool silent = session.Paused || session.InMenu || session.Sim.Finished;
            for (int i = 0; i < fleet.Length; i++)
            {
                Vehicle v = fleet[i];
                AudioSource a = engines[i];
                Vector3 at;
                float yaw;
                bool driven = !silent && v.Driver >= 0 && view != null && view.TruckAt(i, out at, out yaw);
                if (!driven)
                {
                    if (a.isPlaying) a.Stop();
                    continue;
                }
                view.TruckAt(i, out at, out yaw);
                a.transform.position = at + Vector3.up;
                float speed = Mathf.Clamp01((float)(System.Math.Abs(v.Speed) / Vehicle.MaxSpeed));
                // La grabación ya suena a motor cargado: subirla más de vuelta y media la vuelve chillona.
                a.pitch = recordedEngine ? Mathf.Lerp(0.8f, 1.5f, speed) : Mathf.Lerp(0.8f, 2.1f, speed);
                a.volume = Mathf.Lerp(0.3f, 0.55f, speed) * Level(Bus.Vehicles);
                if (!a.isPlaying) a.Play();
            }
        }

        private void Update()
        {
            if (Time.unscaledTime > nextRoomCheck)
            {
                nextRoomCheck = Time.unscaledTime + 0.25f;
                indoors = session.Sim != null && !session.InMenu && rig.Mode != ViewMode.Free && RoofOver(rig.CameraPosition);
            }
            wind.volume = Mathf.MoveTowards(wind.volume, Prefs.Music * (session.InMenu ? 0.45f : indoors ? 0.1f : 0.32f), Time.unscaledDeltaTime * 0.6f);
            bool wet = session.Sim != null && !session.InMenu && session.Sim.Config.Weather == 2;
            if (wet && !rain.isPlaying) rain.Play();
            rain.volume = Mathf.MoveTowards(rain.volume, !wet ? 0f : Prefs.Effects * (indoors ? 0.22f : 0.6f), Time.unscaledDeltaTime * 0.8f);
            if (rain.isPlaying && !wet && rain.volume <= 0f) rain.Stop();
            Toll();
            Slides();
            WriteTrace();
            float now = session.Sim == null ? 0f : session.Sim.Tick + session.Blend;
            for (int i = later.Count - 1; i >= 0; i--)
            {
                Later l = later[i];
                if (l.Tracked)
                {
                    // Mismo reloj que la animación del arma: el tick de la simulación con su interpolación.
                    if (l.Sim == session.Sim && now < l.Tick) continue;
                    later.RemoveAt(i);
                    if (!StillDue(l)) continue;
                    Soldier who = l.Sim.Soldiers[l.Soldier];
                    if (l.Soldier == rig.Subject()) Own(l.Clip, l.Volume);
                    else At(l.Clip, session.ToWorld(who.X, who.Y) + Vector3.up, l.Volume, Bus.Weapons, 1);
                    continue;
                }
                if (Time.time < l.When) continue;
                if (l.Hills)
                {
                    Note(l.Clip);
                    hills.pitch = Random.Range(0.8f, 1.15f);
                    hills.PlayOneShot(l.Clip, l.Volume * Level(Bus.Weapons) * (indoors ? 0.4f : 1f));
                }
                else if (l.Own) Own(l.Clip, l.Volume, l.Bus);
                else At(l.Clip, l.At, l.Volume, l.Bus);
                later.RemoveAt(i);
            }
            if (Time.unscaledTime > nextChirp)
            {
                // Pájaros en los olivos, solo cuando la batalla deja oírlos.
                nextChirp = Time.unscaledTime + Random.Range(6f, 20f);
                // Tras los tiros callan un buen rato, y dentro de casa no se oyen.
                int burst = indoors || Time.time - lastShotHeard < 12f || (session.Sim != null && session.Paused) ? 0 : Random.Range(1, 4);
                for (int i = 0; i < burst; i++) later.Add(new Later { Clip = i % 2 == 0 ? chirp : chirp2, When = Time.time + i * 0.14f, Volume = Prefs.Music * 0.2f, Own = true, Bus = Bus.Raw });
            }
            UpdateEngines();
            UpdateFireSound();
            UpdateWater();
            NearSteps();
            NearWork();
            if (session.Sim == null || session.Paused || session.InMenu) return;
            int me = rig.Subject();
            if (me < 0 || rig.Mode == ViewMode.Free) return;
            Soldier s = session.Sim.Soldiers[me];
            // Montado no hay pasos: suena el motor.
            if (s.Riding >= 0) return;
            // En el aire no se pisa; al caer suena la caída.
            bool up = session.Sim.Airborne(s);
            if (airborne && !up) Own(StepOn(s, 0), 0.6f, Bus.Actions);
            airborne = up;
            if (up) return;
            stride += (float)s.Speed * Time.deltaTime;
            if (stride < (s.Prone ? 0.8f : 1.7f)) return;
            stride = 0f;
            // Agachado o tumbado se pisa más suave que andando; corriendo, más fuerte.
            Own(StepOn(s, ++steps), s.Speed > 4.0 ? 0.45f : s.Prone ? 0.12f : s.Crouched ? 0.18f : 0.3f, Bus.Actions);
        }

        private bool airborne;
        private int steps;

        /// <summary>Suelo de una casa, calle o plaza empedrada, o campo.</summary>
        private AudioClip StepOn(Soldier s, int take)
        {
            World world = session.Sim.World;
            AudioClip[] takes = s.Prone ? soil : world.Covered(s.X, s.Y) ? floor : world.IsStreet(world.CellAt(s.X, s.Y)) ? stone : soil;
            return takes[(take & 0x7fffffff) % takes.Length];
        }

        /// <summary>
        /// Dónde pega la bala: golpe seco en un muro y sordo en tierra, a menos de 35 m de quien escucha.
        /// Como mucho uno cada 60 ms, con la prioridad más baja: nunca corta un disparo.
        /// </summary>
        private void BulletHit(GameEvent e, Soldier who)
        {
            if (onWall == null || onSoil == null || Time.time < nextImpact) return;
            World field = session.Sim.World;
            if (e.X <= 0.0 || e.Y <= 0.0 || e.X >= field.Width || e.Y >= field.Height) return;
            Vector3 at = session.ToWorld(e.X, e.Y);
            if ((at - rig.CameraPosition).sqrMagnitude > 35f * 35f) return;
            nextImpact = Time.time + 0.06f;
            double dx = e.X - who.X, dy = e.Y - who.Y;
            double length = System.Math.Sqrt(dx * dx + dy * dy);
            if (length < 2.0) return;
            double bx = e.X + dx / length * 0.7, by = e.Y + dy / length * 0.7;
            bool wall = bx > 0.0 && by > 0.0 && bx < field.Width && by < field.Height && field.Covered(bx, by) != field.Covered(e.X, e.Y);
            AudioClip[] takes = wall ? onWall : onSoil;
            At(takes[e.Tick % takes.Length], at + Vector3.up * (wall ? 1.1f : 0.1f), wall ? 0.45f : 0.3f, Bus.Actions, 0);
        }

        private float nextImpact;

        /// <summary>
        /// Pasos de quien anda cerca (16 m), amigo o enemigo: sirven para oír venir a alguien. Como mucho uno cada 70 ms,
        /// agachado casi no se oye y tumbado no se oye.
        /// </summary>
        private void NearSteps()
        {
            if (session.Sim == null || session.Paused || session.InMenu || session.AwaitingDeploy || session.Sim.Finished) return;
            Soldier[] all = session.Sim.Soldiers;
            if (strides.Length != all.Length) strides = new float[all.Length];
            Vector3 ear = rig.CameraPosition;
            int me = rig.Subject();
            double x = ear.x, y = session.Sim.World.Height - ear.z;
            foreach (Soldier s in all)
            {
                if (s.Id == me || !s.Alive || s.Riding >= 0 || s.Prone || s.Speed < 0.6) continue;
                double dx = s.X - x, dy = s.Y - y;
                if (dx * dx + dy * dy > 256.0) continue;
                strides[s.Id] += (float)s.Speed * Time.deltaTime;
                if (strides[s.Id] < 1.7f || Time.time < nextNearStep) continue;
                strides[s.Id] = 0f;
                nextNearStep = Time.time + 0.07f;
                At(StepOn(s, s.Id + (int)(Time.time * 3f)), session.ToWorld(s.X, s.Y), s.Speed > 4.0 ? 0.5f : s.Crouched ? 0.1f : 0.28f, Bus.Actions, 0);
            }
        }
    }
}
