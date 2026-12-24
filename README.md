# Experiencia Inmersiva

Tour 3D interactivo del Centro de Innovación de Coquimbo (Unity).

El recorrido inicia con los tres grupos de visitantes ya distribuidos por el centro,
manteniendo sus trayectorias y pausas. Las personas tienen gestos desfasados,
movimientos suaves de cabeza y respiración, manos, calzado y credenciales para adultos.
Estos cambios se aplican al pulsar Play en `Assets/_Project/Scenes/Tour.unity`, sin regenerar la escena.
Los personajes siguen siendo procedurales y estilizados.

Las salas incorporan 17 piezas adicionales de Poly Haven en recepción, galería,
ágora, club de aprendizaje, juegos, RV, taller, muelle y plaza: mesas auxiliares,
estanterías, asiento, taburete, portátil, carpetas, bloc de notas, herramientas y plantas.
El piso de las salas claras usa porcelanato PBR y los pilares, hormigón PBR.
Seis focos de trabajo aportan sombras suaves: luz cálida en recepción y neutra
en las mesas de aprendizaje, RV y taller. Las salas oscuras conservan su iluminación inmersiva.
Los cambios están guardados en `Tour.unity` y en los generadores de la escena.
La compilación y las reglas de circulación están verificadas; la apariencia y el coste
de las sombras a 4K requieren revisión en Play en el equipo del kiosco.
