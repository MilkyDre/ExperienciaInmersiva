# Hito 12 — Utilería realista de Poly Haven

Modelos CC0 de [Poly Haven](https://polyhaven.com) (créditos en `Assets/Models/CentroCoquimbo/CREDITOS.md`) junto a la utilería
low-poly de Blender, que se queda en las piezas propias del centro (máquinas del taller, estaciones RV, corales, barco).

- **Descarga:** 27 modelos FBX 2K con texturas JPG/PNG 2K en `Assets/Models/CentroCoquimbo/<id>/`, y 3 texturas
  arquitectónicas en `Assets/Textures/CentroCoquimbo/` (porcelanato `large_grey_tiles`, madera `wooden_panels`,
  concreto `concrete_panels`; Poly Haven no tiene paneles acústicos). Medidas reales en `medidas.json`.
- **Importación (menú 20, `Editor/PropsRealistasBuilder.cs`):** materiales URP/Lit con color, normal, metálico/suavidad
  (R metal, A = 1 − rugosidad) y oclusión; hojas con recorte alfa y doble cara. Un prefab por modelo en
  `Assets/Prefabs/PropsRealistas/`, pivote en el piso, escala real comprobada contra Poly Haven y BoxCollider. Los paquetes con
  varias variantes se separan (pachira a–d, carpeta abierta/cerrada, tres tipos de notas, basurero sin la versión oxidada).
- **Colocación:** en `props.json`, un objeto con `"prefab"` usa ese modelo en vez del de Blender (Blender lo salta) y
  `"y"` es la altura de la base: sobre una mesa o colgando del techo. Las reglas P01–P08 son las mismas; P05 deja pasar lo que
  queda encima de otro objeto o apoyado sobre su cubierta, y P08 revisa que lo colgado no atraviese el techo.

| Sala | Poly Haven |
| --- | --- |
| 0 Recepción | 2 sillones mid-century (reemplazan el banco), planta, 2 lámparas sobre el mostrador |
| 200 Colación | 2 mesas de café con sillas y una planta (sala de servicio, no se ve desde el recorrido) |
| 11 RA/RV | suculenta sobre la mesa de tablets |
| 12 Taller | repisa de acero, caja plástica, lámpara de brazo, caja de cartón, prensa, carro de herramientas, 2 lámparas industriales |
| 13 Muelle | mesa de centro con 2 sillones y una pachira baja |
| 14 Plaza | 2 sillones de panelista (reemplazan las cajas), pachira, notas y carpeta sobre la mesa de mentoría |

El atril del conversatorio, que seguía como caja, ahora es un modelo de Blender (`atril` en `tools/blender/utileria.py`).
Pruebas: `Tests/Hito12Tests.cs`.
