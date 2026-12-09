# Hito 2: recorrido guiado, cámara, modo atracción y fichas

## Estado de verificación (leer primero)

| Parte | Estado |
|---|---|
| `Core`: `TourPlanner` (trayectoria), `TourValidator`, `TourFlow` (máquina de estados), `RoomInfoDto` | **Compilado y probado con .NET 8** (`tools/LayoutCheck`): 15 pruebas del recorrido + 3 negativas. |
| `Runtime`: `TourCameraRig`, `TourController`, `TourUI`, `RoomInfoPanel`, `KioskManager` | **Escritos sin Unity: NO compilados ni ejecutados.** Revisada solo la sintaxis. Los riesgos más probables están en la API de **Cinemachine 3** (`CinemachineSplineDolly`, `CinemachineRotationComposer`, `CameraTarget`) y en **UI Toolkit** creado por código. |
| `Editor`: `TourSceneBuilder` | Sin compilar. |

Si algo de Cinemachine no compila, `TourCameraRig.useCinemachine = false` mueve la cámara directamente con la misma trayectoria (hay que comentar el bloque de Cinemachine para que compile).

## Qué hace

- **Trayectoria** (`TourPlanner`): por cada puerta de la ruta, un punto antes, el centro y uno después en línea recta; una parada en el centro de cada sala; luego se suavizan las curvas. Largo: 119,6 m.
- **Modo atracción**: recorre las 15 salas en bucle (1,6 m/s), se detiene 5 s en cada una mostrando su nombre, llega a la salida y reinicia con fundido. Una vuelta dura unos 150 s.
- **Recorrido guiado** (botón "Comenzar recorrido"): ficha de la sala (qué se hace, tecnología, resguardos, edad), barra de progreso "Sala X de 15", `Anterior`, `Siguiente` (en la última dice `Terminar`) y `Volver al inicio`.
- **Reducir movimiento**: botón siempre visible; cambia los vuelos de cámara por fundido a negro.
- **Inactividad**: 60 s sin toques, clics ni teclas en el recorrido guiado vuelve solo al modo atracción. La ficha nunca queda abierta.
- **Interfaz** en UI Toolkit con referencia 4K: botones de 120–170 px de alto y texto de 34–92 px.
- Kiosco básico (`KioskManager`): pantalla completa sin barra, 60 fps, cursor oculto en el build.

## Archivos nuevos

```
Assets/_Project/Data/room_info.json              Fichas de las 15 salas (BORRADOR de contenido)
Assets/_Project/Resources/TourUI.uss, TourTheme.tss
Scripts/Core:    TourPlanner.cs  TourFlow.cs  TourValidator.cs  RoomInfoDto.cs
Scripts/Runtime: TourController.cs  TourCameraRig.cs  TourUI.cs  RoomInfoPanel.cs  KioskManager.cs
Scripts/Editor:  TourSceneBuilder.cs   (GreyboxBuilder ahora expone Populate)
Scripts/Tests:   TourTests.cs
tools/LayoutCheck/TourChecks.cs
```

## Cómo probarlo

**Sin Unity (ya ejecutado):** `dotnet run --project tools/LayoutCheck -- Assets/_Project/Data/layout.json`

**En Unity** (después de los pasos 0 a 3 del Hito 1):
1. `Tools/Centro Innovación/5 Validar recorrido y fichas`: debe decir RUTA VÁLIDA.
2. `Tools/Centro Innovación/4 Generar escena del recorrido (Tour)` crea `Scenes/Tour.unity` y la deja primera en el build.
3. Abrir `Tour` y pulsar **Play**: arranca en modo atracción. Hacer clic en "Comenzar recorrido".
4. Test Runner (EditMode): `TourTests`.
5. Con la ventana Game en 3840×2160 se ve el tamaño real de la interfaz.

## Decisiones

- **La distancia la manda `TourFlow`**; la cámara solo la aplica. Así el comportamiento (paradas, fundidos, inactividad) se prueba sin Unity.
- **Spline con tangentes lineales**: la suavidad viene de Core (corte de esquinas), que es lo que se validó contra muros y pilares (0,25 m de margen a muros, 0,5 m a pilares).
- **Parada de la sala 9** en el pasillo (X 8,1; Z 10,2), no en el hall: el hall se cruza dos veces y la primera pasada confundía la parada. Está en `layout.json` (`hasAnchor`).
- **Ficha visible mientras se vuela** en el modo guiado, con el contenido anterior hasta llegar, para que `Siguiente` siga disponible si se toca dos veces.
- **Las fichas son un borrador**: usé tu brief y los textos de tu HTML. Los "resguardos" son propuestas, no certificaciones.

## Pendientes tuyos

- Revisar los textos de `room_info.json`.
- Con el Input System nuevo: al abrir el proyecto, Unity puede pedir reiniciar para activar el backend de entrada.
- "Explorar libremente" no aparece todavía: llega en el Hito 3 (el botón solo se agrega cuando funcione).
- "Modo calma" (baja luz, sonido y movimiento) queda para el Hito 7; hoy solo existe "Reducir movimiento".
