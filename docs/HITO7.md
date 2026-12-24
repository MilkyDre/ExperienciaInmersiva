# Hito 7 — Pulido, modo calma, sonido y kiosco de Windows

## Qué hay

| Tema | Qué hace | Dónde |
|---|---|---|
| Post-proceso | Tonemapping ACES, bloom suave (umbral 1,0, intensidad 0,22). Sin efectos agresivos. | `PolishBuilder` crea `Data/URP/Centro_PostFx.asset` y el volumen global "PostProceso" |
| Modo calma | Botón "Modo calma" (junto a "Reducir movimiento"): luz al 60 % (−0,74 EV, bloom a la mitad), sonido al 50 %, movimiento al 35 % y cámara con fundidos en vez de vuelos. Transición de 2,5 s. Se apaga sola al volver al modo atracción. | `CalmState` (Core), `PolishManager`, `TourUI` |
| Sonido ambiente | Un ambiente por sala (acordes suaves + oleaje/viento), generado por código: no necesita archivos de audio. Fundido de 3 s entre salas. Volumen general 0,5 (máximo 0,6). | `AmbientCatalog` (Core), `AmbientAudio` |
| Prueba 4K | F3 muestra fps y ms; cada 30 s deja en el log promedio, peor 1 % y mínimo. | `PerfProbe` |
| Kiosco | Compila `Builds/CentroInnovacion/CentroInnovacion.exe`: 3840×2160, pantalla completa sin bordes, una sola copia, sigue en segundo plano. | `PolishBuilder.BuildKiosk`, `tools/kiosk/` |

Límites validados con .NET (regla H10): volumen y ambientes acotados, modulación ≤ 0,15 Hz, fundidos ≥ 2,5 s (nada cambia a más de 0,4 veces por segundo).

## Cómo probar

1. `4 Generar escena del recorrido (Tour)` (ya incluye el pulido) o, con la escena abierta, `12 Regenerar pulido`.
2. Play: oír el ambiente al entrar a cada sala (necesita audio en el equipo). Pulsar "Modo calma": la imagen se oscurece suave, el sonido baja y el movimiento se calma; al volver al modo atracción se apaga.
3. F3 para ver fps. Meta: 60 fps a 3840×2160 con render scale 0,75.
4. `13 Compilar kiosco (Windows 4K)` y abrir el .exe.

## Instalar en el mini PC (Windows)

1. Copiar la carpeta `Builds/CentroInnovacion` al mini PC (por ejemplo `C:\Kiosco\`).
2. Resolución del monitor Hikvision en 3840×2160 a 60 Hz (HDMI 2.0) y escala de Windows 100 %.
3. Para que abra solo: en PowerShell, dentro de la carpeta, `powershell -ExecutionPolicy Bypass -File .\instalar_inicio_automatico.ps1` (copiar antes el .ps1 de `tools/kiosk/`).
4. Inicio de sesión automático y sin suspensión de pantalla: Configuración > Energía (nunca suspender) y `netplwiz` para entrar sin contraseña.
5. Táctil: Configuración > Bluetooth y dispositivos > Lápiz y Windows Ink: desactivar gestos de borde; Panel de control > Tableta PC: calibrar. Para impedir que los gestos del sistema salgan de la aplicación, considerar el modo "Acceso asignado" (Kiosk) de Windows.
6. Volumen del sistema al 50 %; el volumen de la aplicación ya está limitado.

## Prueba de 2 horas (4K)

- Dejarlo 2 horas en modo atracción con F3 visible y revisar las líneas `[Rendimiento]` del log (`%USERPROFILE%\AppData\LocalLow\Municipalidad de Coquimbo\Centro de Innovación Coquimbo\Player.log`).
- Meta: promedio ≥ 58 fps y peor 1 % ≥ 40 fps. Si no se logra: bajar `renderScale` a 0,67, desactivar bloom o pasar las luces a luz horneada (APV).
- Revisar que la memoria no crezca entre la primera y la última hora.

## Decisiones pendientes (suyas)

- **Sonido**: es un ambiente sintético simple. ¿Se prefieren grabaciones reales (oleaje, viento, murmullo) o música? Si las entrega, se reemplaza `AmbientAudio`.
- **Modo calma**: ¿se apaga solo al volver al modo atracción (como está) o debe mantenerse?
- **Bloom y ACES**: ajustar a gusto una vez visto en el monitor real (`Centro_PostFx.asset`).
- **Luz horneada (APV)**: pendiente de generar en el Editor (menú 9 + Generate Lighting); mejora la luz de las salas iluminadas y libera GPU.
- Como los hitos 5 y 6, la capa de Unity se escribió sin abrir el Editor y no está compilada: pueden aparecer errores.
