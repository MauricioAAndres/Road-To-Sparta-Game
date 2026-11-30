# Road to Sparta

Juego de acción en tercera persona con estética PS2. Sos el mensajero de Esparta, en el 480 a. C.: luchás en las Termópilas, llevás la carta de Leónidas por los caminos de Grecia y recorrés el Capítulo I a pie o a caballo, con misiones, campamentos persas y bandidos. Se puede jugar solo o en cooperativo online.

Unity **6000.5.10f1** · URP 17.5 (Forward) · Input System 1.20

## Abrir y jugar
1. Poné el proyecto en una **ruta corta**, por ejemplo `C:\Users\<vos>\PROYECTOS\RoadToSpartaGame`. Unity falla con rutas de más de 260 caracteres.
2. Abrilo desde Unity Hub con 6000.5.10f1.
3. Abrí `Assets/_Project/Scenes/Creator.unity` y pulsá Play. Aparecen la portada y el menú principal.

El menú principal tiene: **Prólogo: Las Termópilas**, **Capítulo I** (continuar o empezar de nuevo), **Capítulo II** (todavía cerrado) y **Crear tu hoplita**. Cuando terminás de crear el personaje volvés al menú. Al terminar un capítulo también.

Cada escena solo tiene su bootstrap. Todo lo demás (terreno, ciudades, personajes, música y efectos) se genera por código al pulsar Play.

## La campaña
| Parte | Código | Qué es |
|---|---|---|
| Prólogo: Las Termópilas | `Arena/Prologue.cs` | La batalla en el paso. Leónidas te da la carta. |
| Camino a Esparta | `Arena/Journey.cs`, `MegaraSiege.cs`, `Corinth.cs`, `RoadEvents.cs`, `RoadCamp.cs` | Con la escolta de hoplitas: Tebas, el asedio de Megara, Corinto y Esparta. Encuentros en el camino y acampadas de noche. |
| Capítulo I: El camino a Tebas | `Arena/Chapter1*.cs` | Mapa abierto con 7 misiones, mapa de pergamino (M), cofres, guardado por jugador y caballos. |

Las ciudades (Corinto, Esparta) se generan en la escena `Town` con `Town/TownBuilder.cs`, `CorinthStay.cs` y `CityStay.cs`.

## Multijugador
MULTIJUGADOR en el menú principal (o ESC > MULTIJUGADOR en partida): crear una sala o unirse (misma red o Radmin VPN, puerto 7787 TCP; búsqueda de partidas por UDP 7788). En la sala, el anfitrión elige **Prólogo**, **Camino a Esparta** o **Capítulo I** (hasta 4 jugadores) y entran todos juntos. Al terminar, o con ESC > VOLVER TODOS A LA SALA, vuelven a la sala. Versión de red: **SPARTA-MP1**. Todos tienen que tener la misma versión del juego.

## Controles
| Acción | Teclado/Ratón | Mando (Xbox) |
|---|---|---|
| Mover | WASD | Stick izq. |
| Ataque ligero / fuerte | Clic izq. / Clic der. | X / Y |
| Patada | F | R3 |
| Bloquear | Shift | RB / LB / LT |
| Saltar / trepar | Espacio | A |
| Esquivar | Ctrl izq. | B |
| Interactuar, hablar, montar o bajar del caballo | E | A |
| Galope tendido (sin arma en mano) | Espacio mantenido | L3 |
| Envainar / desenvainar | R | |
| Antorcha | H | |
| Mapa | M | |
| Pausa | Esc | View |

Todas las teclas se pueden cambiar en ESC > CONTROLES.

## Estado de la limpieza
Este repo sale del prototipo *Coliseo PS2* (archivado). El jugador ya no llega al coliseo desde los menús, pero el código del ludus, el entrenamiento, los modos de arena y la tienda sigue en el proyecto. Queda pendiente:
- Sacar el código del coliseo que la campaña no use.

La documentación del motor (esqueleto SOMA, animaciones con MotionBricks, combate, armas y estilo PS2) está en [`Docs/MOTOR_COLISEO.md`](Docs/MOTOR_COLISEO.md).
