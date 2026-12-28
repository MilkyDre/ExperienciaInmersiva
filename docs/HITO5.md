# Hito 5 — Salas inmersivas y salas iluminadas

Salas 5 a 8 con experiencias táctiles, utilería en las salas iluminadas y luces de techo. Todo se genera desde datos
(`layout.json`, `props.json`) y la lógica probable vive en Core (se prueba con .NET, igual que los hitos anteriores).

## Qué hay

| Sala | Experiencia | Cómo se usa |
|---|---|---|
| 5 Bahía pirata | Ondas de luz en las paredes, monedas que caen de los barriles, fantasma holográfico que sale del cofre | Tocar pared, barril o cofre |
| 6 Maqueta viva | Maqueta blanca con marea (1 ciclo por minuto), botes y luces de ciudad; día/noche | Tocar la maqueta |
| 7 Cielo de Elqui | Cruz del Sur y Orión en el cielorraso; se unen estrellas con el dedo | Apoyar el dedo en una estrella y arrastrar a otra unida |
| 8 Bajo el mar | 36 peces que se alejan del toque; fondo marino con cáusticas | Tocar el piso |

Al llegar a cada sala aparece una pista breve arriba (`TourUI.ShowToast`). En exploración libre los toques que la sala usa **no**
hacen caminar al visitante, y mientras se traza una constelación la cámara no gira.

## Seguridad (regla H09, `ImmersiveSafety`)

Nada parpadea más de 3 veces por segundo: ondas ≤ 1 cada 0,4 s, fantasma entra/sale en 1,5 s, día/noche en 4 s, estrellas guía
respiran a 0,3 Hz, marea de 60 s por ciclo. Máximo 40 monedas vivas. Con "Reducir movimiento" todo va al 35 % de velocidad
(peces, marea, día/noche, fantasma, fase de los shaders).

## Archivos

- Core: `FishSchool`, `SkyCatalog` (constelaciones + juego de trazado), `ImmersiveSafety` (+ `TideModel`, `DayNight`), `PropDto`, `PropValidator` (P01–P08) y `LightPlanner`.
- Runtime (`Runtime/Immersive/`): `RoomInteraction`, `InteractionManager`, `PropTag`, `GlowQuads`, `BahiaPirata`, `MaquetaViva`, `CieloElqui`, `BajoElMar`.
- Shader: `Shaders/InmersivoBrillo.shader` (aditivo; modos disco, anillo, línea, fantasma, cáusticas).
- Editor: `PropsBuilder` (utilería + luces), `ImmersiveBuilder` (salas 5–8), `ApvSetup` (APV por reflexión).
- Datos: `Data/props.json` (38 objetos en 12 salas), `layout.json` con `look`/`lookY` para las salas 5–8.
- Cambios: `TouchInputRouter` (puntero apoyado), `FreeExploreController.Tick(input, tapConsumed, lockLook)`, `TourCameraRig`/`PlaceAtStop` con `lookY`, `TourController.interactions`.

## Cómo probar

1. `Tools/Centro Innovación/4 Generar escena del recorrido (Tour)` (regenera todo, incluida la utilería) o, con la escena abierta, `7 Regenerar utilería y salas inmersivas`.
2. `8 Validar utilería, luces y límites`: debe decir UTILERÍA VÁLIDA.
3. Play → Comenzar recorrido: en cada sala 5–8 la cámara mira hacia el punto de la sala y aparece la pista. Probar cada toque.
4. Explorar libremente: caminar a cada sala (minimapa) y repetir. Probar "Reducir movimiento".
5. Pruebas: Test Runner (EditMode) `Hito5Tests`; en consola `dotnet run --project tools/LayoutCheck -- Assets/_Project/Data/layout.json`.
6. Luz horneada (opcional): `9 Preparar luz horneada (APV)` y luego *Generate Lighting*.

## Decisiones pendientes (suyas)

- **Utilería de salas iluminadas**: son cajas de color como marcador. ¿Ajustamos tipos y tamaños (props.json) o se reemplazan por modelos?
- **Hall (sala 9)**: sigue sin cordón/mampara que guíe el paso 8→9→10; un cordón en X=7,0 bloquearía el flujo 0→1.
- **Fantasma holográfico**: es una figura simple (cápsula + ojos). ¿Se prefiere un pirata modelado?
- **Constelaciones**: dibujos esquemáticos, no cartas astronómicas exactas; confirmar si basta o se quiere más detalle (p. ej. Tres Marías con nombre).
- **Luces**: 31 focos reales; si el rendimiento cae en el mini PC, usar Forward+ o pasar a luz horneada (APV) completa.
- Todo el código de Unity de este hito se escribió sin abrir el Editor: pueden aparecer errores de compilación por revisar.
