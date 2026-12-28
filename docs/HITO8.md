# Hito 8 — Acabados, pantallas de pared y conversatorio

Objetivo: que el centro deje de verse como una caja vacía y se vea como un centro de tecnología. Todo sale de datos y de
scripts del Editor (menú 4 lo incluye; el menú 14 lo regenera sobre la escena abierta).

## Qué se agregó

| Pieza | Dónde | Cómo se genera |
| --- | --- | --- |
| 13 pantallas de pared con cartelería digital | 8 salas claras (0, 1, 2, 10, 11, 12, 13, 14) | `Data/screens.json` → `PantallasBuilder` |
| Conversatorio en la plaza Melgarejo | sala 14: 3 filas de gradas, atril, 2 sillas de panelistas y una pantalla de 3,4 m en el muro | `Data/props.json` (se agregó al final) + pantalla S11 |
| Pisos, muros y pilares con textura a escala real | todo el edificio | `AcabadosBuilder` (texturas procedurales, UV en metros) |
| Zócalos oscuros en cada muro | todo el edificio | `AcabadosBuilder` |
| Cielo raso y líneas de luz | salas cerradas (la plaza queda abierta) | `AcabadosBuilder` |
| Respaldos de listones de madera o paneles acústicos y línea de luz bajo cada pantalla | detrás de cada pantalla | `PantallasBuilder` |
| Marca "CREA COQUIMBO" sobre la pantalla de bienvenida | vestíbulo | `PantallasBuilder` |

## Decisiones tomadas (revisar)

- **El espacio vacío es la plaza Melgarejo** (sala 14, 109 m², casi sin objetos). Allí queda el conversatorio. El ágora (sala 2) ya tenía gradas y recibe una pantalla.
- Las pantallas **no van en las salas oscuras** (4 a 8): ahí ya hay proyección en los muros (regla W03).
- Los textos de las pantallas solo dicen lo que ya se sabe (talleres, 12 a 25 años, Plan Campeones). No hay fechas, cupos ni "primer centro" (probado en `Hito8Checks`).
- El cielo raso **no proyecta sombra**, para que la luz de las salas oscuras y claras siga igual que antes.
- Las texturas se generan por código en `Assets/_Project/Art/Textures/Acabados` (sufijo `_v1`; súbelo en `AcabadosBuilder.Ver` para regenerarlas).

## Seguridad

- Cada diapositiva dura 9 s y se mezcla en 1,5 s: el cambio más rápido de brillo es ~0,67 Hz (límite: 3 por segundo).
- Las pantallas no tienen sonido. En modo calma bajan junto con toda la imagen (la exposición del post-proceso).

## Reglas validadas (Core/WallScreens.cs, `tools/LayoutCheck/Hito8Checks.cs`)

W01 sobre muro entero · W02 dentro de su sala · W03 no en salas oscuras · W04 lejos de pilares · W05 lejos de puertas (emergencia 1 m) ·
W06 sin objetos altos delante · W07 tamaño 16:9, entre 0,9 y 4 m, altura 0,7 m a techo−0,25 m · W08 máx. 4 por sala · W09 id único y contenido existente.

## Cómo probar en Unity

1. `git fetch` y `git merge` de la rama; esperar la compilación.
2. Menú `Tools/Centro Innovación/4 Generar escena del recorrido (Tour)` (o el 14 sobre la escena ya abierta).
3. Play: mirar el vestíbulo (pantalla de bienvenida y marca), la galería, las salas de videojuegos, RA/RV y taller, y la plaza con el conversatorio.
4. Si algo se ve oscuro o plano: F3 muestra el rendimiento; las luces de techo están en `LucesTecho`.

## Pendiente / límites

- Escrito sin abrir Unity: puede necesitar ajustes de brillo, tamaño de texto o posición tras la primera revisión visual.
- Las texturas son simples (sin mapas de normales). Para un acabado más rico, reemplazar por materiales PBR reales o generar con Blender.
- La plaza se mantiene sin cielo raso (es "abierta"); confirmar con el levantamiento si tiene techo o vidriado.
