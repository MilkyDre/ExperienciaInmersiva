# Dirección visual de los espacios

Referencias aportadas por el usuario el 17 de diciembre de 2026. Son el objetivo de aspecto, equipamiento e iluminación, no capturas del proyecto ni evidencia de resultados alcanzados. Sus textos ilustrativos no son contenido editorial aprobado. Las imágenes se conservan en `docs/referencias/espacios/`, fuera de Assets, para evitar importarlas como texturas de las salas.

| Referencia | Sala del proyecto | Aspecto a reproducir |
| --- | --- | --- |
| [Galería](referencias/espacios/01-galeria-holografica.jpeg) | 1: Galería holográfica y arenero RA | Muros oscuros legibles, focos cálidos, pedestales cilíndricos con aro luminoso, figuras cian con volumen, arenero con estructura y proyector, butaca y pantallas. |
| [Astronomía](referencias/espacios/02-cielo-elqui.jpeg) | 7: Cielo de Elqui | Proyección estelar continua en techo, paneles grandes, estaciones inclinadas, esfera y modelo astronómico, constelaciones en suelo y luz de circulación tenue. |
| [Realidad virtual](referencias/espacios/03-realidad-virtual.jpeg) | 11: Realidad aumentada y virtual | Sala clara de trabajo, plafones, moqueta, vitrina de visores y carga, mostrador, estaciones delimitadas, sensores y almacenamiento. No reproducir oscuridad de las salas inmersivas aquí. |
| [Navegación](referencias/espacios/04-navegacion.jpeg) | 4: Navega en barco | Cubierta de madera, barandillas, timón, mástil y cabos, farol cálido, mar y cielo envolventes con horizonte continuo, consola lateral. |
| [Ágora](referencias/espacios/05-agora.jpeg) | 2: Ágora; apoyo en 14: Plaza | Madera cálida, escenario, asientos, mesas de trabajo, pantallas grandes, vegetación, luminarias y estructura técnica visibles. Mantener el patio de luz existente y los recorridos. |
| [Océano](referencias/espacios/06-bajo-el-mar.jpeg) | 8: Bajo el mar | Proyección submarina a escala de pared y suelo, peces y caústicas, corales físicos, proyectores y estructura técnica; puertas libres y reconocibles. |

## Criterios comunes de implementación y revisión

- Construir volúmenes y mobiliario tridimensionales con medidas creíbles. Una imagen aplicada a una pared no sustituye el espacio.
- Separar luz de trabajo, luz de circulación, focos de exposición y luz de las proyecciones. Conservar lectura de superficies y sombras sin sobreexponer pantallas.
- Usar materiales de madera, metal, tejido y pavimento con escala, rugosidad y detalle coherentes; evitar superficies uniformes con apariencia plástica.
- Incorporar equipamiento funcional: soportes, cableado ordenado, carcasas, estanterías, asientos y señalética legible.
- Mantener puertas, rutas y estaciones accesibles dentro de las dimensiones de `Assets/_Project/Data/layout.json`; las referencias no autorizan cambiar el plano a ciegas.
- Distribuir visitantes según actividades y capacidad del espacio. Su presencia no sustituye el trabajo de arquitectura, mobiliario e iluminación.
- Revisar cada sala desde su entrada, su punto de recorrido y un acercamiento a la interacción. La validación final debe hacerse en Unity Play, indicando resolución de salida, escala de render y rendimiento medido. Un render de Blender o estas referencias no prueban funcionamiento en 4K.

## Diferencias detectadas en el proyecto

La sala 11 figura actualmente como `semioscura` en `layout.json`, mientras que su referencia pide iluminación clara. Cielo de Elqui y Bajo el mar ya tienen componentes de interacción, pero deben revisarse la cobertura de las proyecciones y el equipamiento. La galería aún usa una malla estática de holograma; Drake V3 no está integrado como personaje facial animado. El modelo de Drake permanece pendiente de alcanzar el acabado solicitado.

Este documento fija el objetivo visual. No certifica que las escenas hayan sido modificadas o que cumplan las referencias.
