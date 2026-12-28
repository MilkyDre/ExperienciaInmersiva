# Blender — utilería low-poly y hologramas

Los 44 objetos de `Data/props.json` (25 tipos) son modelos low-poly hechos en Blender por un script, a la medida
exacta de cada objeto (unos 7.100 triángulos en total). Los hologramas interactivos (Drake, una guía y el galeón)
también salen de Blender.

## Equipamiento por sala

| Sala | Qué hay |
|---|---|
| 1 Galería holográfica | 3 pedestales con hologramas que despiertan al tocarlos: el corsario Francis Drake, una guía del centro y el galeón Golden Hind (gira). Sin visitante, se encienden solos cada 14 s. Al detenerse, la cámara mira los pedestales. |
| 3 Club de aprendizaje | Aula de inteligencia artificial: 2 puestos con 2 computadores cada uno (con sillas), pantalla interactiva con ruedas y mesa de robots programables. |
| 5 Bahía pirata | Del cofre sale el holograma de Drake (antes, un fantasma de cápsulas). |
| 11 RA y RV | 3 soportes de RV con monitor, busto con visor puesto y mandos; estación de carga con 12 visores; mesa de tablets de RA con marcadores. |
| 12 Taller de creación | 2 bancos de taller, 2 impresoras 3D, cortadora láser cerrada y fresadora CNC de escritorio. |

El estante de libros y las mesas del club se quitaron.

## Cómo se generan

Requisito: Blender 4.5 LTS (`winget install BlenderFoundation.Blender.LTS.4.5`).

```powershell
& "C:\Program Files\Blender Foundation\Blender 4.5\blender.exe" -b --factory-startup --python tools\blender\utileria.py -- "$PWD"
& "C:\Program Files\Blender Foundation\Blender 4.5\blender.exe" -b --factory-startup --python tools\blender\hologramas.py -- "$PWD"
```

Luego, en Unity: **Tools > Centro Innovación > 1 Importar datos (layout.json)** y **4 Generar escena del recorrido (Tour)**.

| Carpeta / archivo | Qué es |
|---|---|
| `Art/Models/Utileria/<tipo>_<ancho>x<fondo>x<alto>.fbx` | Un modelo por cada tipo y medida distinta. Metros, origen al centro del piso. Los que ya no usa ningún objeto se borran solos. |
| `Art/Models/Utileria/utileria.json` | Para cada objeto de `props.json`: qué modelo usa y hacia dónde mira; y la paleta de colores. |
| `Art/Models/Hologramas/holo_*.fbx` | Figuras de los hologramas (una malla, normales suaves para el brillo del borde). |

## Reglas

- **Medidas:** salen de `props.json`, que valida `PropValidator` (P01–P08: dentro de la sala, lejos del recorrido,
  de las puertas —1,1 m las de emergencia— y de los pilares). Si se cambia un tamaño o se agrega un objeto, se vuelve
  a correr el script; si no, Unity avisa y ese objeto queda como caja.
- **Huella completa:** la medida de un objeto incluye lo que lo acompaña (los puestos de computador miden 1,2 m de
  fondo porque incluyen las sillas), para que el validador y los grupos de personas lo respeten.
- **Grupos de personas:** cada sala guiada necesita espacio para un grupo de 6 de pie (ver `PeoplePlanner`). Si una
  sala se llena demasiado, "11 Validar personas" lo avisa (PE04).
- **Frente:** los muebles con frente miran de espaldas al muro más cercano de su sala.
- **Lo que no cambió:** cada objeto conserva el objeto raíz, escala ancho×alto×fondo y `BoxCollider`. De eso
  dependen la maqueta (sala 6), los hologramas (se paran sobre el pedestal o el cofre) y los toques.
- **Materiales:** cada nombre de material del FBX se convierte en `Art/Materials/Util_<nombre>.mat` (URP Lit) con el
  color de la paleta. Los hologramas usan el shader `Inmersivo/Brillo` en modo fantasma.
- **Hologramas:** aparecen y se van en 1,5 s y se quedan 8 s (`ImmersiveSafety`); sin destellos.

## Cambiar un modelo

Cada tipo es una función en `tools/blender/utileria.py` (`puesto_pc(w, d, h)`, `barril(w, d, h)`…) y cada holograma
en `tools/blender/hologramas.py` (`drake()`, `guia()`, `galeon()`), armados con `box`, `cyl`, `seg`, `lathe`,
`blob` y `half_cyl_x`. En Blender: ancho en X, fondo en Y, alto en Z y el frente hacia -Y.

Para reemplazar uno por un modelo hecho a mano: exportarlo como FBX con el mismo nombre de archivo y las mismas
convenciones (metros, origen al centro del piso o a los pies, frente hacia -Y, exportación con *Forward -Z, Up Y* y
*Apply Transform*), y regenerar la escena. Si se vuelve a correr el script, lo sobrescribe.

## Pendiente

- Arquitectura (muros, puertas, ventanas) y personas siguen siendo greybox.
- Las etiquetas de piso del greybox se dibujan encima de la utilería; conviene quitarlas o atenuarlas al pasar a la
  arquitectura definitiva.
- Los textos de las salas 1, 3, 5, 11 y 12 (`room_info.json`) describen el equipamiento nuevo: revisarlos con el
  equipo del CREA.
