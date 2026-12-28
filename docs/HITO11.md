# Hito 11 — Coworking del 3er nivel visto desde el ágora

Idea 10 del "Estudio de casos Hub de innovación y CDT": el coworking es el espacio protagonista de un hub, y el atrio que
conecta los niveles (Innovación UC, Scion) lo deja a la vista. El kiosco no sube al 3er nivel, así que se muestra desde abajo.

- **Patio de luz:** vacío de 2,6 × 3,4 m en el cielo del ágora (sala 2), al oriente de la parada. Al detenerse, la cámara
  mira hacia arriba (punto de mira de la sala 2 en `layout.json`).
- **3er nivel:** losa con canto blanco, baranda de vidrio de 1,1 m con pasamanos, muros, cielo con líneas de luz y una
  lucarna con cielo sobre el vacío. Letrero "COWORKING · NIVEL 3" en el canto, legible desde el ágora.
- **Muebles (Blender):** dos mesas compartidas con notebooks, lámparas y pisos; dos cabinas para llamadas; sofás y jardineras.
  Sólo se ve lo que está cerca del borde del vacío, por eso la primera mesa queda junto a la baranda.
- **Personas:** tres adultos con el mismo `PersonRig` de la gente del recorrido (`Runtime/People/CoworkingGente`): una en la
  baranda que saluda al grupo cuando la cámara se acerca, otra trabajando en la mesa y otra junto a las cabinas.
- El panel de luz del ágora que caía en el vacío se esconde; su foco queda como la luz que baja de la lucarna.
- Nada del 3er nivel proyecta sombra ni tiene collider: la luz y los toques del ágora quedan igual.

Datos en `Assets/_Project/Data/coworking.json`; reglas C01–C06 en `Core/Coworking.cs` (vacío dentro del ágora con 0,6 m de
losa, nunca sobre sala oscura, baranda ≥ 1,05 m, muebles y personas fuera del vacío y sin superponerse). Se construye con
`Editor/CoworkingBuilder.cs` después de los acabados (que recortan el cielo del ágora). Pruebas: `Tests/Hito11Tests.cs`.
