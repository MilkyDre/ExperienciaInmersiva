# Revisión de Centro_Tour en Play

Escena: `Assets/_Project/Scenes/Centro_Tour.unity`. Revisión de las doce salas completada el 23-12-2026 a las 16:56. Game a 3840 × 2160, URP renderScale 1, Unity 6000.7.0f1, Direct3D11, Intel UHD Graphics, i7-12700H y 16 GB de RAM. Son mediciones del Editor, no de un ejecutable final ni una prueba prolongada.

Cada destino tuvo cuatro segundos de estabilización y quince de muestra, con interfaz y animación activas. Se ocultó la interfaz únicamente para capturar. Evidencia: `Logs/CentroTour4K/mediciones.csv`, `equipo.txt`, `estado.txt` y doce PNG originales 4K. `contacto.jpg` reúne las capturas para inspección.

| Piso | Sala | FPS medio | FPS del peor 1 % |
| --- | --- | ---: | ---: |
| 1 Melgarejo | Galería, antes de corregir visibilidad | 33,65 | 19,68 |
| 1 | Bajo el mar | 43,89 | 25,23 |
| 1 | Cielo de Elqui | 31,52 | 22,64 |
| 1 | Maqueta | 38,96 | 25,80 |
| 1 | Bahía pirata | 54,46 | 36,91 |
| 1 | Barco | 49,61 | 34,73 |
| 2 | Ágora | 21,51 | 14,56 |
| 2 | Aprendizaje | 34,25 | 22,87 |
| 2 | Cowork | 27,26 | 20,73 |
| 2 | RV | 27,99 | 19,36 |
| 2 | Videojuegos | 32,13 | 23,77 |
| 2 | Fabricación | 40,38 | 25,99 |

## Hallazgos

Se comprobaron los doce puntos de visita: mobiliario presente, proyecciones de océano y astronomía visibles, materiales de madera y metal diferenciados y niveles de cámara coherentes con las losas. Esto no valida todos los trayectos ni las interacciones táctiles.

La galería desactivaba su aparición automática cuando el visitante estaba dentro, dejando pedestales vacíos. Se añadió `HoloFigure.Present` y su llamada desde `GaleriaHolografica.Tick`: mantiene la presentación durante la visita sin reiniciar el fundido en cada fotograma. La comprobación posterior tiene su propio directorio `Logs/CentroTour4K/GaleriaCorregida`, sin sustituir la pasada completa.

El objetivo visual de las referencias no está alcanzado: peces y personajes simplificados, algunas pantallas sin contenido detallado, luces del techo muy brillantes y falta de acabado fino en las salas. Unity también reduce automáticamente resolución de sombras por capacidad del atlas. No hay 60 FPS estables en este equipo; ágora, cowork y RV requieren optimización. No se ha validado aquí la sincronización labial ni el parpadeo del Drake realista.

Comprobación de la corrección completada el 24-12-2026: los tres hologramas aparecen y permanecen visibles durante la visita. La muestra de galería a 3840 × 2160 y escala 1 dio 42,41 FPS medios y 28,20 FPS en el peor 1 %. No se interpreta la diferencia respecto de la pasada anterior como una mejora de rendimiento: son sesiones distintas y la corrección cambia la visibilidad, no optimiza el renderizador.

## Video explicativo disponible

`Deliverables/Centro/Recorrido_Centro_Innovacion.mp4`: presentación renderizada en Blender, 1920 × 1080, 24 FPS, aproximadamente 2:17, con títulos y subtítulos. Existe una copia 720p y un SRT. Se inspeccionaron fotogramas de las distintas secciones; no es una grabación de esta prueba Play 4K ni demuestra su rendimiento. No se verificó la calidad del audio mediante escucha.
