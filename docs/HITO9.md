# Hito 9 — Ideas del estudio de casos (hub de innovación / CDT)

Fuente: "Estudio de casos Hub de innovación y CDT" (referentes UC, INES, PCH, IzQ, Cashmere, Eguía y propuestas 1 y 2
para el edificio Aldunate–Melgarejo). Se tomaron tres ideas que mejoran salas que ya existían, sin agregar salas.

| Idea del estudio | Qué se hizo | Dónde | Datos / código |
| --- | --- | --- | --- |
| Laboratorio con paños vidriados hacia la circulación (PCH, Cashmere, propuesta 1) | Ventanal de 3,6 m entre el taller de creación y la plaza Melgarejo (antepecho 0,9 m, dintel 2,4 m) | muro x = 40,2 (salas 12 y 14) | `layout.json` → `windows` · `WallPlanner` (tipo `glass`) · `GreyboxBuilder.Ventanal` |
| … y verlo desde la circulación | El pasillo de la sala 9 no colinda con el taller, así que al fondo tiene una pantalla que muestra el taller **en vivo** con una cámara fija | sala 9, muro z = 11,5 (pantalla S14) | `screens.json` (`taller_en_vivo`) · `PantallasBuilder.EnVivo` · `Runtime/Screens/VentanaEnVivo` |
| Showroom junto al acceso (Eguía, propuesta 1) | Vitrina de proyectos con vidrio en el hall: adelanto del muelle de exhibición | sala 0, junto al muro sur | `props.json` (`vitrina`) · `tools/blender/utileria.py` |
| Muros curvos que separan sin cerrar (INES) | Mampara curva entre el hall y el carril de la sala 9 (lo pedía la nota del layout) y dos mamparas que arman cubículos de RV | salas 0 y 11 | `props.json` (`muro_curvo`) · `utileria.py` |

Se movieron dos pantallas que quedaban sobre el ventanal: S09 (taller) al muro norte del taller y S13 (plaza) al muro norte de la plaza.

## Texturas de Poly Haven

`Madera_clara` (Oak Veneer 01), `Madera_oscura` (Dark Wood) y el relieve del fieltro de las mamparas (Polar Fleece) son texturas
PBR CC0 de https://polyhaven.com, en `Art/Textures/PolyHaven` (ver `CREDITOS.md`). Los modelos de Blender ahora traen UV en metros,
así que la escala es real. Se aplican en `PropsBuilder.ApplyPolyHaven`.

## Reglas nuevas

V01 ventanal sobre el muro que separa sus dos salas · V02 medidas (antepecho ≥ 0,6 m, dintel ≤ cielo − 0,3 m) · V03 lejos de pilares ·
V04 no se monta sobre una puerta · V05 nunca hacia una sala oscura. El antepecho sigue siendo muro en planta: la ruta, las personas y la
cámara lo tratan como muro cerrado. Las pantallas no se cuelgan del vidrio (W01). Pruebas: `Tests/Hito9Tests.cs`.

## Decisiones y límites

- El club de aprendizaje (sala 3) no recibió muro curvo: no queda espacio libre sin romper el lugar del grupo (PE04) ni el paso al recorrido.
- La cámara en vivo solo dibuja cuando la cámara del recorrido está a menos de 16 m de la pantalla; imagen sin sonido.
- Se corrigió un choque heredado del Hito 8: las 3 filas de gradas de la plaza quedaban a 0,05 m exactos (P05); ahora miden 0,84 m de fondo.
- `tools/LayoutCheck` (.NET) no tiene aún su `Hito9Checks`: en este equipo no hay `dotnet`; las pruebas quedaron en Unity.
