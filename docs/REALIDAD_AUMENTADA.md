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

## Maqueta sobre la mesa (primera versión elegida)

El centro a escala 1:40 (1,26 m de largo), sin techo, un piso a la vez y con la luz pintada en los vértices: unos 85.000 triángulos por piso, un material, sin luces ni texturas.

- **Unity:** `Scenes/Centro_Maqueta.unity`. En Play: arrastrar gira, la rueda cambia el tamaño, la barra espaciadora cambia de piso. Para el visor, llamar a `MaquetaDeMesa.CambiarPiso()` desde el control y hacer agarrable el objeto `Maqueta de mesa` (cada piso ya tiene su collider).
- **Navegador:** `Deliverables/Centro/Maqueta/Maqueta_Centro_de_Innovacion.html`, un solo archivo que funciona sin internet. En Meta Quest aparece "Poner sobre la mesa" si la página se abre desde una dirección https. Gatillo sostenido: mover y girar. Gatillo corto: cambiar de piso. Dos gatillos: cambiar tamaño.

- **Celular (código QR):** la misma página, https://maqueta-centro-innovacion.vercel.app, pide la cámara al abrirse y muestra la maqueta sobre la imagen, donde se apunta (`tools/planos/web/camara.js`). "Fijar aquí" la deja en esa dirección con el giroscopio; no mide desplazamientos, así que al caminar la maqueta acompaña a la persona. En iPhone el permiso de movimiento se pide al primer toque.

Regenerar (necesita los `.npz` de `video/prepara.py`):

```bash
python3 tools/planos/maqueta.py HORNEADO SALIDA alto && python3 tools/planos/maqueta.py HORNEADO SALIDA bajo
python3 tools/planos/maqueta_unity.py SALIDA
npx esbuild tools/planos/web/visor.js --bundle --minify --format=iife --outfile=visor.min.js   # con three instalado
python3 tools/planos/maqueta_web.py SALIDA visor.min.js Maqueta_Centro_de_Innovacion.html
```

Falta probar ambas en un visor real.
