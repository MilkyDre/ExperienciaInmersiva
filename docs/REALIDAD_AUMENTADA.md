# Realidad aumentada: colliders

Escena: `Assets/_Project/Scenes/Centro_RA.unity`. Es `Centro_Planos` con 359 volúmenes más (sillas, personas, pantallas, barandas, mástil, escenario y otros). Muros, vidrios, mesas, puffs, plantas y pilares de visores ya tenían.

- Cada volumen es una caja orientada con el tamaño real del objeto, en el grupo `Colisiones RA` y la capa `ColisionRA` (8).
- La exploración con mouse, el NavMesh y las salas inmersivas ignoran esa capa: el recorrido normal no cambia.
- Desde código: `Physics.Raycast(rayo, out hit, distancia, ColisionRA.Mascara)`.
- Si cambia `Centro_Planos`, volver a generar con `python3 tools/planos/colliders_ra.py`.

Pendiente: elegir el equipo (visor o celular) e instalar su SDK. Aquí solo está la base física.
