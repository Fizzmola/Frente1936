using System;

namespace Frente.Core
{
    public enum Role { Leader, Rifleman, Support }

    public static class Codes
    {
        private static readonly Role[] Roles = new Role[] { Role.Leader, Role.Rifleman, Role.Support };
        private static readonly BotAction[] Actions = new BotAction[] {
            BotAction.Hold, BotAction.Advance, BotAction.TakeCover, BotAction.Engage,
            BotAction.Suppress, BotAction.Investigate, BotAction.Withdraw
        };

        public static Role Sync(StateCodec c, Role value)
        {
            int index = 0;
            for (int i = 0; i < Roles.Length; i++)
            {
                if (Roles[i] == value) index = i;
            }
            return Roles[Math.Max(0, Math.Min(Roles.Length - 1, c.Whole(index)))];
        }

        public static BotAction Sync(StateCodec c, BotAction value)
        {
            int index = 0;
            for (int i = 0; i < Actions.Length; i++)
            {
                if (Actions[i] == value) index = i;
            }
            return Actions[Math.Max(0, Math.Min(Actions.Length - 1, c.Whole(index)))];
        }
    }

    public enum BotAction { Hold, Advance, TakeCover, Engage, Suppress, Investigate, Withdraw }

    /// <summary>Lo que un controlador pide. Humano, IA y red usan esta misma estructura.</summary>
    public sealed class Intent
    {
        public double MoveX;
        public double MoveY;
        public double LookX = 1.0;
        public double LookY;
        public bool Run;
        public bool Crouch;
        public bool Fire;
        /// <summary>Apuntar: se anda despacio y el arma se estabiliza.</summary>
        public bool Aim;
        public bool Reload;
        public bool Bandage;
        /// <summary>Sanitario: pinchar la jeringuilla al compañero caído que tiene al lado para reanimarlo.</summary>
        public bool Revive;
        /// <summary>Arrastrar al compañero caído que tiene al lado: anda despacio y sin disparar.</summary>
        public bool Drag;
        /// <summary>Cuerpo a tierra: casi no se avanza, pero se ofrece menos blanco y se apunta mejor.</summary>
        public bool Prone;
        /// <summary>Lanzar una granada hacia donde mira, a esta distancia en metros (se limita entre 5 y 30).</summary>
        public bool Throw;
        public double ThrowDistance;
        /// <summary>Rehacer la barricada rota que tiene al lado (solo Apoyo, quieto).</summary>
        public bool Rebuild;
        /// <summary>Subir al camión que tiene al lado o bajar del que ocupa. Es una pulsación.</summary>
        public bool Use;
        /// <summary>Al volante: acelerador (-1 marcha atrás o freno, 1 a fondo) y giro (-1 derecha, 1 izquierda).</summary>
        public double Drive;
        public double Turn;
        /// <summary>F03-032: pasar del arma larga a la pistola o al revés. Es una pulsación.</summary>
        public bool SwitchWeapon;
        /// <summary>Saltar, o franquear el obstáculo bajo que hay delante. Es una pulsación y no se guarda.</summary>
        public bool Jump;
        /// <summary>Revisión 5: el Apoyo deja su caja de munición aquí. Es una pulsación.</summary>
        public bool Supply;
        /// <summary>
        /// P1-04: pendiente de la mira del jugador, en metros que sube por metro que avanza en planta.
        /// Sin ella (IA, entradas antiguas) el disparo no mira la altura, como siempre.
        /// </summary>
        public bool HasAimSlope;
        public double AimSlope;
        /// <summary>Montar o desmontar la ametralladora o el mortero. Es una pulsación.</summary>
        public bool Deploy;
        /// <summary>Mortero: punto del mapa al que se dispara.</summary>
        public bool HasTarget;
        public double TargetX;
        public double TargetY;
        /// <summary>Asomarse sin mover los pies: -1 a la izquierda, 1 a la derecha.</summary>
        public double Lean;
        /// <summary>Contener la respiración mientras apunta quieto.</summary>
        public bool HoldBreath;
        /// <summary>Culatazo. Es una pulsación.</summary>
        public bool Melee;
        /// <summary>Montar un puesto de reaparición y cambiar de asiento: pulsaciones que se gastan en el mismo paso.</summary>
        public bool Rally;
        public bool SwitchSeat;
        /// <summary>Apoyo que pide un oficial y dónde; 0 si ninguno. Se gasta en el mismo paso.</summary>
        public int Call;
        public double CallX;
        public double CallY;

        public void Sync(StateCodec c)
        {
            MoveX = c.Real(MoveX);
            MoveY = c.Real(MoveY);
            LookX = c.Real(LookX);
            LookY = c.Real(LookY);
            Run = c.Flag(Run);
            Crouch = c.Flag(Crouch);
            Prone = c.Flag(Prone);
            Fire = c.Flag(Fire);
            Aim = c.Flag(Aim);
            Reload = c.Flag(Reload);
            if (c.FormatVersion >= 4) Bandage = c.Flag(Bandage);
            if (c.FormatVersion >= 6)
            {
                Throw = c.Flag(Throw);
                ThrowDistance = c.Real(ThrowDistance);
            }
            if (c.FormatVersion >= 8) Rebuild = c.Flag(Rebuild);
            if (c.FormatVersion >= 9)
            {
                Use = c.Flag(Use);
                Drive = c.Real(Drive);
                Turn = c.Real(Turn);
            }
            if (c.FormatVersion >= 11) SwitchWeapon = c.Flag(SwitchWeapon);
            if (c.FormatVersion >= 14) Supply = c.Flag(Supply);
            if (c.FormatVersion >= 17)
            {
                HasAimSlope = c.Flag(HasAimSlope);
                AimSlope = c.Real(AimSlope);
            }
            if (c.FormatVersion >= 19) Revive = c.Flag(Revive);
            if (c.FormatVersion >= 20)
            {
                Deploy = c.Flag(Deploy);
                HasTarget = c.Flag(HasTarget);
                TargetX = c.Real(TargetX);
                TargetY = c.Real(TargetY);
            }
            if (c.FormatVersion >= 22) Drag = c.Flag(Drag);
            if (c.FormatVersion >= 23)
            {
                Lean = c.Real(Lean);
                HoldBreath = c.Flag(HoldBreath);
                Melee = c.Flag(Melee);
            }
        }

        public void Stop()
        {
            MoveX = 0.0;
            MoveY = 0.0;
            Run = false;
            Fire = false;
            Aim = false;
            Reload = false;
            Bandage = false;
            Revive = false;
            Drag = false;
            Prone = false;
            Throw = false;
            Rebuild = false;
            Use = false;
            Drive = 0.0;
            Turn = 0.0;
            SwitchWeapon = false;
            Deploy = false;
            HasTarget = false;
            Lean = 0.0;
            HoldBreath = false;
            Melee = false;
            Rally = false;
            SwitchSeat = false;
            Call = 0;
        }
    }

    /// <summary>Estado autoritativo de un participante. Quién lo controla es un dato aparte.</summary>
    public sealed class Soldier
    {
        /// <summary>Controlador reservado para la IA local.</summary>
        public const int AiController = 0;

        public readonly int Id;
        public readonly int Side;
        public readonly int SquadIndex;
        public readonly int Member;
        /// <summary>Turno de cálculo. Se repite en los dos bandos para que ninguno piense antes.</summary>
        public readonly int Phase;
        public int ControllerId = AiController;
        public Role Role;
        /// <summary>De 0 a 1. Afecta a reacción y precisión, nunca a la información.</summary>
        public double Experience;

        public bool Alive = true;
        public int RespawnTick;
        public double X;
        public double Y;
        public double LookX;
        public double LookY;
        public bool Crouched;
        /// <summary>Tumbado. También cuenta como agachado para ocultarse y cubrirse.</summary>
        public bool Prone;
        public double Speed;
        /// <summary>Salto del jugador: paso en que despegó (sin saltar, muy negativo). No se guarda: dura 0,6 s.</summary>
        public int JumpTick = -1000;
        /// <summary>Velocidad que lleva quien controla una persona, y paso en que empezó a deslizarse.</summary>
        public double VelX;
        public double VelY;
        public int SlideTick = -1000;
        /// <summary>Trepando una tapia: tarda el doble que un salto y ocupa las manos.</summary>
        public bool Climbing;
        /// <summary>P2-07: despegó agachado (Ctrl izq. mantenido). Como JumpTick, no se guarda.</summary>
        public bool JumpCrouched;
        /// <summary>P2-07: paso en que dejó de estar tumbado. Como JumpTick, no se guarda: dura 0,45 s.</summary>
        public int RiseTick = -1000;
        /// <summary>Franqueo en curso: del punto de despegue al de aterrizaje, por encima de un obstáculo bajo.</summary>
        public bool Vaulting;
        public double VaultFromX, VaultFromY, VaultToX, VaultToY;
        public double Health = 100.0;
        public const int BandageDuration = 4 * Simulation.TicksPerSecond;
        public const double BandageRecovery = 70.0;
        /// <summary>Pasos consecutivos de vendaje.</summary>
        public int BandageProgress;
        public int DownedAt = -1;
        /// <summary>Vendas que le quedan en esta vida: cada cura gasta una. El sanitario lleva más.</summary>
        public int Bandages;
        public const int BandagesPerLife = 2;
        public const int MedicBandages = 6;
        /// <summary>Jeringuillas del sanitario para reanimar: una por caído.</summary>
        public int Syringes;
        public const int SyringesPerLife = 3;
        /// <summary>El impacto pendiente de este paso fue en la cabeza: si mata, no se puede reanimar. No se guarda.</summary>
        public bool PendingHead;
        public int MaxBandages { get { return IsMedic ? MedicBandages : BandagesPerLife; } }
        public bool HasBeenRevived;
        /// <summary>El caído al que arrastra, o -1.</summary>
        public int Dragging = -1;
        public bool UsedRevival;
        public int AidUntil;
        public int AidCharges;
        /// <summary>Revisión 5: cartuchos de reserva del arma larga, su máximo y la caja de munición del Apoyo.</summary>
        public int Reserve;
        public int MaxReserve;
        public int AmmoUntil;
        public int AmmoCharges;
        public int AmmoReadyTick;
        /// <summary>Ya le han recogido la munición a este caído (vuelve a false al reaparecer).</summary>
        public bool Looted;
        /// <summary>Revisión 5: material del Ingeniero para rehacer muros y vallas.</summary>
        public int Supplies;
        public double AmmoX;
        public double AmmoY;
        /// <summary>Arma larga vacía y sin reserva.</summary>
        public bool PrimaryDry { get { return (Slot == 0 ? Rounds : OtherRounds) == 0 && Reserve == 0; } }
        public double AidX;
        public double AidY;
        public bool CanBandage { get { return Alive && Health > 0.0 && Health < 60.0 && Bandages > 0; } }
        /// <summary>El sanitario venda más rápido y deja al compañero que atiende casi intacto.</summary>
        public const int MedicDuration = 3 * Simulation.TicksPerSecond;
        public const double MedicRecovery = 100.0;
        /// <summary>A qué distancia puede vendar el sanitario a otro, en metros.</summary>
        public const double MedicReach = 2.0;
        /// <summary>Por debajo de esta vida, un sanitario puede atender a un compañero.</summary>
        public const double MedicThreshold = 85.0;
        /// <summary>A quién está vendando: él mismo o el compañero que atiende. -1 si no venda.</summary>
        public int BandageTarget = -1;
        public bool IsMedic { get { return Kind == Arsenal.Medic; } }
        /// <summary>F03-021: pasos seguidos rehaciendo una barricada, y cuál (-1 ninguna).</summary>
        public int RebuildProgress;
        public int RebuildTarget = -1;
        /// <summary>F03-022: camión y asiento que ocupa, o -1. Montado no anda ni dispara: viaja.</summary>
        public int Riding = -1;
        public int Seat = -1;
        /// <summary>Granadas que le quedan. La clase de asalto lleva dos por vida.</summary>
        public int Grenades;
        public int LastThrowTick = -1000;
        public double Suppression;
        /// <summary>De 0 a 1. Correr cansa; sin aliento no se puede correr. Igual para bots y humanos.</summary>
        public double Fatigue;
        public bool Winded;
        /// <summary>De 0 a 1. Cae con las bajas cercanas y el fuego; se recupera con la escuadra.</summary>
        public double Morale = 0.8;
        /// <summary>Daño de este paso, que se aplica a todos a la vez.</summary>
        public double PendingDamage;
        public int PendingFrom = -1;
        public int NextShotTick;
        public int LastShotTick = -1000;

        public int Kills;
        public int Deaths;

        public readonly Intent Intent = new Intent();
        public readonly Knowledge Knowledge;
        public readonly BotMind Mind = new BotMind();

        public Soldier(int id, int side, int squadIndex, int member, int phase, int population)
        {
            Id = id;
            Side = side;
            SquadIndex = squadIndex;
            Member = member;
            Phase = phase;
            LookX = side == 0 ? 1.0 : -1.0;
            Intent.LookX = LookX;
            Knowledge = new Knowledge(population);
        }

        /// <summary>Cartuchos en el arma.</summary>
        public int Rounds;
        /// <summary>Paso en que termina la recarga; 0 si no está recargando.</summary>
        public int ReloadUntil;
        /// <summary>Estabilidad del arma, de 0 (recién movida) a 1 (bien apuntada).</summary>
        public double Steady;
        /// <summary>Clase: 0 fusilero, 1 apoyo, 2 asalto, 3 sanitario. No cambia aunque reciba el mando.</summary>
        public int Kind;
        /// <summary>Arma larga de su clase.</summary>
        public Weapon Primary;
        /// <summary>F03-032: pistola de reserva, o null si su clase no la lleva.</summary>
        public Weapon Secondary;
        /// <summary>0 el arma larga en la mano; 1 la pistola.</summary>
        public int Slot;
        /// <summary>F03-040: 0 el arma larga de su clase; 1 la alternativa elegida (carabina de palanca o escopeta).</summary>
        public int Variant;
        /// <summary>Cartuchos del arma que no está en la mano.</summary>
        public int OtherRounds;
        /// <summary>Paso del último cambio de arma; -1000 si ninguno.</summary>
        public int SwitchTick = -1000;

        /// <summary>Ametralladora o mortero montados; mientras DeployUntil no sea 0 se está montando o desmontando.</summary>
        public bool Deployed;
        public int DeployUntil;
        /// <summary>Hacia dónde miraba al montar la ametralladora: el centro de su arco.</summary>
        public double ArcX = 1.0;
        public double ArcY;
        /// <summary>Arde hasta este tick, y por culpa de quién.</summary>
        /// <summary>Se está entregando hasta este paso; 0 si no.</summary>
        public int SurrenderUntil;
        public bool Surrendered { get { return SurrenderUntil > 0; } }
        /// <summary>Carácter, de -1 (prudente) a 1 (temerario). Fijo y repetido en los dos bandos: ninguno sale más valiente.</summary>
        public double Temper { get { return (Phase * 7 + 3) % 11 / 5.0 - 1.0; } }

        public int BurnUntil;
        public int BurnFrom = -1;

        /// <summary>Cuánto se asoma ahora, de -1 (izquierda) a 1 (derecha). La cabeza se aparta hasta LeanReach metros.</summary>
        public double Lean;
        public const double LeanReach = 0.55;
        /// <summary>Dónde tiene la cabeza: de ahí mira y dispara. Sin asomarse, sobre los pies.</summary>
        public double EyeX { get { return Lean == 0.0 ? X : X - LookY * Lean * LeanReach; } }
        public double EyeY { get { return Lean == 0.0 ? Y : Y + LookX * Lean * LeanReach; } }
        /// <summary>Aire para contener la respiración, de 0 a 1, y si lo ha agotado.</summary>
        public double Breath = 1.0;
        public bool OutOfBreath;
        /// <summary>La contiene en este paso. No se guarda: se recalcula en cada uno.</summary>
        public bool HoldingBreath;
        public int MeleeTick = -1000;
        /// <summary>Aturdido por una explosión hasta este paso.</summary>
        public int ShockUntil;
        /// <summary>Calor del arma larga, de 0 a 1. Recalentada no dispara hasta enfriarse.</summary>
        public double Heat;
        public bool Overheated;

        /// <summary>Arma en la mano.</summary>
        /// <summary>El arma de la torreta mientras dispara; null el resto del tiempo.</summary>
        internal Weapon Mounted;

        public Weapon Weapon
        {
            get { return Mounted ?? (Slot == 1 && Secondary != null ? Secondary : Primary); }
        }

        public bool HasSidearm
        {
            get { return Secondary != null; }
        }

        public int MagazineSize()
        {
            return Weapon.Rounds;
        }

        /// <summary>Recto, con aire, sin aturdir y con el arma fría.</summary>
        public void Rest()
        {
            Lean = 0.0;
            Breath = 1.0;
            OutOfBreath = false;
            HoldingBreath = false;
            MeleeTick = -1000;
            ShockUntil = 0;
            Heat = 0.0;
            Overheated = false;
            VelX = 0.0;
            VelY = 0.0;
            SlideTick = -1000;
        }

        public void Sync(StateCodec c)
        {
            ControllerId = c.Whole(ControllerId);
            Role = Codes.Sync(c, Role);
            Experience = c.Real(Experience);
            Alive = c.Flag(Alive);
            RespawnTick = c.Whole(RespawnTick);
            X = c.Real(X);
            Y = c.Real(Y);
            LookX = c.Real(LookX);
            LookY = c.Real(LookY);
            Crouched = c.Flag(Crouched);
            Prone = c.Flag(Prone);
            Speed = c.Real(Speed);
            Health = c.Real(Health);
            if (c.FormatVersion >= 4) BandageProgress = c.Whole(BandageProgress);
            if (c.FormatVersion >= 5) BandageTarget = c.Whole(BandageTarget);
            if (c.FormatVersion >= 6)
            {
                Grenades = c.Whole(Grenades);
                LastThrowTick = c.Whole(LastThrowTick);
            }
            if (c.FormatVersion >= 8)
            {
                RebuildProgress = c.Whole(RebuildProgress);
                RebuildTarget = c.Whole(RebuildTarget);
            }
            if (c.FormatVersion >= 9)
            {
                Riding = c.Whole(Riding);
                Seat = c.Whole(Seat);
            }
            Suppression = c.Real(Suppression);
            Fatigue = c.Real(Fatigue);
            Winded = c.Flag(Winded);
            Morale = c.Real(Morale);
            PendingDamage = c.Real(PendingDamage);
            PendingFrom = c.Whole(PendingFrom);
            NextShotTick = c.Whole(NextShotTick);
            LastShotTick = c.Whole(LastShotTick);
            Rounds = c.Whole(Rounds);
            ReloadUntil = c.Whole(ReloadUntil);
            if (c.FormatVersion >= 11)
            {
                Slot = c.Whole(Slot);
                OtherRounds = c.Whole(OtherRounds);
                SwitchTick = c.Whole(SwitchTick);
            }
            else OtherRounds = Secondary != null ? Secondary.Rounds : 0;
            Steady = c.Real(Steady);
            Kills = c.Whole(Kills);
            Deaths = c.Whole(Deaths);
            Intent.Sync(c);
            Knowledge.Sync(c);
            Mind.Sync(c);
            if (c.FormatVersion >= 13)
            {
                DownedAt = c.Whole(DownedAt);
                HasBeenRevived = c.Flag(HasBeenRevived);
                UsedRevival = c.Flag(UsedRevival);
                AidUntil = c.Whole(AidUntil);
                AidCharges = c.Whole(AidCharges);
                AidX = c.Real(AidX);
                AidY = c.Real(AidY);
            }
            if (c.FormatVersion >= 14)
            {
                Reserve = c.Whole(Reserve);
                MaxReserve = c.Whole(MaxReserve);
                AmmoUntil = c.Whole(AmmoUntil);
                AmmoCharges = c.Whole(AmmoCharges);
                AmmoReadyTick = c.Whole(AmmoReadyTick);
                AmmoX = c.Real(AmmoX);
                AmmoY = c.Real(AmmoY);
                Looted = c.Flag(Looted);
            }
            if (c.FormatVersion >= 15) Supplies = c.Whole(Supplies);
            if (c.FormatVersion >= 16) Variant = c.Whole(Variant);
            if (c.FormatVersion >= 20)
            {
                Deployed = c.Flag(Deployed);
                DeployUntil = c.Whole(DeployUntil);
                ArcX = c.Real(ArcX);
                ArcY = c.Real(ArcY);
                BurnUntil = c.Whole(BurnUntil);
                BurnFrom = c.Whole(BurnFrom);
            }
            if (c.FormatVersion >= 21) SurrenderUntil = c.Whole(SurrenderUntil);
            if (c.FormatVersion >= 22) Dragging = c.Whole(Dragging);
            if (c.FormatVersion >= 23)
            {
                Lean = c.Real(Lean);
                Breath = c.Real(Breath);
                OutOfBreath = c.Flag(OutOfBreath);
                MeleeTick = c.Whole(MeleeTick);
                ShockUntil = c.Whole(ShockUntil);
                Heat = c.Real(Heat);
                Overheated = c.Flag(Overheated);
            }
            else if (!c.Writing()) Rest();
            if (c.FormatVersion >= 24)
            {
                VelX = c.Real(VelX);
                VelY = c.Real(VelY);
                SlideTick = c.Whole(SlideTick);
                JumpTick = c.Whole(JumpTick);
                Vaulting = c.Flag(Vaulting);
                Climbing = c.Flag(Climbing);
                VaultFromX = c.Real(VaultFromX);
                VaultFromY = c.Real(VaultFromY);
                VaultToX = c.Real(VaultToX);
                VaultToY = c.Real(VaultToY);
            }
            if (c.FormatVersion >= 19)
            {
                Bandages = c.Whole(Bandages);
                Syringes = c.Whole(Syringes);
            }
            else if (!c.Writing())
            {
                // Partidas de antes de las vendas contadas: el equipo entero, y una jeringuilla menos si ya reanimó.
                Bandages = MaxBandages;
                Syringes = IsMedic ? (UsedRevival ? SyringesPerLife - 1 : SyringesPerLife) : 0;
            }
        }
    }

    /// <summary>Lo que un soldado sabe del adversario. Envejece y puede estar equivocado.</summary>
    public sealed class Knowledge
    {
        public readonly double[] X;
        public readonly double[] Y;
        /// <summary>Momento del último dato; -1 si no sabe nada.</summary>
        public readonly int[] Tick;
        public readonly double[] Confidence;
        public readonly bool[] Visible;
        public readonly int[] SeenSince;
        /// <summary>Cuánto lleva distinguido de cada adversario: al llegar a <see cref="Perception.Recognized"/> lo reconoce.</summary>
        public readonly double[] Sight;
        /// <summary>Última alarma (vio, oyó o le avisaron) y última sospecha, con el sitio aproximado de esta.</summary>
        public int AlarmTick = Quiet;
        public int SuspectTick = Quiet;
        public double SuspectX;
        public double SuspectY;
        /// <summary>Cuándo dará la voz de alarma y sobre quién; 0 si no tiene nada que avisar.</summary>
        public int ShoutTick;
        public int ShoutAbout = -1;
        private const int Quiet = -100000;
        /// <summary>Tiempo que duran la alarma y la sospecha.</summary>
        public const int AlertTicks = 30 * Simulation.TicksPerSecond;

        /// <summary>0 en calma, 1 sospecha, 2 en alarma.</summary>
        public int Alert(int tick)
        {
            return tick - AlarmTick < AlertTicks ? 2 : tick - SuspectTick < AlertTicks ? 1 : 0;
        }

        public void Suspect(double x, double y, int tick)
        {
            SuspectX = x;
            SuspectY = y;
            SuspectTick = tick;
        }

        public Knowledge(int population)
        {
            X = new double[population];
            Y = new double[population];
            Tick = new int[population];
            Confidence = new double[population];
            Visible = new bool[population];
            SeenSince = new int[population];
            Sight = new double[population];
            Clear();
        }

        public void Sync(StateCodec c)
        {
            c.Reals(X);
            c.Reals(Y);
            c.Wholes(Tick);
            c.Reals(Confidence);
            c.Flags(Visible);
            c.Wholes(SeenSince);
            if (c.FormatVersion >= 22)
            {
                c.Reals(Sight);
                AlarmTick = c.Whole(AlarmTick);
                SuspectTick = c.Whole(SuspectTick);
                SuspectX = c.Real(SuspectX);
                SuspectY = c.Real(SuspectY);
                ShoutTick = c.Whole(ShoutTick);
                ShoutAbout = c.Whole(ShoutAbout);
            }
        }

        public void Clear()
        {
            AlarmTick = Quiet;
            SuspectTick = Quiet;
            ShoutTick = 0;
            ShoutAbout = -1;
            for (int i = 0; i < Tick.Length; i++) Forget(i);
        }

        public void Forget(int id)
        {
            Tick[id] = -1;
            Confidence[id] = 0.0;
            Visible[id] = false;
            Sight[id] = 0.0;
        }

        public void Learn(int id, double x, double y, int tick, double confidence)
        {
            X[id] = x;
            Y[id] = y;
            Tick[id] = tick;
            Confidence[id] = confidence;
        }
    }

    /// <summary>Memoria de trabajo de la IA. No forma parte de las reglas del juego.</summary>
    public sealed class BotMind
    {
        public BotAction Action = BotAction.Hold;
        public string Reason = "inicio";
        public int Target = -1;
        public double GoalX;
        public double GoalY;
        public int GoalCell = -1;
        public int[] Path = new int[0];
        public int PathIndex;
        public int RepathTick;
        public int CoverCell = -1;
        public int CoverUntil;
        public double ProgressX;
        public double ProgressY;
        public int ProgressTick;
        /// <summary>P1 · Plaza: en esta decisión ya estaba en su destino. Solo para la métrica; no se guarda.</summary>
        public bool Settled;
        public int ScanTick;
        /// <summary>Momento en que empezó la acción actual: da continuidad a las decisiones.</summary>
        public int ActionSince;
        /// <summary>Hasta cuándo no vuelve a salir a comprobar una posición, ni a cambiar de cobertura sin necesidad.</summary>
        public int CuriousAfter;
        public int CoverAfter;
        /// <summary>Registro de los alrededores tras comprobar un sitio vacío: hasta cuándo, desde dónde y por qué punto va.</summary>
        public int SweepUntil;
        public double SweepX;
        public double SweepY;
        public int SweepStep;
        /// <summary>Perdió la moral y se retira hasta recuperarla.</summary>
        public bool Shaken;
        /// <summary>Solo para medir: en su última decisión saltó bajo amenaza y si la otra mitad le cubría. No se guarda.</summary>
        public bool Bounding;
        public bool BoundCovered;
        /// <summary>Solo para medir: decidió en una calle, y si además estaba amenazado sin nada que le cubriera.</summary>
        public bool InStreet;
        public bool StreetExposed;

        public void Sync(StateCodec c)
        {
            Action = Codes.Sync(c, Action);
            Target = c.Whole(Target);
            GoalX = c.Real(GoalX);
            GoalY = c.Real(GoalY);
            GoalCell = c.Whole(GoalCell);
            Path = c.Path(Path);
            PathIndex = c.Whole(PathIndex);
            RepathTick = c.Whole(RepathTick);
            CoverCell = c.Whole(CoverCell);
            CoverUntil = c.Whole(CoverUntil);
            ProgressX = c.Real(ProgressX);
            ProgressY = c.Real(ProgressY);
            ProgressTick = c.Whole(ProgressTick);
            ScanTick = c.Whole(ScanTick);
            ActionSince = c.Whole(ActionSince);
            Shaken = c.Flag(Shaken);
            if (c.FormatVersion >= 20)
            {
                // Hueco de los antiguos carriles de avance: se conserva para no cambiar el formato.
                c.Real(0.0);
                c.Real(0.0);
                c.Whole(0);
            }
            if (c.FormatVersion >= 21)
            {
                CuriousAfter = c.Whole(CuriousAfter);
                CoverAfter = c.Whole(CoverAfter);
            }
            if (c.FormatVersion >= 22)
            {
                SweepUntil = c.Whole(SweepUntil);
                SweepX = c.Real(SweepX);
                SweepY = c.Real(SweepY);
                SweepStep = c.Whole(SweepStep);
            }
        }

        public void Reset(int tick)
        {
            Action = BotAction.Hold;
            Reason = "incorporación";
            Target = -1;
            GoalCell = -1;
            Path = new int[0];
            PathIndex = 0;
            RepathTick = 0;
            CoverCell = -1;
            CoverUntil = 0;
            CuriousAfter = 0;
            CoverAfter = 0;
            SweepUntil = 0;
            SweepStep = 0;
            ProgressTick = tick;
            ActionSince = tick;
            Shaken = false;
        }
    }
}
