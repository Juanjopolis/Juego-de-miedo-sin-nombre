# De dónde salen los sonidos, los videos y la mano

## Sonidos (`Assets/_Juego/Resources/Sonidos`, no se suben al repositorio)
Se arman con `Herramientas/sonidos/armar.py` mezclando grabaciones reales:
- **Sonniss GameAudioGDC** (https://sonniss.com/gameaudiogdc, copia en archive.org). Uso libre en juegos, también comerciales, sin obligación de créditos. **No se pueden volver a publicar los sonidos sueltos**, y este repositorio es público: por eso la carpeta queda afuera. El detalle de cada archivo está en `sonidos/sonidos_origen.tsv`.
- **VSCO 2 Community Edition** (https://github.com/sgossner/VSCO-2-CE), instrumentos de orquesta, CC0. Toda la música del juego está armada con esas notas.
- **LibriVox** (https://librivox.org), lecturas en dominio público: las voces provisorias, tapadas para que no se entiendan. Se van cuando graben los actores.

Para rearmarlos: en una carpeta vacía, `lista.txt` y los índices de archive.org, después `baja.py`, `vsco.py`, `voces.py` y `armar.py <carpeta> <salida>`.
**Conviene guardar una copia de la carpeta `Sonidos` aparte**: si se pierde la compu, el repositorio no la tiene.

## Videos del celular (`Assets/_Juego/Resources/Videos`)
De Wikimedia Commons, todos CC0. Los recorta `Herramientas/videos.py`.
- clip_1: Moomin1.webm
- clip_2: Three orange kittens following their mother.webm
- clip_3: Howling Husky Dog.webm
- clip_4: Drilling a gear wheel on a turning machine.WebM
- clip_5: Red fox playing with prey in yard, Charlton MA 2025-12-26.webm
- clip_6: Black cat begging the food movement - 20260928 105002.webm
- clip_7: Préparation des brochettes dans un restaurant japonais à Lyon.webm

Los nombres de usuario y los textos de esos videos en el juego son inventados.

## La mano (`Assets/_Juego/Modelos/Mano`)
Cuerpo base de MakeHuman (https://github.com/makehumancommunity/makehuman), CC0. `Herramientas/mano/mano.py` recorta la mano, la hace agarrar el celular y pinta la piel.

## Personajes
- **Mariana:** cuerpo, ropa, pelo, cejas, pestañas y ojos de MakeHuman (https://github.com/makehumancommunity/makehuman y sus asset packs, CC0). `Herramientas/personajes/mariana.py`.
- **Gordito:** gato "Tuxedo Cat" de Mint (https://mint.gg/free-3d-models/tuxedo-cat, CC0), pasado a .obj con `glb2obj.py` y engordado con `gordo.py`.
