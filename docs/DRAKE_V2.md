# Drake original: segunda iteración en Blender

Esta versión continúa siendo un prototipo estilizado. **No alcanza el realismo del personaje de la referencia aportada por el usuario.** No debe presentarse como un personaje terminado ni como validado en Unity a 4K.

## Archivos

En `Assets/_Project/Art/Models/DrakeOriginal/V2/`:

- `Drake_Realista_V2.blend`: archivo de trabajo con materiales de piel, lino, lana, cuero y latón. El nombre del archivo no certifica calidad fotorrealista.
- `Drake_Holograma_V2.blend`: mismo modelo y controles, con emisión cian y modulación de líneas. Conserva superficies opacas para mantener volumen.
- `rostro_neutro.png`, `mandibula_abierta.png`, `parpadeo_cerrado.png`, `cuerpo_completo.png`: renders de inspección.
- `holograma_neutro.png`, `holograma_habla.png`, `holograma_parpadeo.png`: estados de inspección con material holográfico.
- `validacion.json`: inventario de geometría y controles.
- `pruebas_faciales.json`: resultado de comprobar deformaciones evaluadas, generado por `tools/blender/verify_drake.py`.

## Controles

Abrir el archivo holográfico y reproducir los fotogramas 1–240, a 30 fps. La demostración recorre los controles de boca y después cierra ambos ojos. Seleccionar `DRAKE_Facial_Controls` para consultar sus propiedades personalizadas.

`jawOpen` gira la mandíbula y acompaña mentón, barba, labio inferior, dientes inferiores y lengua. `viseme_A`, `E`, `I`, `O`, `U`, `F` son aproximaciones de articulación; `viseme_M` corresponde al reposo cerrado y no añade deformación. `BlinkLeft` y `BlinkRight` controlan cada párpado. Valores entre 0 y 1. Para poses manuales, silenciar la acción de demostración para que no sobrescriba las propiedades.

No hay sincronización automática con audio ni voz incorporada. No hay esqueleto corporal completo. Los controles son drivers y shape keys de Blender; no se ha sustituido el holograma estático de la escena Unity ni exportado esta revisión como un personaje animado para Unity. Los materiales procedurales requieren adaptación o baking para ese motor.

## Cambios y límites visuales

Cabeza con superficie continua y contorno interpolado; nariz, mejillas y pliegues integrados; boca con interior y dentición; párpados deformables; barba agrupada para acompañar la mandíbula; abrigo con faldones, bandolera y ribetes; ala de tricornio. La imagen del usuario orienta vestuario y silueta, pero no se ha proyectado sobre una figura ni usado como textura.

Faltan escultura anatómica fina, una topología facial de producción, texturas pintadas y un trabajo de cabello y ropa que alcance la referencia. También falta optimizar y validar el personaje dentro del motor. Los renders de inspección son de 1000 × 1000, no una prueba de rendimiento 4K.

Generación reproducible: `tools/blender/drake_refined.py`, ejecutado con Blender 4.5 en segundo plano y la raíz del proyecto como argumento tras `--`. La primera versión permanece disponible en la carpeta superior.
