using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Referencias a todo lo que el director de la noche necesita tocar en la casa.
    /// Las completa solo el armador de la escena (menú Juego → Reconstruir la casa).
    /// </summary>
    public class CasaRefs : MonoBehaviour
    {
        [Header("Jugador")]
        public PlayerController player;
        public PhoneController phone;
        public PlayerCarry carry;
        public NightClock clock;
        public SleepEffects sleep;
        public Weather weather;

        [Header("Pieza de Luis")]
        public Bed bed;
        public LampSwitch lamp;
        public Door luisDoor;
        public LightSwitch luisRoomSwitch;
        public Curtain curtain;
        public CarrySpot mirrorSpot;
        public CarrySpot chairSpot;
        public CarrySpot leakSpot;
        public CarryItem towel;
        public CarryItem clothes;
        public Transform towelFloorPoint;
        public Transform clothesFloorPoint;
        public InteractableHook phoneOnNightstand;
        public InteractableHook luisWindow;
        public Transform luisWindowOutside;
        public Door luisSash;                  // la hoja de la ventana que se abre
        public GameObject leakDrip;     // la gota y el charco
        public GameObject peePuddle;
        public ZoneTrigger peeZone;
        public GameObject socksOnFloor;
        public PiesLuis feet;                  // las piernas vistas desde arriba (escena del pis)
        public SoundProp underBed;             // mirar abajo de la cama
        public ZoneTrigger luisRoomZone;
        public Transform doorwayRunPathA; // la figura pasa corriendo de A a B por el pasillo
        public Transform doorwayRunPathB;
        public GameObject windowHangingFigure; // la "persona colgada" (sólo con sueño)
        public GameObject windowBranch;        // la rama real
        public GameObject catSilhouette;       // Gordito empapado pegado al vidrio

        [Header("Planta alta")]
        public Door bathDoor;
        public Door momDoor;
        public Door momBathDoor;
        public LightSwitch hallSwitch;
        public LightSwitch bathSwitch;
        public ZoneTrigger hallZone;
        public ZoneTrigger momDoorZone;
        public InteractableHook momDoorKnock;
        public GameObject hallSilhouette;
        public Transform momBedPoint;
        public Transform momBathPoint;
        public Curtain momCurtain;
        public Door momSash;
        public GameObject momWindowGlass; // se esconde cuando la ventana está abierta
        public ZoneTrigger momRoomZone;
        public Transform stairsTopPoint;

        [Header("Planta baja")]
        public ZoneTrigger kitchenZone;
        public ZoneTrigger groundZone;
        public LightSwitch kitchenSwitch;
        public LightSwitch livingSwitch;
        public LightSwitch diningSwitch;
        public Door frontDoor;
        public InteractableHook frontDoorHook;
        public Transform guardPoint;
        public GameObject package;
        public InteractableHook tvHook;
        public Renderer tvScreen;
        public Light tvLight;
        public TvScreen tv;
        public Transform tvSpeaker;
        public Transform catOnSofaPoint;
        public InteractableHook sinkHook;
        public Faucet sinkTap;
        public Transform waterGlass;           // el vaso al lado de la bacha ("Agua" es su hijo)
        public GameObject[] shelfBowls;
        public InteractableHook bowlShelfHook;
        public CarryItem bowl;
        public Transform bowlFallPoint;
        public GameObject glassShards;
        public Transform glassBreakPoint;
        public GameObject jacketReal;
        public GameObject jacketMan;
        public Transform jacketPoint;
        public InteractableHook plateHook;
        public GameObject dinnerSet;           // lo que mamá levanta de la mesa
        public CatFlap catFlap;
        public GameObject catThings;           // la gatera y el plato del Gordito (a la mañana no están)
        public InteractableHook momPhoneHook;
        public Transform dinnerSeat;
        public Transform momDinnerSeat;
        public Transform dinnerStand;          // donde queda Luis al pararse de la mesa
        public Transform momStand;
        public Transform sinkStand;            // parado frente a la bacha
        public GameObject dirtyPlate;
        public Transform kitchenBehindPoint;
        public Transform livingStairsPoint;

        [Header("Personajes")]
        public Npc mariana;
        public Npc gordito;
        public Npc guardia;
        public Npc figura;
        public GameObject mujer;

        [Header("Luces generales")]
        public Light[] fillLights;
        public Light morningSun;
    }
}
