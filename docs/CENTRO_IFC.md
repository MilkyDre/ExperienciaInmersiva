# Centro basado en el IFC

La escena actual del recorrido es `Assets/_Project/Scenes/Centro_Tour.unity`. `Centro_IFC.unity` se conserva como base del edificio y `Tour.unity` como versión anterior. Las instrucciones geométricas y menús siguientes describen la base IFC; no regenerar esa base sobre el recorrido actual.

El modelo suministrado, `2.Centro de Innovacion_IFC.ifc`, contiene 455 elementos geométricos importados. Una anotación sin geometría de superficie no se convirtió. Las mallas conservan los identificadores IFC; `Assets/_Project/Art/Models/CentroIFC/inventory.json` registra tipos, niveles, límites, errores y SHA-256 del archivo fuente.

Conversión en metros: Unity X = IFC X + 24,85; Unity Y = IFC Z; Unity Z = −(IFC Y + 6,52). No se modificaron los muros ni las escaleras del edificio fuente.

## Distribución

- Piso 1, nivel inferior de Melgarejo (−3,55 m), confirmado por el usuario: galería holográfica y arenero, astronomía, océano, maqueta, bahía pirata y navegación.
- Piso 2, planta inmediatamente superior: ágora/conversatorio, aprendizaje e innovación y cowork a 0,00 m; videojuegos, RV y fabricación en el sector de losa a +0,60 m.
- Los restantes niveles del IFC se conservan como geometría del edificio, sin programa de salas asignado.

El tabique central del piso inferior se conserva sin abrir una puerta inventada. Los botones de visita realizan traslados virtuales. No equivalen a comprobar un itinerario físico accesible ni una evacuación.

## Uso y regeneración

Abrir la escena y pulsar Play. WASD permite caminar; el botón derecho gira la vista. Los botones seleccionan sala y piso.

- Menú 23: construye una escena nueva desde las mallas IFC y el mobiliario de `Tour.unity`.
- Menú 25: aplica encuadres, acabados, separación de la maqueta respecto del pilar, cowork y reconexión de las experiencias. Guarda la escena.
- Menú 24, en Play con Game a 3840 × 2160: recorre los 12 destinos, mide 5 segundos por destino tras 3 segundos de estabilización y captura imágenes. La escala de render se fuerza a 1 durante la medición y luego se restaura.

Las nuevas revisiones se escriben en `Logs/IFC/Play4K`, fuera de la carpeta temporal que Unity elimina al cerrar. `estado.txt` indica si la pasada actual terminó. No es una prueba prolongada de rendimiento ni una validación arquitectónica.

## Estado de la pasada visual del 23 de diciembre

La escena guardada corresponde al 21 de diciembre: distribución por pisos, maqueta separada del pilar, puestos de cowork y experiencias reconectadas. La última prueba de esa escena recorrió 12 destinos a 3840 × 2160 y escala 1, con medias por destino entre 35,22 y 52,66 FPS. No se observaron caídas bajo las losas en los puntos revisados. Las capturas originales estaban en Temp y ya no están disponibles tras el cierre de Unity.

Tras activar la licencia, el 23 de diciembre se compiló y aplicó el menú 26: remapeo de pantallas de portátiles, fondo de galería, acabados y macetero del cowork, cielo oscuro del nivel inferior e iluminación según piso y distancia. `Centro_IFC.unity` se guardó a las 10:56. Posteriormente se creó `Centro_Tour.unity`, con interfaz, navegación y ajustes propios de orientación y distribución; es la versión actual y no debe sustituirse ejecutando de nuevo el menú 26. La revisión de esa versión usa el menú 21 y guarda mediciones y capturas en `Logs/CentroTour4K`.

## Alcance visual

Esta escena implementa la redistribución del mobiliario y de las experiencias sobre el edificio real. Los hologramas y las proyecciones todavía utilizan los recursos existentes del proyecto; no tienen aún el acabado fotorrealista de las imágenes de referencia. El Drake de Blender con controles faciales no está integrado en esta escena. La sincronización labial con voz no se ha validado aquí.
