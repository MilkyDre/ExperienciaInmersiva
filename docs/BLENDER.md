# Blender — utilería low-poly

Los 38 objetos de `Data/props.json` (19 tipos) dejaron de ser cajas de color: son modelos low-poly hechos en Blender
por un script, a la medida exacta de cada objeto. En total son unos 4.900 triángulos, casi nada para la GPU.

## Cómo se generan

Requisito: Blender 4.5 LTS (`winget install BlenderFoundation.Blender.LTS.4.5`).

```powershell
& "C:\Program Files\Blender Foundation\Blender 4.5\blender.exe" -b --factory-startup --python tools\blender\utileria.py -- "$PWD"
```

Luego, en Unity: **Tools > Centro Innovación > 4 Generar escena del recorrido (Tour)** (o el menú 1 antes, si cambió `layout.json`).

El script escribe en `Assets/_Project/Art/Models/Utileria/`:

| Archivo | Qué es |
|---|---|
| `<tipo>_<ancho>x<fondo>x<alto>.fbx` | Un modelo por cada tipo y medida distinta (25 en total). Metros, origen al centro del piso. |
| `utileria.json` | Para cada objeto de `props.json`: qué modelo usa y hacia dónde mira; y la paleta de colores. |

## Reglas

- **Medidas:** salen de `props.json`. Si se cambia un tamaño o se agrega un objeto, se vuelve a correr el script; si no,
  Unity avisa ("props.json cambió desde que se generaron los modelos") y ese objeto queda como caja.
- **Frente:** los muebles con frente (mostrador, bancos, gradas, estante, cofre, puestos de juego, sofá, soporte RV,
  banco de taller) miran de espaldas al muro más cercano de su sala. Los demás no tienen frente.
- **Lo que no cambió:** cada objeto sigue teniendo el mismo objeto raíz, escala ancho×alto×fondo y `BoxCollider`
  que antes. De eso dependen la maqueta (sala 6, el relieve va sobre la cubierta a la altura `h`), el fantasma
  del cofre y los toques en barriles y cofre (sala 5).
- **Materiales:** cada nombre de material del FBX (`Madera_clara`, `Metal`, `Pantalla`…) se convierte en un material
  URP Lit del proyecto, `Art/Materials/Util_<nombre>.mat`, con el color de la paleta del script.

## Cambiar un modelo

Cada tipo es una función en `tools/blender/utileria.py` (`mesa(w, d, h)`, `barril(w, d, h)`…) que arma piezas con
`box`, `cyl`, `lathe`, `blob` y `half_cyl_x`. En Blender: ancho en X, fondo en Y, alto en Z y el frente hacia -Y.

Para reemplazar uno por un modelo hecho a mano: exportarlo como FBX con el mismo nombre de archivo, con las mismas
convenciones (metros, origen al centro del piso, frente hacia -Y, exportación con *Forward -Z, Up Y* y
*Apply Transform*), y regenerar la escena. Si se vuelve a correr el script, lo sobrescribe.

## Pendiente

- Arquitectura (muros, puertas, ventanas) y personajes (fantasma del cofre, personas) siguen siendo greybox.
- Las etiquetas de piso del greybox se dibujan encima de la utilería; conviene quitarlas o atenuarlas al pasar a la
  arquitectura definitiva.
