# Hito 4 — Sala del barco (sala 4, "Navega en barco")

Sala oscura de 5,8 × 9,05 m (X 31,4–37,2; Z 0,15–9,2). Entra desde el Club de aprendizaje (puerta P04), sigue a la Bahía pirata (P05) y tiene la salida de emergencia E04 hacia el taller.

## Qué hay
| Pieza | Dónde | Cómo se genera |
|---|---|---|
| Plano de la sala (cubierta, palo mayor, timón, pantalla, huecos) | `Scripts/Core/BarcoPlanner.cs` | Calculado desde `layout.json`; probado con .NET |
| Reglas B01–B09 (pasillos, escalón, pilares, emergencia, parpadeos) | `Scripts/Core/BarcoValidator.cs`, `HelmModel.cs` (`BarcoSafety`) | Se ejecutan al construir y en el menú 5 |
| Timón (ángulo, rumbo, topes, vuelta al centro) | `Scripts/Core/HelmModel.cs` | Sin Unity, con pruebas |
| Shaders del horizonte, agua y cielo | `Shaders/BarcoHorizonte.shader`, `BarcoAgua.shader`, `BarcoEstrellas.shader` | Escritos a mano (HLSL URP) |
| Construcción de la sala | `Scripts/Editor/BarcoBuilder.cs` | Menú `Tools/Centro Innovación/4` (escena completa) o `6` (solo la sala) |
| Experiencia en juego | `Scripts/Runtime/BarcoExperience.cs`, `ShipHelmController.cs`, `HelmWheel.cs` | Se enlaza sola al generar la escena |
| Cámara de la parada | `layout.json` (sala 4: `hasAnchor`, `hasLook`) | La cámara se detiene detrás del timón y mira hacia la proa |

## Cómo se ve la sala
- **Cubierta de madera fija** (casco con popa recta y proa en punta, 3,8 × 2,6 m, 8 cm de alto, con barandas; la popa queda abierta como entrada).
- **Pantalla envolvente en U** (norte, este y sur) a 55 cm de los muros, de 0,10 a 2,90 m de alto. Dibuja un horizonte nocturno: luna con reflejo, estrellas, mar con olas, costa con faro y 5 veleros con luces. Cubre 227° de arco (205° dibujados; ver "Decisiones").
- **Piso de agua animada** con espuma pegada al casco y estela a popa.
- **Cielo estrellado** en el cielorraso con una banda de Vía Láctea.
- **Palo mayor**: forra el pilar existente (35,4; 4,5), con verga, obenques y un farol con luz cálida.
- **Timón**: rueda de 8 rayos en una columna de madera. En la pantalla táctil aparece una rueda grande (620 px) para arrastrarla con un dedo.

## Cómo se maneja el timón
1. Se agarra la rueda con un dedo y se gira. Tope: 270° (3/4 de vuelta) a cada lado.
2. El ángulo de la rueda fija la velocidad con que gira el horizonte: a tope, **8°/s**; con "Reducir movimiento", **2,8°/s**.
3. Al soltar, la rueda vuelve despacio al centro (60°/s) y el barco endereza.
4. Sin manos el horizonte deriva a 0,8°/s; en modo atracción el barco navega solo a 3°/s.
5. El timón aparece solo cuando el visitante está en la sala 4 (recorrido guiado o exploración libre), a la izquierda de la ficha en el recorrido guiado y abajo a la derecha en exploración libre.

## Seguridad
- Nada parpadea más de 3 veces por segundo: el faro da **un pulso suave cada 6 s** (sube en 0,5 s, baja en más de 1 s); las estrellas titilan a 0,35 Hz y con amplitud pequeña.
- Escalón de cubierta ≤ 10 cm; pasillo libre ≥ 0,9 m entre popa y muro, y entre cubierta y pantalla.
- La salida de emergencia E04 tiene un hueco de 24° en la pantalla y su cartel verde fijo.
- Con "Reducir movimiento" toda la animación (olas, estrellas, faro, agua) va al 35 % y la cámara no gira sola hacia la pantalla.

## Cómo probarlo en el Editor
1. Menú `Tools/Centro Innovación/4 Generar escena del recorrido (Tour)` (reconstruye todo, incluida la sala).
2. Revisa la Consola: debe decir `[Barco B06] Pantalla envolvente: 227 grados...` y ningún error `[Barco ...]`. Si dice "No se encontró el shader", hay un error de compilación en `Shaders/` (aparece en rojo en la Consola).
3. Abre `Scenes/Tour.unity`, pulsa Play y "Comenzar recorrido"; avanza con *Siguiente* hasta la sala 4: la cámara se detiene detrás del timón mirando la pantalla, y aparece la rueda. Arrástrala con el mouse (o el dedo).
4. En "Explorar libremente", toca la sala 4 en el minimapa; la rueda aparece abajo a la derecha.
5. Para ver la sala desde arriba: en la ventana Scene, selecciona el objeto `Barco`.
6. Solo la sala (sin rehacer la escena): menú `6 Regenerar sala del barco (escena abierta)`.

Pruebas automáticas: `dotnet run --project tools/LayoutCheck` (sección "Sala del barco (Hito 4)") y la prueba de Unity `BarcoTests`. El dibujo de la planta está en `docs/barco_planta.svg` (se regenera con `BARCO_SVG=docs/barco_planta.svg dotnet run --project tools/LayoutCheck`).

## Decisiones que tomé (por defecto) y necesitan tu OK
1. **Los dos pilares:** el pilar (35,4; 4,5) queda como **palo mayor** del barco; el (35,4; 8,9) queda **detrás de la pantalla**. Es mi propuesta; la otra opción era tapar ambos con la pantalla.
2. **Pantalla de 227°, no 250°:** una pantalla curva de 250° no cabe sin tapar las puertas de entrada (P04, P05) en una sala de 5,8 m de ancho. La pantalla corre por los muros norte, este y sur, y deja libre el muro de entrada. Además tiene un hueco de 24° para la salida de emergencia E04 (205° dibujados).
3. **Cubierta a 8 cm de alto y pasillo de entrada de 1,1 m** entre la popa y el muro, para que pasen niños y adultos sin tropezar.
4. **El timón en la pantalla** es una rueda 2D grande (más cómoda que tocar la rueda 3D). La rueda 3D de la cubierta gira igual, pero es decorativa en el monitor.
5. **Piloto automático:** en modo atracción el barco navega solo, para que la sala se vea viva sin tocar nada.

## Riesgos conocidos (escrito a ciegas, nada se ha compilado en Unity)
- Los shaders son HLSL de URP escrito a mano: si algo no compila, la Consola mostrará el error con número de línea. Pásamelo y lo corrijo.
- La rueda 3D puede girar al revés visto desde la popa: cambia `Visual Sign` a +1 en el objeto `Timon` (componente *Ship Helm Controller*).
- El tamaño de las estrellas del cielorraso y el brillo de la pantalla hay que afinarlos en el monitor 4K real.
- La luz del sol del greybox entra por los techos de las otras salas; en la sala 4 un techo "solo sombra" la bloquea. El resto de las salas se resuelve en el Hito 5 y 7.
