# Hito 1: proyecto, datos, greybox y validador de ruta

## Estado de verificación (leer primero)

| Parte | Estado |
|---|---|
| `Scripts/Core` (modelo, `LayoutValidator`, `WallPlanner`) | **Compilado y probado** con .NET 8 (`tools/LayoutCheck`): layout válido, 10 pruebas negativas y comprobación de muros OK. |
| `Scripts/Runtime`, `Scripts/Editor`, `Scripts/Tests` | **Escritos sin Unity: NO compilados ni ejecutados.** Pueden traer errores de compilación o de API en la primera apertura. |
| `Packages/manifest.json` | Versiones elegidas por mí (Unity 6 / URP 17 / Cinemachine 3.1); no pude consultar el registro. Si Unity propone otras, acepta las suyas. |
| `ProjectSettings/` | No existe: Unity lo crea al abrir. Por eso `ProjectVersion.txt` no está en el repo. |

## Archivos

```
.gitignore, .gitattributes (Git LFS para binarios)
Packages/manifest.json
Assets/_Project/Data/layout.json         <- FUENTE DE VERDAD (salas, puertas, ruta, pilares)
Assets/_Project/Scripts/Core/            <- sin UnityEngine
    LayoutDto.cs  LayoutValidator.cs  WallPlanner.cs
Assets/_Project/Scripts/Runtime/
    LayoutSpace.cs  RoomData.cs  DoorData.cs  RouteData.cs  RoomMarker.cs  DoorMarker.cs
Assets/_Project/Scripts/Editor/          Menú Tools/Centro Innovación/...
    ProjectSetup.cs  LayoutImporter.cs  RouteValidator.cs  GreyboxBuilder.cs  ProjectPaths.cs
Assets/_Project/Scripts/Tests/           NUnit EditMode
tools/LayoutCheck/                       Runner .NET con el mismo código Core
docs/planta_layout.svg                   Diagrama de la planta generado desde layout.json
```

## Cómo probarlo

**Sin Unity (ya ejecutado aquí):**
```bash
dotnet run --project tools/LayoutCheck -- Assets/_Project/Data/layout.json
```

**En Unity:**
1. Hub: *Add project from disk* sobre esta carpeta, con Unity 6 LTS. (Al instalar Input System, Unity pregunta si activar el nuevo backend: acepta y reinicia.)
2. `Tools > Centro Innovación > 0 Configurar proyecto (URP 4K)`
3. `1 Importar datos (layout.json)` crea `Route.asset`, `Sala_*.asset` y `Puerta_*.asset` y valida.
4. `3 Validar ruta (assets)` debe terminar en **RUTA VÁLIDA** (verde) en la Consola.
5. `2 Generar greybox` crea `Scenes/Greybox.unity` con cámara de planta (norte arriba, Aldunate a la izquierda).
6. Window > General > Test Runner > EditMode.
7. Hacer commit de los `.meta` que genere Unity.

Para cambiar una medida: editar `layout.json` y repetir 1, 3 y 2. No se edita nada a mano en la escena.

## Decisiones de diseño

- **Z del mundo = -Z de planta** (`LayoutSpace`). Unity es de mano izquierda; sin esto la vista cenital saldría espejada (norte abajo). Todo el proyecto debe usar `LayoutSpace.ToWorld`.
- **Entrada y salida son salas** (ids 100 y 101: núcleo de la escalera de Aldunate y núcleo noreste), para que las puertas de entrada/salida sean `DoorData` normales.
- **Ruta única** = el grafo de puertas del recorrido (sin las de emergencia) es exactamente el camino 100→0→1→…→14→101. Cualquier puerta extra es un atajo y el validador la rechaza.
- **Salidas de emergencia** (`E04`–`E08`): cada sala oscura 4–8 tiene una puerta hacia una sala iluminada fuera de su vecindad en la ruta. No cuentan para la ruta.
- **Altura libre 3,25 m provisoria** (corte B-B: 3,50 entre losas, losa de 0,25).

## Cambios respecto de tu tabla

1. **Sala 9** pasa a X 7,0–9,2 × Z 2,2–11,5 (antes Z 4,6–9,2) para poder conectar la sala 8 (puerta a Z 2,4–4,4) con la sala 10.
2. **Colación** recortada a X 5,0–7,0 (+ 7,0–9,2 × 11,5–13,8) para abrir el pasillo de 2,2 m.
3. Las salas 10–12 llegan a Z=13,8 (eje del muro); el greybox las recorta a 13,65.
4. Se agregan servicios/núcleos existentes (id 200–202) para cubrir la planta.

## Pendientes tuyos

- Confirmar la posición real de la puerta de la escalera al hall (`P00`, hoy X≈1,0 según el HTML).
- Los pilares en Z (4,5 y 8,9) están medidos sobre el PDF raster (±0,2 m). Con el DWG se reemplazan en `layout.json`.
- Hay **2 pilares dentro de la sala del barco** (X=35,4; Z=4,5 y 8,9): afectan la pantalla envolvente del hito 4.
- El carril 8→9→10 cruza el hall: necesita mampara o cordón guía para no mezclarse con el flujo 0→1.
- Las salidas de emergencia desembocan en salas 1, 2, 3 y 12; falta confirmar el recorrido de evacuación real y la normativa.
- La oficina existente del plano (X≈1,5–7,0; Z≈9,6–12,0) coincide con la enfermería (según tu HTML "ocupa la oficina existente"); la colación recortada (X 5,0–7,0) solapa su parte este. Confirmar qué se conserva.
