# Centro según los planos 2026

Escena: `Assets/_Project/Scenes/Centro_Planos.unity`. Es una copia de `Centro_Tour` con la distribución nueva; `Centro_Tour` queda intacta.

En los planos los pisos se llaman **Piso 1** y **Piso -1**. En los nombres internos de Unity el Piso 1 es "Piso 2" (altura 0) y el Piso -1 es "Piso 1" (altura -3,55).

## Qué cambió

| Piso | Espacios |
|---|---|
| Piso -1, lado Aldunate | Recepción inmersiva y maqueta viva · Espacio 1 Bajo el mar · Espacio 2 Sala de constelaciones · Espacio 3 Galería holográfica y arenero · Espacio 4 Muelle pirata y barco |
| Piso -1, lado Melgarejo | Hub de Innovación: escenario, auditorio, descanso, café, mesas de equipo, dos salas de reuniones y recepción |
| Piso 1 | Administración, recepción, recibidor con cuatro pilares de visores, sala de aprendizaje, cowork, corredor, taller de fabricación, sala de innovación y escenario de exposición |

Las experiencias (barco, peces, constelaciones, hologramas, maqueta, bahía pirata) son las mismas: se reubicaron y se agregaron puffs, cojines, sofás y visitantes. La pantalla del barco se adaptó a la sala del plano.

Los muros usan los materiales de `Centro_Tour`: los exteriores van sin revestir, los tabiques nuevos usan `Panel_oscuro` o `Mod_Muro_blanco`, y el fondo de la galería usa `Grafito_exposicion`.

## Al abrir en Unity

1. Abrir `Centro_Planos` y dejar que importe.
2. **Tools › Centro Innovación › 31 Hornear luz del Piso 2 (final)**. El Piso 1 de los planos usa luz horneada y la escena nueva todavía no la tiene. El Piso -1 usa luces en tiempo real.
3. Correr las pruebas `CentroPlanosTests`.

Esta escena se generó fuera del editor. Se revisaron las referencias del archivo, pero falta probarla en Play.

## Ejecutable de Windows

Con Unity cerrado, doble clic en `tools/kiosk/compilar_ejecutable.bat`. Hornea la luz si falta, compila `Builds/CentroInnovacion/CentroInnovacion.exe` y crea `Builds/CentroInnovacion.zip`. Si falla, revisar `Builds/compilacion.log`.

Desde el editor: menú 31 y después **13 Compilar kiosco (Windows 4K)**, que ahora usa `Centro_Planos`.

Para llevarlo a otro equipo hay que copiar la carpeta o el ZIP completos, no solo el `.exe`.

### Si va lento

- Abrir con `Abrir_rapido_1080p.bat` (queda junto al `.exe`) en vez del `.exe`, que usa la resolución nativa de la pantalla.
- Plantas, sillas, mesas y personas se importan con Mesh LOD: a distancia usan menos triángulos. Al abrir el proyecto Unity reimporta esos modelos una vez.

## Volver a generar

```bash
python3 tools/planos/distribucion.py            # escena y mallas
g++ -O3 -march=native -pthread tools/planos/video/gi.cpp -o gi -lembree4
GI=./gi TMPV=/tmp python3 tools/planos/video/prepara.py bajo HORNEADO/bajo.npz 128
GI=./gi TMPV=/tmp python3 tools/planos/video/prepara.py alto HORNEADO/alto.npz 128
python3 tools/planos/recorrido.py HORNEADO      # paradas y trayectoria guiada
python3 tools/planos/video/videos.py 1 HORNEADO SALIDA   # 1, 2 o 3
```

Los videos no son capturas de Unity: los dibuja `tools/planos/video/motor.py` con la geometría, materiales, luces y shaders de esta misma escena. Los colores y brillos pueden variar un poco respecto del editor.
