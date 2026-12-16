# Revisión de Play y salida 4K

Prueba completada el 15 de diciembre de 2026, 16:45:53, hora local. Resultado: todavía no aprobado como experiencia realista a 60 fps estables.

Equipo: i7-12700H, Intel UHD Graphics, 16 GB RAM, Direct3D 11, Unity 6000.7.0f1. Game: 3840 × 2160; escala interna 0,75 (2880 × 1620, reescalado). Se midió dentro del editor, con otras aplicaciones abiertas; no es una prueba del ejecutable ni de 4K nativo.

Ocho muestras de 15 segundos, precedidas por 4 segundos de estabilización, dieron promedios de 54,03 a 57,44 fps. El peor 1 % dio entre 11,46 y 25,69 fps. No se alcanzan 60 fps estables. Estas muestras cortas no prueban estabilidad prolongada.

## Hallazgos visuales

- Recepción: portátil, papelería, plantas y sillones cargan y muestran texturas. Los objetos observados descansan sobre sus superficies.
- El mobiliario aporta detalle, pero las paredes quedan demasiado oscuras frente a las cubiertas iluminadas. Falta equilibrar luz indirecta y luz directa.
- Se observan bordes escalonados en sombras y elementos finos, incluso con salida 4K.
- Los rótulos de planificación se veían durante Play: se corrigió su ocultación al iniciar el recorrido; la captura posterior de recepción ya no los muestra.
- Se limitó a nivel medio la resolución de sombras de las seis luces de trabajo para reducir presión sobre el atlas. No se atribuye una mejora cuantificada de rendimiento a este cambio.
- Las capturas automáticas no garantizan encuadres útiles de cada destino: la captura etiquetada sala 12 muestra principalmente un pasillo y una pantalla. No debe tratarse como inspección completa del mobiliario del taller. La revisión manual previa sí permitió observar parte del taller.

## Evidencia y pendientes

Mediciones y metadatos originales: `Temp/RoomReview4K/mediciones.csv` y `equipo.txt`. Capturas: `Temp/RoomReview4K/sala-*.png`. Son archivos temporales y Unity puede eliminarlos.

Antes de aprobar: equilibrar iluminación interior, revisar sombras a escala real, corregir/verificar los encuadres automáticos y medir el ejecutable en el equipo final del kiosco. La prueba actual confirma ejecución a salida 4K, no realismo terminado ni rendimiento de 60 fps.
