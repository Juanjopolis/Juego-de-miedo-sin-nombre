# De dónde salen los modelos y texturas

Todo es CC0 (dominio público): se puede usar gratis, modificar y publicar, sin obligación de poner créditos.

- `Modelos/PolyHaven`: https://polyhaven.com/models. Cada carpeta tiene el nombre del modelo en la página.
- `Texturas/AmbientCG`: https://ambientcg.com. Cada carpeta tiene el nombre de la textura en la página.
- `Modelos/Generados`: hechos por código en el editor, sin nada bajado: el cuerpo de Luis para el espejo (`Editor/CuerpoLuis.cs`), la cara de la ventana (`Editor/FiguraVentana.cs`) y los sanitarios, la campera del abuelo y la guitarra (`Editor/CasaBuilder.Muebles.cs` y `CasaBuilder.PlantaBaja.cs`, con `Editor/Escultura.cs`).

Los archivos `*_mask_*.png` y `*_Mask.png` los arma `Editor/ModelosReales.cs` juntando brillo, metal y sombra en una sola imagen.

- `Texturas/PolyHaven`: https://polyhaven.com/textures (CC0).
- `Texturas/Propias`: dibujos hechos para este juego (empapelados, alfombras, posters, almanaque). Los genera `Herramientas/dibujos.ps1`.

- `Modelos/Mano`: de MakeHuman (CC0). Detalle de la mano, los sonidos y los videos en `Herramientas/ORIGEN.md`.
