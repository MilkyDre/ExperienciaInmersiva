# Salas modernas del piso 2

Si se vuelve a generar la escena con el menú 27, se pierden los muebles modernos y la luz. Para reponerlos, en este orden:

1. Menú 28: detalle del centro.
2. Menú 29: mobiliario moderno y terminaciones (`MobiliarioModernoBuilder.cs`).
3. Menú 31: horneado final de la luz (unos 6 minutos). El menú 30 es un borrador de 1 minuto.

- Los modelos salen de `tools/blender/mobiliario_moderno.py` y las texturas de `tools/blender/texturas_modernas.py`. Las pantallas de la recepción y la sala de exposiciones salen de `tools/blender/texturas_exposicion.py`.
- Todo lo que se mueva o agregue en el piso 2 necesita volver a hornear; el piso 1 usa luces en tiempo real.
- `CalidadAdaptativa` baja la resolución interna de 0,75 hasta 0,50 si el equipo no sostiene 55 fps.

## Recepción y sala de exposiciones

- El recorrido tiene 14 paradas: parte en la **recepción** (sala 0, acceso Aldunate), baja a las experiencias inmersivas, sube a las salas de innovación y termina en la **sala de exposiciones** (sala 13, nave de Melgarejo).
- El orden se cambia en la lista `Salas` de `CentroTourBuilder.cs`; después hay que usar el menú 29 (que también escribe las fichas) y ajustar `CentroTests.cs`.
- El público, los panelistas y la recepcionista son figuras genéricas modeladas por código (`persona_*`), no personas reales.
- Los textos de las pantallas son de ejemplo y no indican horarios ni actividades confirmadas.
