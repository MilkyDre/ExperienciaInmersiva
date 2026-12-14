# Hito 6 — Personas animadas

Tres grupos de 4 o 5 niños con una guía adulta recorren la ruta completa y se detienen a hacer algo en cada sala. Son marcadores
de posición (cápsulas articuladas, sin rostro) listos para cambiarse por modelos de Mixamo.

## Cómo funciona

- **Core** (`People.cs`, probado con .NET): `PeopleGenerator` (apariencias), `PeoplePlanner` (calendario y lugares donde se para cada grupo),
  `PeopleSim` (posición de cada persona en cada instante) y `PeopleValidator` (reglas PE01–PE07).
- **Runtime** (`Runtime/People/`): `PeopleManager` (dibuja lo que dice Core), `PersonRig` (cuerpo articulado y animación por código), `PeoplePalette`.
- **Editor**: `PeopleBuilder`, menús `10 Regenerar personas (escena abierta)` y `11 Validar personas`. `4 Generar escena` ya lo incluye.

Los grupos caminan en fila por la misma trayectoria validada de la cámara (a 0,9 m/s, ±0,28 m del eje) y en cada sala se acomodan en
un círculo libre de utilería, muros, puertas y pilares, mirando hacia el punto de la sala. Hacen una actividad según la sala: saludar (0),
señalar (1, 5, 6, 8), escuchar (2, 13), armar (3, 12), sostener el timón (4), mirar el cielo (7), celebrar (10, 11, 14). En el hall (9) solo pasan.
Salen de la escalera, terminan por el núcleo de Melgarejo y desaparecen hasta la próxima vuelta (vuelta de 320 s, grupos escalonados).

## Reglas (validadas)

| Código | Regla |
|---|---|
| PE01 | 1 guía y 4 o 5 niños por grupo |
| PE02 | Variedad: estaturas distintas (≥ 0,3 m entre niños), ≥ 3 pieles, ≥ 3 colores de pelo, ropa distinta; la guía es más alta |
| PE03 | Nadie atraviesa muros ni utilería (cada 0,25 s durante dos vueltas) |
| PE04 | Hay lugar libre para el grupo en cada sala donde se detiene |
| PE05 | Dos personas de grupos distintos nunca quedan a menos de 0,45 m (incluye el cruce del hall) |
| PE06 | Camina a ≤ 1,2 m/s y se queda ≥ 8 s en cada sala |
| PE07 | Ningún salto: velocidad máxima 2,0 m/s (en curvas cerradas el lado exterior va más rápido) |

Con "Reducir movimiento" el tiempo de la gente corre al 35 %. Quien queda a menos de 0,7 m de la cámara se oculta (para que nadie atraviese la lente).

## Cómo probar

1. Menú `4 Generar escena del recorrido (Tour)` (o `10` con la escena abierta) y `11 Validar personas`.
2. Play → recorrido guiado: ver a los grupos caminar, detenerse y hacer su actividad; probar exploración libre y "Reducir movimiento".
3. `dotnet run --project tools/LayoutCheck -- Assets/_Project/Data/layout.json` y el Test Runner (`Hito6Tests`).

## Decisiones (suyas)

- **Caminan por la trayectoria validada, no por NavMesh.** Así no hay agentes atascados en puertas de 0,9–1,1 m y el calendario es predecible. Si se quiere NavMesh de verdad (esquivar al visitante en exploración libre), es un cambio acotado en `PersonRig`/`PeopleManager`.
- En el **barco** el grupo cabe justo en la cubierta (3,8 m de largo): quedan apretados alrededor del timón. Si se agranda la cubierta, se acomodan solos.
- ¿Más grupos o menos? `PeopleManager.groups` (3 por defecto).
- ¿Modelos de Mixamo? Indicar cuáles y se reemplaza `PersonRig`; las apariencias (estatura, piel, pelo, ropa) ya están en `PersonLook`.
- La gente de relleno no tiene rostro (no hay caras caricaturescas); no tiene colliders.
- Como el Hito 5, la capa de Unity se escribió sin abrir el Editor y puede tener errores de compilación por revisar.
