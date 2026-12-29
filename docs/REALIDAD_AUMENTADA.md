# Realidad aumentada: colliders

Escena: `Assets/_Project/Scenes/Centro_RA.unity`. Es `Centro_Planos` con 359 volúmenes más (sillas, personas, pantallas, barandas, mástil, escenario y otros). Muros, vidrios, mesas, puffs, plantas y pilares de visores ya tenían.

- Cada volumen es una caja orientada con el tamaño real del objeto, en el grupo `Colisiones RA` y la capa `ColisionRA` (8).
- La exploración con mouse, el NavMesh y las salas inmersivas ignoran esa capa: el recorrido normal no cambia.
- Desde código: `Physics.Raycast(rayo, out hit, distancia, ColisionRA.Mascara)`.
- Si cambia `Centro_Planos`, volver a generar con `python3 tools/planos/colliders_ra.py`.

## Meta Quest: lo que falta

Equipo elegido: visores Meta Quest. Todo esto se hace con el proyecto abierto en Unity 6000.7.0f1, no a mano sobre los archivos.

1. En Unity Hub, agregar a esta versión el módulo Android con SDK, NDK y OpenJDK.
2. Package Manager: XR Plugin Management, OpenXR, XR Interaction Toolkit y, para ver la sala real, Unity OpenXR: Meta y AR Foundation. Usar la versión que proponga Unity.
3. Project Settings > XR Plug-in Management > Android: OpenXR con el grupo de funciones de Meta Quest.
4. En `Centro_RA`, reemplazar la cámara del recorrido por un XR Origin con controles. El toque y la caminata actuales son para mouse y pantalla táctil.
5. Conectar los rayos de los controles a `ColisionRA.Mascara`.
6. Aligerar: la escena tiene 5,6 millones de triángulos y 54 luces en tiempo real, demasiado para un visor autónomo. Conviene separar por piso o por sala, hornear la luz y simplificar plantas y personas.

Por decidir: maqueta sobre una mesa, objetos a tamaño real en la sala, o recorrido inmersivo (realidad virtual).
