# Drake: revisión V3

Archivos en `Assets/_Project/Art/Models/DrakeOriginal/V3/`. Se conservan V1 y V2.

- `Drake_Estudio_V3.blend`: modelo editable y materiales de estudio.
- `Drake_Holograma_V3.blend`: emisión cian, líneas de proyección y controles faciales.
- Los PNG muestran rostro, cuerpo, mandíbula y parpadeo. Son renders de inspección de 1000 × 1000.
- `pruebas_faciales.json` comprueba que los controles deforman las mallas evaluadas; no certifica realismo ni calidad de producción.

Cambios: frente más corta, pómulos y surcos más definidos, barba más larga, bigote más denso, unión revisada entre cara y párpados, ala de sombrero más elevada, cuello abierto, solapas, alamares y superficies de ropa interpoladas con pliegues menos regulares.

Reproducir los fotogramas 1–240 en Blender para la demostración facial. El objeto `DRAKE_Facial_Controls` mantiene mandíbula, formas de boca y parpadeo independiente. Silenciar la acción de demostración antes de editar manualmente las propiedades. `viseme_M` sigue siendo el reposo, sin deformación adicional.

**El aspecto continúa siendo estilizado y no alcanza la referencia realista solicitada.** Los párpados y la boca requieren refinamiento anatómico. El material holográfico conserva superficies opacas y no reproduce todavía todos los efectos de la referencia. No hay voz, sincronización automática con audio, rig corporal completo ni sustitución del personaje en Unity. Esta revisión no se ha probado en Play o a 4K.

Generador: `tools/blender/drake_v3.py`. Verificación: ejecutar `tools/blender/verify_drake.py` con los argumentos `-- RAIZ_DEL_PROYECTO V3` en Blender 4.5.
