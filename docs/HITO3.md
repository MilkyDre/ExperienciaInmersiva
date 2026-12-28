# Hito 3: exploración libre táctil y minimapa

## Estado de verificación (leer primero)

| Parte | Estado |
|---|---|
| `Core`: `GestureRecognizer` (toque, arrastre, pellizco), `MiniMapView` y `RoomLocator`, modo `Free` en `TourFlow` | **Compilado y probado con .NET 8** (`tools/LayoutCheck`): 21 pruebas nuevas, más las de los hitos 1 y 2. |
| `Runtime`: `TouchInputRouter`, `FreeExploreController`, `MiniMap`, cambios en `TourUI` y `TourController` | **Escritos sin Unity: NO compilados ni ejecutados.** Solo revisé la sintaxis. |
| NavMesh | **No probado.** Se hornea al iniciar con los colliders del greybox; si el agente no pasa por alguna puerta, el síntoma es que tocar al otro lado no hace nada. |

Riesgos más probables: API de `NavMeshSurface`/`NavMesh.CreateSettings`, dibujo con `Painter2D` en el minimapa y `panel.Pick` para saber si un toque cae sobre la interfaz.

## Qué hace

- **"Explorar libremente"** (nuevo botón en la pantalla de inicio, junto a "Comenzar recorrido"): fundido a negro y el visitante aparece en la sala más cercana a donde estaba la cámara.
- **Caminar**: tocar el piso (o la base de un muro) lleva al visitante hasta ahí por el NavMesh, con un marcador amarillo en el destino. Velocidad 1,8 m/s.
- **Mirar**: arrastrar con un dedo gira la vista (se "toma el mundo": arrastrar a la derecha gira a la izquierda). Inclinación limitada a −50° / +60°.
- **Acercar**: pellizcar cambia el campo de visión entre 30° y 75°. Con mouse, la rueda.
- **Minimapa** (abajo, centrado): planta con las salas coloreadas por iluminación, el recorrido en amarillo, la sala actual resaltada y el visitante con su dirección. **Tocar una sala del recorrido salta a ella** con fundido. Servicios, núcleos y el exterior no hacen nada.
- Arriba a la derecha, "Volver al inicio". Los toques sobre botones o minimapa nunca mueven la cámara.
- **Inactividad**: 60 s sin uso en cualquier modo vuelve al modo atracción.
- Desde la exploración libre, "Comenzar recorrido" no está visible; se vuelve primero al inicio.

## Archivos nuevos

```
Scripts/Core:    GestureRecognizer.cs  MiniMapView.cs (incluye RoomLocator)   TourFlow.cs (modo Free, evento Blackout)
Scripts/Runtime: TouchInputRouter.cs  FreeExploreController.cs  MiniMap.cs
                 TourUI.cs  TourController.cs  TourCameraRig.cs (SetActive)
Scripts/Editor:  TourSceneBuilder.cs  (agrega FreeExplore y TouchInputRouter)
Scripts/Tests:   FreeExploreTests.cs
Resources/TourUI.uss
tools/LayoutCheck/FreeChecks.cs
```

## Cómo probarlo

**Sin Unity (ya ejecutado):** `dotnet run --project tools/LayoutCheck -- Assets/_Project/Data/layout.json`

**En Unity:**
1. Regenerar la escena: `Tools/Centro Innovación/4 Generar escena del recorrido (Tour)` (ahora incluye la exploración libre).
2. Play, clic en "Explorar libremente". Con mouse: clic = tocar el piso, arrastrar = mirar, rueda = acercar.
3. Probar el minimapa: tocar la sala 4 (barco) y la 9 (pasillo).
4. Con un monitor táctil: probar pellizco de dos dedos y que un dedo apoyado sobre el minimapa no mueva la vista.
5. Test Runner (EditMode): `FreeExploreTests`.

## Decisiones

- **Cambios de modo con la pantalla en negro**: `TourFlow` ahora aplica el modo nuevo recién cuando el fundido llega a negro y avisa con el evento `Blackout`. Ahí el controlador cambia de cámara y coloca al visitante, así que no se ve ningún salto. Este cambio también afecta al recorrido guiado y al modo atracción.
- **Agente angosto**: radio 0,25 m (el humanoide por defecto, 0,5 m, no pasaría por puertas de 0,9–1,1 m).
- **Dos fuentes de entrada**: se ignora el mouse durante 0,5 s después de un toque, porque algunas pantallas infrarrojas también emulan mouse y se duplicarían los toques.
- **Sala 9 vs. sala 0**: en el hall compartido, el minimapa devuelve la sala de menor superficie (la 9 en su carril, la 0 en el resto).

## Pendientes tuyos

- Probar en la pantalla real que el pellizco se siente bien: la sensibilidad (`lookSensitivity` 0,045°/px) y el límite de zoom se ajustan en `FreeExploreController`.
- ¿Prefieres que arrastrar sea "mirar hacia donde arrastro" en vez de "tomar el mundo"? Es un cambio de signo.
- La exploración libre todavía no tiene techo ni sonido: llegan con el Hito 5.
