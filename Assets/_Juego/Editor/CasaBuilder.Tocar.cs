using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Todo lo que se puede mirar o tocar porque sí, con lo que dice Luis. Para agregar algo alcanza con una línea más:
    /// dónde está, qué tan grande es la zona para apuntarle, el cartel y las frases (las va diciendo una por vez).
    /// </summary>
    public static partial class CasaBuilder
    {
        static SoundProp Prop(Transform g, string name, Vector3 center, Vector3 size, string prompt, float wait, params string[] lines)
        {
            var go = new GameObject("Mirar_" + name);
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            var p = go.AddComponent<SoundProp>();
            p.clip = ""; p.prompt = prompt; p.wait = wait; p.lines = lines;
            return p;
        }

        static SoundProp Noisy(SoundProp p, string clip, float volume) { p.clip = clip; p.volume = volume; return p; }

        static void BuildTouchables()
        {
            var g = Group("Cosas_Para_Tocar");
            Vector3 V(float x, float y, float z) => new(x, y, z);

            // ---- Pieza de Luis
            Prop(g, "Foto_Abuelo", V(2.78f, UP + 1.68f, 0.14f), V(0.24f, 0.28f, 0.22f), "Mirar la foto del abuelo", 1.5f,
                "Mi abuelo. El único que se quedaba despierto conmigo cuando tenía miedo.", "\"Lo que no ves, no te ve\", me decía.", "Siempre me miró medio raro desde esta foto.");
            Prop(g, "Poster_Banda", V(0.62f, UP + 1.78f, 0.03f), V(0.6f, 0.85f, 0.06f), "Mirar el póster", 1.5f, "Algún día voy a tocar así. Bueno, la mitad de así.", "Mamá dice que los de la banda parecen muertos. Ese es el chiste, ma.");
            Prop(g, "Poster_Juego", V(1.42f, UP + 1.72f, 0.03f), V(0.5f, 0.66f, 0.06f), "Mirar el póster", 1.5f, "Tiago se lo terminó en un día. Yo todavía no pasé del segundo jefe.");
            Prop(g, "Poster_Pelicula", V(0.03f, UP + 1.72f, 0.82f), V(0.06f, 0.7f, 0.5f), "Mirar el póster", 1.5f, "No la vi. Lo compré porque quedaba bien.", "De noche no me gusta tanto este póster.");
            Noisy(Prop(g, "Dardos", V(3.5f, UP + 1.7f, 3.3f), V(0.14f, 0.46f, 0.46f), "Tirar un dardo", 2f, "Triple veinte. Nadie me vio, pero fue triple veinte.", "Ese pegó en la pared. Mamá no se tiene que enterar."), "golpe_solo", 0.06f);
            Prop(g, "Pelota", V(0.24f, UP + 0.14f, 2.62f), V(0.3f, 0.3f, 0.3f), "Tocar la pelota", 1.5f, "Está pinchada desde el verano.", "El abuelo me la firmó. Se borró casi toda la firma.");
            Noisy(Prop(g, "Mochila", V(1.6f, UP + 0.24f, 2.97f), V(0.36f, 0.46f, 0.34f), "Revisar la mochila", 2f, "Tengo que pasar lo de Biología. Mañana.", "Un alfajor aplastado y ninguna lapicera. Perfecto."), "tela", 0.5f);
            Noisy(Prop(g, "Amplificador", V(2.4f, UP + 0.24f, 0.2f), V(0.44f, 0.5f, 0.3f), "Tocar una perilla del ampli", 2f, "A esta hora, en volumen cero.", "Si lo prendo, mamá me mata. Y los vecinos la ayudan."), "interruptor", 0.5f);
            Prop(g, "Cassette", V(3.28f, UP + 1.7f, 0.14f), V(0.24f, 0.2f, 0.2f), "Mirar el pasacasete", 2f, "Era del abuelo. Tiene un casete adentro que no me animo a escuchar.", "Juro que la última vez la cinta estaba del otro lado.");
            Prop(g, "Compu", V(3.22f, UP + 1.06f, 1.45f), V(0.2f, 0.36f, 0.6f), "Mirar la compu", 2f, "No sé por qué no anda. Nadie sabe por qué no anda.", "Tres vidas y ninguna alcanza.").noPowerLine = "Sin luz no hay compu. Y no guardé nada.";
            Prop(g, "Figurita", V(3.2f, UP + 0.82f, 1.0f), V(0.16f, 0.16f, 0.16f), "Mirar el muñequito", 1.5f, "Mi amuleto. Me ayuda a programar.", "Vos sí que no te asustás con nada.");
            Prop(g, "Postales", V(3.48f, UP + 1.42f, 1.0f), V(0.1f, 0.4f, 0.4f), "Mirar las postales", 1.5f, "Postales de los viajes del abuelo. Siempre terminaban igual: \"cuidá a tu madre\".");
            Prop(g, "Estante", V(1.2f, UP + 1.0f, 3.46f), V(0.9f, 0.9f, 0.12f), "Mirar el mueble", 2f, "Los libros de la primaria. Tendría que tirarlos.", "Acá guardo todo lo que no sé dónde guardar.");

            // ---- Pasillo y escalera
            Prop(g, "Cuadro_Pasillo", V(8.6f, UP + 1.65f, 5.37f), V(0.5f, 0.6f, 0.08f), "Mirar el cuadro", 1.5f, "Las vacaciones en la costa. Mamá se ríe. Hace mucho que no la veo reírse así.", "Al fondo, en la playa, hay alguien parado. Nunca supimos quién era.");
            int step = 0;
            foreach (var (z, a, b) in new[] { (8.25f, "Mis viejos, cuando se casaron.", "Mamá no la saca, pero tampoco la mira."), (7.55f, "Yo, recién nacido. Feo, feo.", "Atrás se ve al abuelo, en la puerta."), (6.85f, "El abuelo y la abuela, acá en el living.", "Esta casa ya era vieja cuando la compraron."), (6.2f, "Toda la familia en Navidad.", "Somos siete en la foto. Yo siempre cuento seis.") })
                Prop(g, "Foto_Escalera_" + ++step, V(6.03f, 1.55f + (9f - z) * UP / 3.6f, z), V(0.06f, 0.42f, 0.4f), "Mirar la foto", 1.5f, a, b);

            // ---- Pieza de mamá
            Prop(g, "Perfume", V(6.12f, UP + 1.0f, 0.3f), V(0.22f, 0.16f, 0.14f), "Oler el perfume de mamá", 2f, "Olor a mamá cuando sale.", "Este olor lo siento a veces en mi pieza. A la noche.");
            Prop(g, "Valija", V(9.5f, UP + 2.3f, 2.48f), V(0.6f, 0.42f, 0.66f), "Mirar la valija", 2f, "La valija de los viajes. Hace años que no va a ningún lado.");
            Prop(g, "Foto_Mama", V(6.0f, UP + 0.66f, 1.62f), V(0.2f, 0.24f, 0.2f), "Mirar la foto", 1.5f, "Estamos mamá, el abuelo y yo.", "Es la única foto donde salimos los tres.");
            Prop(g, "Cuadro_Mama", V(7.6f, UP + 1.6f, 3.9f), V(0.5f, 0.64f, 0.08f), "Mirar el cuadro", 1.5f, "Lo pintó la abuela. Dicen que tardó un año.");

            // ---- Cocina
            Prop(g, "Dibujo_Heladera", V(0.79f, 1.12f, 4.53f), V(0.05f, 0.24f, 0.32f), "Mirar el dibujo", 1.5f, "Lo hice en primer grado, con el abuelo.", "Hay alguien atrás, pintado de negro. No me acuerdo de haberlo dibujado.");
            Prop(g, "Lista_Super", V(0.79f, 1.63f, 4.56f), V(0.05f, 0.2f, 0.16f), "Leer la lista", 1.5f, "La lista del súper. Siempre nos olvidamos de las pilas.");
            Prop(g, "Almanaque", V(4.9f, 1.95f, 3.06f), V(0.08f, 0.45f, 0.32f), "Mirar el almanaque", 1.5f, "14 de diciembre. Diez días para Nochebuena.", "Mamá tachó el día antes de que termine.");
            Prop(g, "Calefon", V(1.12f, 1.66f, 0.24f), V(0.36f, 0.6f, 0.08f), "Mirar el calefón", 2f, "El piloto está prendido. Bien.", "Cuando se apaga solo, mamá dice que es el viento. Adentro de la cocina.");
            Prop(g, "Lavarropas", V(4.3f, 0.45f, 1.75f), V(0.08f, 0.8f, 0.6f), "Mirar el lavarropas", 2f, "Alguien lo dejó lleno. Huele a humedad.", "Siempre se come una media. Una sola.");
            Noisy(Prop(g, "Mate", V(0.42f, 0.86f, 3.08f), V(0.3f, 0.22f, 0.2f), "Tomar un mate", 2.5f, "Frío y lavado. Un asco.", "Si tomo mate ahora no duermo hasta el jueves."), "trago", 0.35f);

            // ---- Comedor
            Noisy(Prop(g, "Vitrina", V(5.62f, 1.2f, 1.95f), V(0.08f, 1.4f, 1.5f), "Mirar la vitrina", 2f, "La vajilla de la abuela. No se toca ni en Navidad.", "Mi reflejo en el vidrio. Se mueve un poquito tarde. Es el sueño."), "loza", 0.3f);
            Prop(g, "Caballo", V(6.14f, 1.0f, 4.7f), V(0.26f, 0.32f, 0.24f), "Tocar el caballo", 1.5f, "El caballito de bronce. De chico lo hacía galopar por toda la mesa.");
            Prop(g, "Cuadro_Comedor", V(6.55f, 1.68f, 4.9f), V(0.64f, 0.8f, 0.08f), "Mirar el cuadro", 1.5f, "Flores. Todos los cuadros de esta casa son de flores o de gente que ya no está.");

            // ---- Living
            Prop(g, "Cuadro_Hogar", V(5.5f, 1.98f, 8.1f), V(0.1f, 0.8f, 0.7f), "Mirar el cuadro", 1.5f, "Mi abuelo lo compró en San Telmo. Juraba que los ojos te seguían.", "Cuando era chico lo daba vuelta para poder dormir la siesta acá.", "No me mires así.");
            Prop(g, "Foto_Repisa", V(5.56f, 1.42f, 8.46f), V(0.2f, 0.26f, 0.2f), "Mirar la foto de mi abuelo", 1.5f, "Mi abuelo, en esa misma mecedora. La foto la saqué yo.", "Lo extraño. Él sí me creía.");
            Noisy(Prop(g, "Reloj_Repisa", V(5.56f, 1.44f, 8.1f), V(0.2f, 0.28f, 0.32f), "Darle cuerda al reloj", 6f, "Siempre atrasa. O la noche adelanta.", "Nadie le da cuerda nunca. Y anda igual."), "reloj", 0.5f);
            Prop(g, "Hogar", V(5.4f, 0.4f, 8.1f), V(0.1f, 0.6f, 0.6f), "Mirar el hogar", 2f, "Las cenizas están tibias. Pero hoy no lo prendimos.", "De acá viene ese ruido cuando hay viento. Del caño. Seguro.");
            Prop(g, "Biblioteca", V(5.48f, 0.95f, 6.45f), V(0.1f, 1.1f, 1.0f), "Mirar los libros", 1.5f, "La enciclopedia del abuelo. Llega hasta la M.", "\"Trastornos del sueño\". Este es de mamá.", "Hay uno sin título. Mejor lo dejo.");
            Noisy(Prop(g, "Reloj_De_Pie", V(7.68f, 1.2f, 7.35f), V(0.14f, 1.8f, 0.56f), "Tocar el reloj de pie", 13f, "Uh, no, no, no. Shhh.", "Basta, que se despierta mamá."), "reloj_campana", 0.4f);
            Prop(g, "Cajonera", V(9.5f, 0.98f, 8.5f), V(0.3f, 0.3f, 0.24f), "Mirar la foto", 1.5f, "Mamá a los quince. Igual a mí, pero con mejor pelo.");
            Noisy(Prop(g, "Llaves", V(8.45f, 0.82f, 10.72f), V(0.22f, 0.14f, 0.22f), "Tocar las llaves", 1.5f, "Las llaves de casa. Hay una que no sé de dónde es."), "picaporte", 0.4f);
            Prop(g, "Botas", V(9.45f, 0.2f, 10.72f), V(0.34f, 0.4f, 0.3f), "Mirar las botas", 1.5f, "Las botas de lluvia del abuelo. Tienen barro fresco.");
            Noisy(Prop(g, "Regalos", V(1.0f, 0.16f, 10.02f), V(0.5f, 0.32f, 0.4f), "Sacudir un regalo", 2f, "Este es para mí. Suena a medias. Siempre son medias.", "Este no tiene nombre. ¿Quién lo puso?"), "tela", 0.5f);
            Prop(g, "Arbolito", V(0.75f, 1.0f, 10.2f), V(0.7f, 1.2f, 0.7f), "Mirar el arbolito", 1.5f, "Lo armamos el ocho, como siempre. La estrella la puse yo.", "Parpadea cuando quiere.").noPowerLine = "Apagado da un poco de cosa.";
            Noisy(Prop(g, "Termica", V(5.35f, 1.75f, 10.88f), V(0.34f, 0.5f, 0.14f), "Mirar la térmica", 2f, "La térmica. No entiendo nada, pero está todo para arriba."), "interruptor", 0.4f).noPowerLine = "Está todo para arriba. El corte es de afuera.";

            // La mecedora se hamaca de verdad
            var chair = GameObject.Find("Mecedora");
            foreach (var t in chair.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            var rock = Noisy(Prop(g, "Mecedora", V(4.55f, 0.6f, 10.2f), V(0.6f, 1.0f, 0.8f), "Empujar la mecedora", 5f, "La mecedora de la abuela. Cruje igual que cuando se sentaba ella.", "A veces la encuentro moviéndose sola. La ventana, dice mamá.", "Ya está. Quedate quieta."), "crujido", 0.5f);
            rock.part = chair.transform; rock.swing = new Vector3(9f, 0, 0); rock.swingSeconds = 7f; rock.swingSpeed = 3.4f;
            Debug.Log("[Batch] Cosas para tocar: " + g.childCount);
        }
    }
}
