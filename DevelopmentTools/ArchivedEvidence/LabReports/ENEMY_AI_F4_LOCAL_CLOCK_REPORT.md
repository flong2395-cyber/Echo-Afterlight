# F4.4-A — auditoría del contrato temporal

**GO_ENEMY_LOCAL_CLOCK_KEEP_AS_IS**, limitado a conservación y protección del contrato existente. Auditoría estática; no se ejecutaron Unity ni pruebas. `main`, HEAD `b4df214c5a9dfdc9496812984f975dabefaa32d5`, índice vacío. Único cambio previo: `Assets/Scenes/Prologue.unity`, EXCLUDE, SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`. TargetMemory, Perception y SpatialQueries sin diff frente a HEAD.

## API y ciclo de vida

`Assets/Scripts/Gameplay/IDamageable.cs` contiene `internal sealed EnemyLocalClock`. Su API accesible a consumidores del ensamblado es `Initialize()`, `Refresh()`, `SetTimeScale(float)`, `time`, `unscaledTime`, `fixedDeltaTime`, `unscaledDeltaTime`. Cada instancia posee `localTimeScale` inicial 1, acumuladores escalado/no escalado, muestras anteriores y bandera de inicialización. No existe almacenamiento estático ni reloj global propio.

`Initialize` copia `UnityEngine.Time.time` y `UnityEngine.Time.unscaledTime`, inicializa muestras y **conserva la escala**. `Refresh` inicializa si hace falta; si no, acumula los incrementos globales no negativos multiplicados por la escala local. `SetTimeScale` primero refresca y después limita el mínimo a 0; no limita superiormente ni altera `UnityEngine.Time.timeScale`. `fixedDeltaTime` = fijo global escalado × factor local; `unscaledDeltaTime` = delta global no escalado × factor local. Los nombres `time` y `unscaledTime` en controladores con alias `Time` son propiedades locales, no lecturas directas de Unity. Cero congela ambos acumuladores mientras se refresca; restaurar 1 no reinicia el acumulador. El avance depende de `Refresh`; si deja de llamarse, la siguiente llamada acumula el intervalo transcurrido bajo el factor entonces aplicado. Desactivación y restauración dependen del consumidor. Las escalas no finitas y cambios de `UnityEngine.Time.timeScale` no están caracterizados dinámicamente.

## Inventario de controladores y fuentes

Clasificación: LOCAL_CLOCK = reloj propio; GLOBAL_SCALED_TIME = Unity scaled; GLOBAL_UNSCALED_TIME = Unity unscaled; PHYSICS_STEP = paso fijo; ANIMATION_DRIVEN = eventos; MIXED = combinación. Los métodos y campos indicados permiten localizar cada grupo de usos en el archivo homónimo bajo `Assets/Scripts/Gameplay/`; no se presupone que todo el controlador comparta la misma fuente.

| Controlador y métodos / campos | Finalidad y fuente real | Efecto / dependencia |
|---|---|---|
| BasicEnemyAI: `Time` alias, reacción, `alertMemoryEndsAt`, `lostSightStartedAt`, búsqueda y giro | Detección, memoria, prioridad de ruido y esperas: LOCAL_CLOCK `unscaledTime`; sospecha usa `unscaledDeltaTime`. | A escala local 0 se congela el avance del reloj, sujeto a `Refresh`. |
| Basic: `MoveHorizontally` llamadas desde patrulla/persecución/retorno; `telegraphEndTime`, `attackEndTime`, `recoveryEndTime`, `nextAttackTime` | Movimiento PHYSICS_STEP × escala local; ataque, telegraph, cooldown y recovery LOCAL_CLOCK `time`. | MIXED: base Unity escalada, reloj local y consultas físicas. |
| Basic: `RespawnAfterDeath` | Muerte/reaparición GLOBAL_UNSCALED_TIME, `WaitForSecondsRealtime`. | No depende del reloj local. |
| RangedEnemyAI: reacción, `alertMemoryEndsAt`, `lostSightStartedAt`, búsqueda, sospecha, patrulla y giro | LOCAL_CLOCK `unscaledTime` / `unscaledDeltaTime`; `patrolActiveElapsed` y aceleración usan fijo local. | Memoria/percepción y locomoción conservan políticas propias. |
| Ranged: telegraph, `nextAttackTime`, ráfaga `nextBurstShotTime`, animación de ráfaga y recovery; `RespawnAfterDeath` | Ataque y ráfaga LOCAL_CLOCK `time`; movimiento PHYSICS_STEP local; muerte `WaitForSecondsRealtime` global no escalada. | Proyectiles tienen tiempo propio. |
| BasicEnemyMeleeAI: `Update`, Idle/Patrol, `lastSightTime`, ataque, bloqueo, hurt y recovery | LOCAL_CLOCK `unscaledTime`; desplazamiento `localClock.fixedDeltaTime` PHYSICS_STEP. | Escala afecta temporizadores y movimiento. `SetTimePulseScale` ajusta Animator; eventos y fallback temporizado: MIXED/ANIMATION_DRIVEN. |
| Melee: `DeathAndRespawnRoutine` | `WaitForSeconds` GLOBAL_SCALED_TIME. | No usa escala local del reloj. |
| BlinkMeleeAI: búsqueda, patrulla, pausas, `nextCombatTeleportTime`, `teleportEndsAt`, parpadeo | Alias local `Time.unscaledTime`: LOCAL_CLOCK. | Telegraph y su visual se congelan con reloj local; movimiento usa PHYSICS_STEP local. |
| Blink: `attackPhaseEndsAt`, `nextAttackTime`; `RespawnAfterDeath` | Ataque/cooldown LOCAL_CLOCK `time`; muerte y reaparición `WaitForSecondsRealtime` GLOBAL_UNSCALED_TIME. | Ambas fuentes coexisten. |
| ForestAssassinAI: búsqueda, persecución mínima, blink, Idle/Patrol, `stateEndsAt`, ataque/recovery y hurt | LOCAL_CLOCK `unscaledTime`; parpadeo también; movimiento `fixedDeltaTime` local. | Animator.speed se ajusta a escala; callbacks `AnimationEvent_OpenAttackHitbox`, Close y Complete y fallback por reloj: MIXED/ANIMATION_DRIVEN. |
| Assassin: `DeathAndRespawnRoutine` | `WaitForSecondsRealtime`, GLOBAL_UNSCALED_TIME. | No se congela por reloj local. |
| BugCrawlerAI: `stopEndsAt`, `nextDecisionTime`, movimiento de superficie | Campo `Time` es LOCAL_CLOCK; decisiones usan `time`, desplazamiento fijo local PHYSICS_STEP. | Adhesión y colisiones conservan física propia; muerte `WaitForSecondsRealtime`. |
| FlyingEnemyAI: pérdida de visión, disengage y movimiento | Alias `Time` LOCAL_CLOCK `unscaledTime` y fijo local. | `TryAcquireTarget` usa explícitamente `UnityEngine.Time.unscaledTime` GLOBAL_UNSCALED_TIME; `RespawnAfterDeath` usa WaitForSecondsRealtime. |
| ForestArcherAI: `Update`, `FixedUpdate`, `StartAttack`, `FinishAttack`, BackJump, `IsGrounded`, `OnDamaged`, búsqueda | GLOBAL_SCALED_TIME `Time.time` para estados, ataque/cooldown, búsqueda, daño y salto; `Time.fixedDeltaTime` PHYSICS_STEP para trayectoria. | Sin reloj local en controlador; evento `AnimationEvent_FireProjectile` ANIMATION_DRIVEN y destrucción diferida global escalada. |
| BurstTurretAI: detección periódica, despliegue, disparos, estado y transición | GLOBAL_SCALED_TIME `Time.time`; cálculo de progreso de despliegue. | Búsqueda/reintento de objetivo usa `Time.unscaledTime` GLOBAL_UNSCALED_TIME; no reloj local en controlador. |

No se encontró uso directo de `WaitForSecondsRealtime`/coroutines en Archer ni torreta en el inventario de sus controladores; la tabla de esperas no extrapola al prefab completo. La frecuencia y orden de Update/FixedUpdate, Animator y eventos pueden hacer divergir los instantes reales; no se ha instrumentado cada llamada.

## Interfaces y componentes relacionados / EA-01

| Controlador | ITimePulseTarget | IMagneticPullTarget | Política temporal |
|---|---|---|---|
| BasicEnemyAI | Sí | Sí | reloj local, daño delegado |
| BasicEnemyMeleeAI | Sí | Sí | reloj local, Animator y daño delegado |
| BlinkMeleeAI | Sí | Sí | reloj local, daño delegado |
| ForestAssassinAI | Sí | Sí | reloj local, Animator y daño delegado |
| BugCrawlerAI | Sí | Sí | reloj local, daño delegado |
| FlyingEnemyAI | Sí | Sí | reloj local y búsqueda global no escalada |
| RangedEnemyAI | Sí | Sí | reloj local, daño delegado |
| ForestArcherAI | No | No | tiempo global; no inferir inmunidad del prefab entero |
| BurstTurretAI | No | No | fuentes globales; no inferir inmunidad del prefab entero |

`PlayerCombat` aplica Time Pulse a receptores `ITimePulseTarget`, elige escala por tipo enemigo/proyectil y restaura 1 cuando salen o se desactiva; duración/cooldown usan tiempo global no escalado. Magnetic Pull comprueba collider, dirección, `IDamageable` e `IMagneticPullTarget`, y delega aceptación; su cooldown es global no escalado. Son diferencias observadas en implementación, no prueba de que cada diferencia sea intencional: su propósito de diseño permanece desconocido salvo donde el propio código explicite política. EA-01 sigue pendiente de aprobación; ausencia de interfaz no demuestra defecto.

`EnemyProjectile.FixedUpdate` usa fijo global × escala propia para vida, movimiento y duración de impacto; `SetTimePulseScale` limita a **0,01** y ajusta Animator, `OnDisable` restaura 1. `DamageableDummy.FixedUpdate` usa fijo global × escala propia para knockback/atracción; `SetTimePulseScale` limita independientemente a **0,01** y reajusta la fecha de stagger basada en `Time.time`; flash usa `Time.unscaledTime`. Su disable cancela atracción y restaura 1. Estos límites no pertenecen a EnemyLocalClock, que admite **0**. `MeleeWeaponHitbox` aplica el estado armado/impactos y no define reloj común; relays de Melee, Assassin y Archer transmiten eventos de Animator a sus controladores: ANIMATION_DRIVEN, sin asumir sincronización perfecta con reloj. Eventos de ataque y fallback permanecen en sus respectivos dueños.

## Evidencia y límites de F4.0-C.4

- **PASS observado:** `Evidencias/EnemyAI/F4EnemyLocalClockProjectile.evidence.txt`: escalas 1/0,5/0,25/0 y restauración; 0,25 avanzó 0,076 s locales en 0,303 s de simulación, 0 avanzó 0 en 0,305 s; independencia y reinicialización que conserva escala. Animator Melee/Assassin 0,5/0/1.
- **PASS observado:** `Evidencias/EnemyAI/F4EnemyLocalClockPending.evidence.txt`: Blink telegraph de 0,150 s locales detenido a 0 durante 0,303 s reales; después avanza a 0,5 y termina al restaurar 1. Melee Recovery de 1,500 s detenido a 0 durante 0,302 s reales y transita a Return tras 1,506 s locales restaurado. Las entradas se provocaron por reflexión, no se validó activación natural completa.
- **OBSERVED:** proyectil activo a 0,25: 0,480 unidades y 0,080 de vida en 0,301 s reales; entrada 0 limitada a 0,01, movimiento 0,0144 y vida 0,0024 en 0,251 s. Mínimo separado de DamageableDummy confirmado por código.
- **NOT_RUN:** todas las combinaciones de controladores y habilidades, activación real integrada del jugador, cambios del timeScale global y ejecución dinámica de todas las esperas de muerte. El alcance histórico no demuestra equivalencia universal ni comportamiento de todos los prefabs.

## Decisión y pruebas

- **KEEP_AS_IS:** `EnemyLocalClock`, sus límites, acumuladores y ciclo de vida. No se ha identificado necesidad de modificar su implementación.
- **CONSOLIDATE:** documentación y pruebas de contrato sin alterar consumidores; pruebas 1/0,5/0,25/0/1, cambios consecutivos, independencia, Initialize y reactivación, con tiempos real/simulación/local.
- **MIGRATE_LATER:** cualquier cambio de fuentes temporales o consumidores requiere intervención separada y comparación antes/después; no presumir que fuentes globales sean errores.
- **DESIGN_DECISION_REQUIRED:** EA-01, capacidad temporal/magnética y diferencias entre controladores; mínimos 0 frente a 0,01 se preservan hasta decisión independiente.
- **REVIEW:** `Refresh` tras desactivación, cambios de escala global, eventos de animación, esperas de muerte, límites no finitos y combinaciones no ensayadas.

F4.4-B mínimo propuesto: consolidar únicamente pruebas y documentación del reloj existente, sin refactorización de producción. Para F4.4-D exigir regresiones dirigidas del reloj y su independencia; percepción/memoria y movimiento representativos; telegraph Blink y recovery Melee antes/después de restaurar; Animator/eventos e hitbox; proyectil y DamageableDummy con límites independientes; esperas globales y compatibilidad existente de Archer/torreta. Registrar PASS, FAIL, INCONCLUSIVE y NOT_RUN, aislamiento y restauración. No iniciar F4.4-B desde esta auditoría.

# F4.4-B — protección temporal parcial

**PARTIAL_ENEMY_LOCAL_CLOCK_VALIDATION.** No se modificó producción. `main` / `b4df214c5a9dfdc9496812984f975dabefaa32d5`, índice vacío; Prologue preexistente excluida y SHA-256 sin cambios `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`.

## Compilación y pruebas

Unity 6000.5.10f1 compiló `Assets/Editor/F44BTemporalLimits.cs` (fuente 00:18:53; Assembly-CSharp-Editor.dll 00:19:57; Tundra success 7,93 s, sin errores CS observados). Los validadores existentes se ejecutaron con un assembly Editor posterior a sus fuentes; no se ejecutó toda la batería. Cuatro avisos CS0618 previos permanecen sin corregir.

| Caso | Resultado F4.4-B |
|---|---|
| Inicialización, escalas 1/0,5/0,25/0/1 y dos relojes | PASS en `F44BLocalClock`: a 0,25, 0,076 s locales / 0,303 s de simulación; a 0, 0 frente a 0,309 s del segundo reloj. Tolerancia 0,04 s. |
| Cambios consecutivos y reinicialización | PASS: tiempo antes/después 3,3463; fijo local 0,005 frente a global 0,020; Initialize conserva escala 0,25. |
| Blink telegraph | PASS en `F44BLocalClockPending`: 0,150 s locales; escala 0 durante 0,317 s reales, avance 0; a 0,5 avance 0,054; restaurado 1 completa en 0,102 s reales. Entrada provocada por método existente por reflexión. |
| Melee Recovery | PASS: escala 0 durante 0,303 s reales; retorno tras restauración a 1 en 1,497 s reales / 1,501 s locales. Entrada provocada por reflexión. |
| Animator Melee/Assassin | PASS: velocidades 0,5/0/1 por interfaz; no acredita el ataque completo ni eventos bajo escalado. |
| Basic reactivación | OBSERVED: sin Refresh 0,000 s; tras reactivar 0,354 s, escala restaurada. No equivale a una regresión integral de movimiento o memoria. |
| EnemyProjectile | PASS mínimo ante solicitud 0 = 0,01 y restauración en reactivación. OBSERVED escala 0,25: desplazamiento 0,480 y vida 0,080 en 0,308 s reales; entrada 0: 0,0156 y 0,0026 en 0,262 s. No se convierte observación física en PASS. |
| DamageableDummy | PASS por interfaz del controlador Melee: entradas 1/0,5/0,25/0/1 producen 1/0,5/0,25/0,01/1; una segunda instancia permanece en 1. Entrada negativa aplica 0,01. El validador accede por reflexión para observar el campo; no es activación real de habilidad. |
| Aislamiento | PASS de validadores: cero raíces temporales y persistentes nuevos; restauración de escenas. `F44BIndependentAudit` comprueba separadamente Boot, tres raíces legítimas y cero persistentes nuevos. El validador nuevo registra Time.timeScale 1 antes y después; no altera el valor global. |

Las mediciones son coherentes con F4.0-C.4 dentro de las ventanas observadas; no se atribuye al reloj el mínimo 0,01 de proyectil ni DamageableDummy. EA-01 sigue pendiente, sin cambios a interfaces. No se presentó una llamada directa como activación de habilidad.

## Cobertura pendiente

NOT_RUN: escala y desplazamiento físicos de proyectil a 1 y 0,5; independencia simultánea de consumidores de tipos diferentes; regresiones temporales dirigidas de movimiento/memoria de Basic y Ranged, ataque/hitbox bajo escala de Assassin, y propagación integral de daño/atracción; entradas límite no finitas del reloj; activación real de habilidades del jugador. La independencia de dos relojes y de dos DamageableDummy no demuestra independencia completa entre controladores. Comportamientos con fuentes globales no se declararon congelados. No se observó FAIL confirmado en estas ejecuciones; los casos no ejecutados no son PASS ni N/A.

Evidencias persistentes en `Evidencias/EnemyAI/`: `F44BLocalClock.evidence.txt` SHA-256 `915EE1A24D4C328B3CB011E3FC33E8A611F36961ADE2702FDEE08EA18E686616`; `F44BLocalClockPending.evidence.txt` `E7CA25FFB14CB5C0604DA22E8D722FC0F21148247DCAF8737F020C785959EDC2`; `F44BTemporalLimits.evidence.txt` `F479B558E319A87261B5178B80EB65348A6B462A7C63EB688FD6127FAD384710`; `F44BIndependentAudit.evidence.txt` `EB1BBB4761C32A35311E89DD4ED5E8D34517407B553A9EC8DABA95A4AF5F4547`. Validador nuevo y .meta: `Assets/Editor/F44BTemporalLimits.cs`.

Recomendación: completar la cobertura pendiente antes de declarar protegido todo el contrato o iniciar F4.4-C. No se modificaron controladores, reloj, proyectil, Dummy, habilidades, módulos ni activos originales; no se hizo commit ni push.

# F4.4-B.1 — resultados complementarios parciales

**PARTIAL_ENEMY_LOCAL_CLOCK_VALIDATION.** Los cuatro hashes de F4.4-B se verificaron sin discrepancias; sus resultados anteriores permanecen separados y no se repitieron. Rama `main`, HEAD `b4df214c5a9dfdc9496812984f975dabefaa32d5`, índice vacío. Unity 6000.5.10f1 compiló `F44B1Pending.cs` (00:24:19) y `Assembly-CSharp-Editor.dll` (00:26:24), Tundra success 7,43 s, sin errores CS observados.

| Prueba complementaria | Resultado |
|---|---|
| EnemyProjectile escala 1 | PASS, velocidad configurada 6, escala efectiva 1, paso fijo 0,020 s, 21 pasos / 0,420 s de simulación, desplazamiento 2,520, velocidad efectiva 6,000. Tolerancia de desplazamiento 0,250 = dos pasos físicos a velocidad máxima + 0,01. |
| EnemyProjectile escala 0,5 | PASS, efectiva 0,5, 20 pasos / 0,400 s, desplazamiento 1,200, velocidad efectiva 3,000, misma tolerancia. Montaje temporal con componente real y rigidbody cinemático, sin impactos. Las observaciones históricas 0,25 y mínimo 0,01 permanecen en F4.4-B, no se reetiquetan. |
| Relojes simultáneos | PASS usando prefabs reales Basic, Ranged y Assassin, escala por interfaz 0/0,5/1: avance 0,000/0,334/0,667 s frente a 0,667 s global no escalado; tolerancia 0,08 s. `Time.timeScale` permaneció 1. |
| Restauración individual | PASS: Basic restaurado 1 avanzó 0,312 s, Ranged conservó 0,5 y avanzó 0,156, Assassin conservó 1 y avanzó 0,312; simulación 0,312 s. |
| Aislamiento y restauración | PASS: escenario temporal sin raíces ni persistentes nuevos; escenas y activa restauradas, timeScale 1. Auditoría independiente posterior PASS, Boot y sus tres raíces legítimas restauradas, cero persistentes nuevos. |

**Límite esencial:** los tres rigidbodies estaban inmovilizados. Por ello, la independencia de acumuladores no demuestra congelación o continuidad de movimiento ni valida las regresiones obligatorias pendientes de Basic/Ranged (movimiento y memoria) o Assassin (ataque/hitbox bajo escala). Esos escenarios siguen **NOT_RUN**, al igual que activación integral de habilidad y otras combinaciones previas. No se emite GO. La aplicación fue mediante interfaz de los controladores, no mediante habilidad real. Los mínimos de reloj 0, proyectil 0,01 y DamageableDummy 0,01 permanecen independientes; EA-01 sigue pendiente.

Evidencias: `Evidencias/EnemyAI/F44B1Pending.evidence.txt` SHA-256 `F457BBD924C77E1BD145FA359DC5B0E2977415C67610464E823F3FD5644DEC57`; `F44B1IndependentAudit.evidence.txt` `2A22887CDAB4FDDF3B2D3E29FB35301B4EC7E1EDF80980EC5300C19E5E692469`. Nuevo validador Editor: `Assets/Editor/F44B1Pending.cs` y .meta. Producción sin diff respecto a HEAD; Prologue excluida y hash `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB` conservado. No se inició F4.4-C ni se hizo commit o push.

# F4.4-B.2 — recuperación y análisis previo

**PARTIAL_BASIC_ENEMY_TEMPORAL_VALIDATION.** No se ejecutaron todavía las pruebas obligatorias de movimiento ni memoria de esta intervención; no se ha creado ni compilado un validador específico y no se atribuyen nuevos PASS. Las evidencias F4.4-B/B.1 se conservan. HEAD `b4df214c5a9dfdc9496812984f975dabefaa32d5`; Prologue excluida y hash `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`.

Análisis estático: Basic refresca su `EnemyLocalClock` en Update y en `UpdateMovement` llamado por FixedUpdate; patrulla, persecución y retorno usan el delta fijo local. Detección, pérdida de visión, retención y pausas usan el tiempo no escalado **local** del alias `Time`, no el reloj global directamente. `TargetMemory` solo guarda, lee y limpia posición y disponibilidad; no contiene temporizadores. La detección y las políticas de cuándo escribir o limpiar permanecen en Basic. La física, gravedad y colisiones tienen sus propias condiciones: una escala 0 no garantiza inmovilidad física absoluta.

NOT_RUN: mediciones de patrulla y persecución a 1/0,5/0,25/0 y restauración; adquisición, actualización, pérdida visual, retención y limpieza de memoria a 1/0,5/0; limpieza independiente de un escenario nuevo. La evidencia B.1 de relojes simultáneos inmovilizó rigidbodies y no cubre estas pruebas. Sin resultados nuevos no se afirma regresión ni equivalencia funcional; conservar el dictamen parcial y completar la ejecución antes de GO.

# F4.4-B.2.1 — contrato temporal de BasicEnemyAI

**GO_BASIC_ENEMY_TEMPORAL_CONTRACT_VALIDATED**, limitado a los escenarios funcionales descritos. Unity 6000.5.10f1 ejecutó el validador Editor `Assets/Editor/F44B21Basic.cs`; compilaciones Tundra correctas, última 12,96 s, assembly 00:37:28 posterior a fuente 00:37:09. Las ejecuciones registran la ruta y fecha del assembly cargado (00:34:37 y 00:35:54 respectivamente). La versión final conserva la batería completa y añade comprobación independiente; esta última se ejecutó desde el assembly final.

Montaje: prefab Basic real, suelo y objetivo temporales, física real, gravedad desactivada para aislar eje horizontal, constraints originales `FreezeRotation`, sin inmovilizar el Rigidbody2D. La persecución y escenarios de memoria parten de Chase/alerta establecidos por reflexión; visión, escrituras, pérdida, retención y limpieza se ejecutan mediante FixedUpdate y Perception reales. No se afirma adquisición natural completa de alerta ni activación integrada de habilidad. Velocidad calculada como desplazamiento por tiempo fijo; tolerancia tres pasos a velocidad configurada más 0,025. El detalle individual, tiempos locales, pasos y estados se conserva en las evidencias.

| Caso | Resultado |
|---|---|
| Patrulla 1 / 0,5 / 0,25 / 0 / 1 | PASS; velocidades 1,500 / 0,750 / 0,375 / 0 / 1,500. La primera escala 1 se repitió de forma dirigida: 16 pasos, 0,480 de desplazamiento, velocidad 1,500. |
| Persecución 1 / 0,5 / 0,25 / 0 / 1 | PASS; velocidades 2,750 / 1,375 / 0,6875 / 0 / 2,750. La restauración se repitió de forma dirigida con objetivo alejado: 21 pasos, 1,155 de desplazamiento. |
| Memoria 1 / 0,5 / 0 | PASS adquisición y actualización con visión, pérdida visual y retención; limpieza tras gracia a 1 y 0,5. A 0 la posición se actualiza con visión, se retiene tras perderla y se limpia al restaurar 1. TargetMemory no tiene temporizadores. |
| Limpieza | PASS en cada ejecución: cero raíces temporales y persistentes nuevos; escenas y timeScale restaurados. Comprobación independiente posterior: Boot activa, sus tres raíces legítimas y cero persistentes. |

La primera ejecución marcó FAIL en patrulla 1 por comparar tiempo local de arranque con reloj real del editor, y en persecución restaurada porque el objetivo había entrado en distancia Stop. Son limitaciones del montaje, no regresiones confirmadas: se conservaron los resultados originales y se repitieron únicamente esos dos casos, con comparación de tiempo de simulación y objetivo alejado. La repetición dirigida pasó; el primer local incluye el arranque y se compara con el tiempo de simulación, no con la duración real del editor. La evaluación no presupone que toda física o política global se congele a escala 0.

Evidencias SHA-256: `F44B21Initial.evidence.txt` `FAA9D70C24179FB8242D4132C9F821CE73F74D998938C6D946108B9BE49EBA20`; `F44B21Retest.evidence.txt` `55AB5117DA6B82ED5BCD3DEBD8A52539CBCEA863157C8A2ECF94CA089EE04BEC`; `F44B21Independent.evidence.txt` `5C50695FDECD7643122FA0F4E5F0B12DD7B33AC2751FD1858E846A5E8436A21A`. Fuente final SHA-256 `DB0DDEDD66368154C5138DC77388D6768F410DFF31458B189AA4FF051F21BD66`.

HEAD `b4df214c5a9dfdc9496812984f975dabefaa32d5`, índice vacío. Producción sin diff salvo Prologue preexistente excluida, SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`. No se modificaron controladores, reloj, memoria, percepción, consultas, prefabs, Animator ni escenas originales; no se ejecutaron otros controladores ni se iniciaron fases posteriores.

# F4.4-B.3 — contrato temporal de RangedEnemyAI

**GO_RANGED_ENEMY_TEMPORAL_CONTRACT_VALIDATED**, para los escenarios de movimiento y memoria abajo descritos. Prefabs reales: `Assets/Prefabs/Enemies/Ranged/RangedEnemy.prefab` (1 proyectil por ráfaga) y `Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab` (3). Ambos se ensayaron individualmente; comparten controlador, pero los resultados registrados corresponden a cada instancia y variante. El comportamiento de ráfaga y proyectiles es **NOT_RUN**, no se infiere del parámetro observado.

## Compilación y montaje

Unity 6000.5.10f1: compilación inicial Tundra 9,98 s y compilación de repetición 12,52 s, ambas correctas, sin errores CS; assembly Editor de repetición 00:45:51, posterior a la fuente 00:45:33; compilación adicional 13,12 s y assembly final 00:48:30 posterior a la fuente 00:48:11. Las cabeceras de evidencia registran SHA-256 tanto del assembly cargado como de la fuente de cada ejecución. Se conservan copias exactas de las fuentes inicial y de repetición; la fuente final admite ejecución completa y repetición dirigida.

Escena temporal, prefabs reales y suelo horizontal. Los rigidbodies eran cinemáticos según el prefab, `FreezeRotation`, sin inmovilización de traslación, velocidad inicial cero; se ajustó gravedad a cero y se evitó contacto con obstáculos durante locomoción. La velocidad se calcula como Δx/tiempo físico; no se atribuye a inercia ni gravedad. Se ampliaron en las instancias temporales distancias de patrulla, detección y pérdida a 100 y se fijó `nextAttackTime=Infinity` para evitar ataques durante la medición. En aproximación, retirada y distancia preferida se establecieron por reflexión `isAlerted=true`, `isVisuallyAlerted=true`; en retirada también `lastMoveDirection=-1`. Son estados preparados, no adquisición natural. En repetición de retirada se recolocó el objetivo a 1,2 unidades delante al comienzo de cada muestra para conservar la condición demasiado cerca. La reacción y entrada natural a esos estados de movimiento no quedan acreditadas por esas mediciones.

## Resultados individuales

Orden de escalas: 1 / 0,5 / 0,25 / 0 / restauración 1. Los registros persistentes contienen cada escala solicitada y efectiva, Δx, velocidad, tiempo local y de referencia, pasos, tiempo fijo, estado y tolerancias. Desplazamiento esperado: velocidad configurada × escala × tiempo físico, tolerancia de tres pasos más 0,025 (patrulla 0,085; combate 0,130); reloj local frente a tiempo global no escalado × escala, tolerancia 0,09 s.

| Prefab | Patrulla, velocidad | Aproximación, velocidad | Retirada, velocidad | Distancia preferida |
|---|---|---|---|---|
| RangedEnemy | PASS: 1 / 0,5 / 0,25 / 0 / 1 | PASS: 1,75 / 0,875 / 0,4375 / 0 / 1,75 | PASS: −1,75 / −0,875 / −0,4375 / 0 / −1,75 | PASS: 0 en las cinco escalas |
| RangedEnemy_Triple | PASS: 1 / 0,5 / 0,25 / 0 / 1 | PASS: 1,75 / 0,875 / 0,4375 / 0 / 1,75 | PASS: −1,75 / −0,70 / −0,4375 / 0 / −1,75 | PASS: 0 en las cinco escalas |

La muestra Triple de retirada 0,5 permaneció dentro de tolerancia aunque su velocidad media −0,70 refleja el acercamiento al límite de distancia; no se repitió un PASS. Inicialmente fueron INCONCLUSIVE cuatro muestras de retirada de RangedEnemy (1, 0,5, 0,25 y restauración) y dos de Triple (0,25 y restauración): el objetivo fijo había dejado de estar demasiado cerca durante la secuencia. Se conservó la evidencia inicial y solo se repitieron esas seis muestras; todas pasaron con objetivo recolocado. Las restauraciones repetidas se precedieron de escala 0.

Memoria de **cada prefab**: PASS en adquisición y actualización de posición por visión a 1, 0,5 y 0; PASS en adquisición natural de alerta a 1 y 0,5 (aproximadamente 0,58–0,60 s locales); PASS en pérdida visual y retención, limpieza tras gracia a 1 y 0,5, retención a 0 y limpieza tras restaurar 1. A 0 la posición se adquirió y actualizó mientras ambos relojes locales estaban detenidos; a continuación se establecieron `isAlerted=true` e `isVisuallyAlerted=true` por reflexión para probar pérdida visual sin esperar una reacción temporal congelada. La adquisición natural completa de alerta a 0 es **NOT_RUN**, no se presenta como PASS. No se manipuló directamente TargetMemory.

Fuentes: escritura de posición depende de visión en FixedUpdate y no espera el avance del reloj; TargetMemory almacena y limpia, sin temporizadores. Sospecha/reacción y gracia de pérdida usan `EnemyLocalClock.unscaledTime` o `unscaledDeltaTime`; al superar la gracia de 0,35 s locales, `ExitCombat` limpia la memoria. Movimiento usa paso físico × escala local. No se declara congelada la física general ni otras políticas globales. Activación real de habilidad, ataques/ráfaga, eventos Animator, gravedad, inercia, colisiones y otras combinaciones siguen **NOT_RUN**; no hay casos **N/A** aplicados a los requisitos medidos.

## Limpieza e integridad

PASS en las tres ejecuciones: cero raíces, proyectiles en escena y persistentes nuevos en Play; setup de escenas y timeScale restaurados. Comprobación independiente posterior: `Assets/Scenes/Boot.unity` activa y cargada, tres raíces legítimas (Main Camera, Global Light 2D, Game Bootstrap), cero proyectiles de escena, cero persistentes y `Time.timeScale=1`. HEAD `b4df214c5a9dfdc9496812984f975dabefaa32d5`, índice vacío; único diff de producción previo: Prologue excluida, SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB` conservado. No se modificaron controladores, reloj, módulos, habilidades, prefabs ni escenas originales; no se ejecutó ForestAssassinAI.

Evidencias en `Evidencias/EnemyAI/`, SHA-256:

- `F44B3Initial.evidence.txt`: `F752501798EF86F79ABA49B1BBB703CC779E656E60D5372C71BFF98B11EE1ED8`.
- `F44B3Initial.validator.cs.txt`: `0D95A2E32608F5154E3C0A1B837CB5B0C66ED636BCA2813B004AC202604AF9A4`.
- `F44B3Retest.evidence.txt`: `22677C942DFEF570595F64F473A170E6C937A4501DCC31574B96DA25005CCA28`.
- `F44B3Independent.evidence.txt`: `A9C7F6AE2943899E7A8F3F42F765F4940AFFA173240CFBFDD84E3722B7DA6E51`.
- `F44B3Retest.validator.cs.txt`: `121E236B62C5615B999738198E07CC7CDAEFCE27FCA1689217F59575537211FF`.
- `F44B3ZeroClock.evidence.txt`: `566D08B15A146EF72981FC1BAEFDBBCA53888232B3A9CAC4EC4AA55D8D872AF5`.
- Validador final `Assets/Editor/F44B3Ranged.cs`: `4ADB1A7B99690B12666FB4AD6987FA0F0F36B8A4998CD3C2AA0FB4D23D85D7A0`.

Medición adicional dirigida a escala 0: ambos prefabs actualizaron la posición de 5,0 a 5,5 mientras los deltas de reloj local escalado y no escalado fueron 0,00000 durante 0,629 y 0,497 s globales no escalados respectivamente. La repetición de adquisición y actualización fue necesaria para medir simultáneamente ambos relojes. Después se verificaron de nuevo limpieza, restauración y auditoría independiente.

# F4.4-B.4 — ataque temporal ForestAssassinAI

**PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION.** Prefab `Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab`. `F44B4Assassin.cs` compilado por Unity 6000.5.10f1, Tundra 14,85 s, assembly 18:44:56 posterior a fuente 18:44:35; sin errores CS. Se reutilizaron escena temporal y auditoría independiente existentes. Primera ejecución INCONCLUSIVE: el editor no avanzó fotogramas en segundo plano, todos los escenarios terminaron por timeout; el falso PASS de congelación tampoco es concluyente. La repetición activa `Application.runInBackground` y restaura el valor previo. Ambas evidencias se conservan.

La repetición observó apertura y cierre de hitbox y un impacto de salud 5→4, sin invulnerabilidad (valor ajustado a 0 en el objetivo temporal), en escalas 1, 0,5 y 0,25 y en congelaciones antes de abrir, con hitbox activa y en Recovery. En las tres congelaciones el avance local y de Animator fue 0 durante 0,45 s reales; se restauró 1 y se observó Recovery→Chase y un único impacto por ataque. En ventana activa se observó impacto mientras el reloj local estaba congelado; no se presupone que una hitbox armada deba cerrarse al congelar. En las muestras 0,5 y 0,25: apertura a 0,162 y 0,158 s locales, cierre a 0,502 s; fin de Recovery a 1,403 s locales, 2,797 y 5,595 s reales. El primer escenario parte de Idle tras intentar `EnterAttack` por reflexión y llega después a Attack naturalmente; los demás empiezan con `EnterAttack` por reflexión. No se acredita inicio natural completo para todos los casos.

La apertura observada requiere evento de animación según el contrato, pero la instrumentación no registra individualmente callbacks de cierre o finalización ni distingue evento frente al respaldo; tampoco mide por separado el cooldown o verifica el momento exacto de su expiración, ni prueba un inicio de ataque ya a escala 0. Por tanto esos requisitos siguen **NOT_RUN/INCONCLUSIVE**, y no se emite GO. La evidencia observa estado, velocidades de Animator y progreso en cambios, no todas las tolerancias solicitadas. Las variaciones fuera de la ventana y los eventos duplicados entre muestreos no quedan completamente acreditados. No se modificaron eventos ni producción.

Limpieza propia PASS: cero raíces y persistentes nuevos; escenas y timeScale restaurados. Auditoría independiente posterior de infraestructura F44B3: Boot activa, tres raíces, cero persistentes y proyectiles. No inspecciona de forma independiente todos los componentes hitbox; esa comprobación queda pendiente. Prologue SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`; índice vacío y único diff de producción previo Prologue.

SHA-256 evidencias: `F44B4Initial.evidence.txt` `DF9C2F9D4AE8A66E59E99BE23EAB9572F4FD786514F534F3496F465DAB76075D`; `F44B4Retest.evidence.txt` `FC77DE53057964A41FED99C557FA97ADB702AFDA22010B34E3EF735A829D6ED4`; `F44B4Independent.evidence.txt` `A9C7F6AE2943899E7A8F3F42F765F4940AFFA173240CFBFDD84E3722B7DA6E51`; validador `Assets/Editor/F44B4Assassin.cs` `90933B192BA067A8D85E531FD4BE20C415375A48509923C6C56375A8B4791B88`.

# F4.4-B.4.1 — comprobaciones pendientes Assassin

**PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION.** Unity 6000.5.10f1 compiló y ejecutó `Assets/Editor/F44B41.cs`, tres assemblies posteriores a sus respectivas fuentes, compilaciones Tundra 14,38 / 12,32 / 13,00 s sin errores CS. Cada evidencia identifica el hash de la fuente y el assembly cargado. Se conservan las versiones del validador para las dos primeras ejecuciones. Unity permaneció en primer plano y avanzó frames.

Cooldown: `EnterRecovery` fija `stateEndsAt = localClock.unscaledTime + max(recoveryDuration, attackCooldown)`; `UpdateRecovery` permite salir al alcanzar ese instante. Luego se entra en Chase si el objetivo es válido; que se ejecute otro ataque depende además de distancia, estado y reloj de blink. No existe un temporizador de cooldown independiente de Recovery en este controlador. Se provocó `EnterRecovery` por reflexión para medirlo separado del ataque, sin solicitar un ataque posterior; no se atribuye inicio natural a esa transición. Configurados cooldown 0,8 s y recovery 0,18 s; tolerancia 0,10 s locales.

| Escala | Local observado | Referencia no escalada | Resultado |
|---|---:|---:|---|
| 1 | 0,8014 s | 0,8014 s | PASS salida de Recovery |
| 0,5 | 0,8016 s | 1,6033 s | PASS salida de Recovery |
| 0,25 | 0,8015 s | 3,2062 s | PASS salida de Recovery |
| 0 | 0,0000 s | 0,5550 s | PASS retención de Recovery, 0,8 s pendientes |
| Restauración 1 | 0,8004 s | 0,8004 s desde restauración | PASS salida de Recovery |

Inicio a 0: escala aplicada antes de `EnterAttack` por reflexión, objetivo asignado por reflexión; estado Attack, Animator.speed 0, progreso 0, hitbox cerrada, daño 0 y avance local 0 durante 0,552 s globales. Tras restaurar 1 llegó a Recovery en 0,6057 s locales con hitbox cerrada y salud 5→4, un impacto. PASS limitado a transición provocada; adquisición y decisión natural de entrada a escala 0 permanecen NOT_RUN.

Una sonda temporal agregada al GameObject del Animator recibió los callbacks naturales `open`, `close`, `complete` sin invocarlos manualmente. En el callback open la hitbox ya estaba armada; al callback close ya estaba desarmada y al complete el controlador ya estaba en Recovery. El orden entre relay, respaldo de Update y sonda no permite atribuir inequívocamente cierre ni finalización en esa ejecución: **INCONCLUSIVE** para origen exacto de ambas transiciones. Control separado con `Animator.fireEvents=false` solo en la instancia temporal: sin callbacks, sin daño ni apertura, llegó a Recovery, observación compatible con fallback de finalización. No demuestra aisladamente el respaldo de cierre porque no se abrió la hitbox. Apertura depende del evento según código y control; EA-03 preservada. Se requiere instrumentación de orden más precisa o un montaje que separe eventos y umbrales, sin modificar producción, antes de GO.

Limpieza: comparación antes/después en Edit Mode mediante búsqueda que incluye objetos activos e inactivos: 0 MeleeWeaponHitbox de escenas cargadas, 0 colliders asociados, 0 objetos F44B41, 0 persistentes, Boot activa y timeScale 1; escenas restauradas. Esto distingue la línea base vacía de los objetos de prueba; no se eliminaron objetos legítimos. También PASS limpieza temporal durante Play. Producción sin diff salvo Prologue preexistente excluida, SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`; índice vacío.

Evidencias SHA-256: `F44B41Initial.evidence.txt` `723EF6A892EB1FA1CE0CDD84444760D117C8B6DC145839294EB948CBC728583C`; fuente `F44B41Initial.validator.cs.txt` `6058A3286E84213B59DDF623ADF1B6A423A1B1DB4763B3E2B70E3E5E178EB744`; `F44B41Events.evidence.txt` `6649C0812BF687972C60D20A8DFCD5C3CDCAC67578F7C7C418C43A1318D69DD8`; fuente `F44B41Events.validator.cs.txt` `8A754C83E78FB72FD8C873F7D934CD2B30F00502160754930D9A7BCF90FFF0EC`; `F44B41Fallback.evidence.txt` `1033CBA115B9447F6269B4AE7F749F399FC6CCFB3F2AA15ACA9414F217ABE209`; fuente final `F44B41.cs` `064FB2C5E1240762E2F595A720A8D04956EF960780BB7F648AE1057EFADF46FA`.

# F4.4-B.4.2 — diagnóstico causal de Assassin

**PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION.** Unity 6000.5.10f1 compiló el validador `F44B42.cs` (Tundra 9,50 s, assembly 18:57:31 posterior a fuente 18:56:58) y ejecutó los tres escenarios a escala 1. Sonda Editor en el mismo objeto del Animator recibe callbacks naturales; no los invoca. Ataques iniciados por reflexión con objetivo temporal. No se repitieron baterías PASS anteriores.

Mecanismos: `ForestAssassinAnimationRelay.AnimationEvent_CloseAttackHitbox` y `AnimationEvent_CompleteAttack` delegan en métodos homónimos de `ForestAssassinAI`. `UpdateAttack` cierra cuando `attackWindowOpened` y el tiempo local transcurrido alcanza `attackWindup + attackActiveDuration`; finaliza cuando `localClock.unscaledTime >= stateEndsAt`. Los eventos del clip original están a 0,5 y 0,599 s, muy próximos a umbrales de 0,5 y 0,6 s locales; el orden en un fotograma puede importar.

| Escenario | Cierre | Recovery | Interpretación |
|---|---|---|---|
| A original | transición frame 55, local 0,50399, umbral cumplido; callback close frame 57, 0,52606 | frame 63, 0,60270, umbral cumplido; callback complete no observado antes | Cierre **FALLBACK_DRIVEN** en esta muestra: cierre observado antes del callback natural. Recovery **INCONCLUSIVE** sobre orden exacto: umbral cumplido y evento próximo; no hay trazado interno del relay. |
| B eventos, respaldo pospuesto | callback y cierre frame 114, local 0,51159, umbral de cierre falso | callback complete y Recovery frame 124, 0,61303, umbral de finalización falso | **EVENT_DRIVEN** para ambos bajo aislamiento; se aumentaron únicamente en la instancia `attackActiveDuration` y `attackDuration` a 10 s. El clip y eventos permanecieron originales. La alteración de umbrales hace de esta una prueba de capacidad, no de orden original. |
| C respaldo, callbacks específicos retirados | apertura natural frame 141; cierre frame 172, 0,50621, umbral cumplido | frame 182, 0,60312, umbral cumplido | **FALLBACK_DRIVEN** en el control: clon de clip y override temporales, solo se retiraron eventos close y complete; evento open y umbrales originales preservados. La sustitución del clip es una condición experimental distinta de A. |

La evidencia registra fotogramas, tiempos local y de referencia, estado, progreso de Animator, callbacks, hitbox antes/después y condiciones. Los aislamientos demuestran capacidad independiente; no establecen por sí solos cuál actuó primero en A. El cierre de A fue observado antes del callback, pero una atribución exacta y universal de Recovery no es demostrable con la sonda externa: relay y respaldo pueden ejecutarse dentro del mismo fotograma y la sonda no intercepta el interior de los métodos. Riesgo residual: orden de callbacks y respaldo ante variaciones de frames/Animator. Cierre condicionado propuesto: aceptar el contrato funcional ya observado y documentar esa incertidumbre, o autorizar en una intervención separada instrumentación temporal de producción que registre la entrada de ambos mecanismos; no se ha introducido dicha instrumentación. EA-03 queda intacta. No se emite GO mientras la atribución exacta siga siendo requisito.

Limpieza propia: cero raíces, hitboxes y persistentes nuevos; escenas restauradas. Comprobación independiente compilada por Tundra 10,89 s: Boot activa con tres raíces, cero hitboxes activas o inactivas de escenas cargadas, cero colliders asociados, temporales o persistentes, timeScale 1. Producción sin diff salvo Prologue preexistente excluida, SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`; índice vacío.

SHA-256: `F44B42Causal.evidence.txt` `DB82F9A760E657836173303B55F7DDFCCFC22529091FE7684B5D68E76557F01D`; `F44B42Independent.evidence.txt` `25D10E22047EFDE08F587FA38B62925E32466E7B497E0C5037A58E0D17B7AE8F`; `Assets/Editor/F44B42.cs` `A94017B4777EEE74A9DFDA9EDBCC2ADFEF0027F785E99DCA7DECD72F108BAA05`; `Assets/Editor/F44B42Audit.cs` `98578183C56881392E4B28A10F1FCD584296F33AE513450DA864E41021600822`.

# F4.4-C — consolidación contractual

**GO_F4_4_B_CONDITIONAL_CLOSEOUT** autorizado arquitectónicamente; `EnemyLocalClock` permanece KEEP_AS_IS. El dictamen histórico **PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION** no cambia: se acepta el cierre condicionado únicamente para el comportamiento funcional demostrado. La atribución causal exacta de Recovery sigue INCONCLUSIVE, no PASS. El cierre original favorece el respaldo; los experimentos aislados demuestran capacidad de eventos y respaldos, no orden universal. La sonda no distingue ejecuciones dentro del mismo fotograma; varios ataques se prepararon por reflexión. Riesgo residual EA-03: dependencia del evento de apertura y orden de respaldo/eventos. Se acepta sin instrumentar producción, según decisión autorizada; no se declara un defecto adicional.

F4.4-A es auditoría arquitectónica; B valida reloj, Blink/Melee y límites; B.1 amplía proyectil e independencia; B.2/B.2.1 cubre Basic con las limitaciones anotadas; B.3 cubre movimiento y memoria de las dos variantes Ranged; B.4/B.4.1/B.4.2 cubren Assassin y el diagnóstico condicionado. Los registros precedentes, timeouts e inconclusos se conservan; las repeticiones corrigen mediciones y no constituyen cobertura independiente adicional.

El reloj admite 0; proyectil y DamageableDummy conservan mínimos independientes 0,01. Memoria y percepción mantienen sus fuentes originales; TargetMemory no tiene temporizadores. Se comprobó independencia entre relojes y consumidores en los escenarios documentados, no en todas las combinaciones. Siguen NOT_RUN los ataques y ráfagas Ranged bajo alteración temporal, activación integrada de habilidades y demás combinaciones no ejecutadas; no se infiere congelación de esperas globales. EA-01 y EA-02 pendientes; EA-03 conserva dependencia y límite causal; EA-09 y EA-13 P2 provisional.

Dictamen F4.4-C: **PARTIAL_F4_4_LOCAL_CLOCK_CONSOLIDATION**. El manifiesto identifica 34 INCLUDE y 11 REVIEW: estas evidencias originales contienen rutas personales absolutas de assembly. Sus hashes coinciden con los registrados; se preservan sin modificar. Antes de preparar un commit es necesario decidir cómo tratar esas rutas sin perder trazabilidad. No hay evidencia ausente entre los archivos F44 registrados. Búsqueda por patrones sin coincidencias de claves privadas, bearer tokens ni access tokens; no garantiza ausencia absoluta. `git diff --check` de rastreados sin errores, y archivos nuevos examinados por separado sin espacios finales detectados. La comprobación no incluye el índice como si estuviese preparado. HEAD y rama conservados; Prologue EXCLUDE / UNKNOWN_ORIGIN.

# F4.4-C.1 — normalización y cierre

Las 11 evidencias anteriormente REVIEW se conservan íntegras en sus rutas locales originales, excluidas del conjunto versionable. Las copias `.normalized.evidence.txt` son derivadas, no registros originales; sustituyen exclusivamente el prefijo absoluto del repositorio en una ruta de assembly por `./`. Una comparación reversible verificó que no hay otras diferencias; se preservaron codificación UTF-8, estructura, mediciones, timestamps y hashes de assemblies. Los pares de hashes y rutas figuran en el manifiesto. Las referencias históricas anteriores conservan los hashes de los originales excluidos.

**GO_F4_4_LOCAL_CLOCK_READY_TO_COMMIT_WITH_ACCEPTED_LIMITATIONS**: EnemyLocalClock KEEP_AS_IS; aceptación GO_F4_4_B_CONDITIONAL_CLOSEOUT; dictamen Assassin histórico parcial y Recovery causal INCONCLUSIVE. Siguen vigentes las limitaciones de reflexión, NOT_RUN e incidencias descritas. No se ejecutó Unity ni pruebas en C.1.
