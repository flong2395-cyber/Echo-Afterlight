# F5.0 — auditoría estática de rendimiento

## F5.0.3 — consolidación técnica

**GO_F5_0_STATIC_AUDIT_CONSOLIDATION_COMPLETE.** Se consolidan las nueve auditorías individuales F5.0.2-A a I, preservadas más abajo. El inventario suma 21 puntos directos, 12 puntos delegados por consumidor y 6 sitios que utilizan APIs que devuelven arrays. Las cotas son estructurales y condicionales, no frecuencia observada ni coste de CPU. Se mantiene F4_CONDITIONALLY_CLOSED y F4.8 pendiente para F7. Esta consolidación reemplaza únicamente las afirmaciones generales anteriores de auditoría estática incompleta; los estados históricos y las incertidumbres dinámicas no se alteran.

### Inventario por consumidor y prefabs

| Controlador / sección | Prefabs bajo `Assets/Prefabs/Enemies/` | Directos | Delegados | APIs que devuelven array |
|---|---|---:|---:|---:|
| ForestArcherAI A | Ranged/BasicEnemy_ForestArcher | 5 | 0 | 5 |
| BasicEnemyAI B/B.1 | Melee/BasicEnemy | 3 | 2 | 1 |
| RangedEnemyAI C | Ranged/RangedEnemy, RangedEnemy_Triple | 2 | 2 | 0 |
| ForestAssassinAI D | Melee/BasicEnemy_ForestAssassin | 1 | 4 | 0 |
| BlinkMeleeAI E | Melee/BlinkMelee | 1 | 4 | 0 |
| BurstTurretAI F | Ranged/BurstTurret | 1 | 0 | 0 |
| FlyingEnemyAI G | Flying/FlyingEnemy, FlyingEnemy02, FlyingEnemy03 | 2 | 0 | 0 |
| BasicEnemyMeleeAI H | Melee/BasicEnemy_Melee, BasicEnemy_Melee_Champes, BasicEnemy_Plant | 3 | 0 | 0 |
| BugCrawlerAI I | Melee/BugCrawler | 3 | 0 | 0 |
| **Total** | **14** | **21** | **12** | **6** |

Son 33 puntos por consumidor, no 33 implementaciones nativas únicas: las 12 llamadas delegadas confluyen en cuatro sitios fuente compartidos (dos en `Perception.cs:22,43`, dos en `SpatialQueries.cs:9,14`); sumados a 21 sitios directos son 25 sitios fuente de API física. La llamada al envoltorio y su implementación representan una sola operación por ejecución. Se excluyen llamadas autónomas de DamageableDummy, hitboxes y proyectiles de ese conteo. Los tres prefabs de proyectil siguen inventariados en la sección original y C/F.

### Matriz de consultas y cotas

| Controlador | Cota / unidad y condición | Exclusiones, salidas y tiempo |
|---|---|---|
| Archer | ≤162 / intento BackJump: 6 candidatos del prefab × (24 segmentos + 2 apoyos + 1 overlap) | cortocircuita segmentos, apoyo y destino; movimiento posterior y tiro aparte; fijo/tiempo global |
| Basic | ≤5 / FixedUpdate elegible: ≤2 visión, 2 casts y 1 suelo | ataque activo y locomoción excluyentes; ruido/daño externos aparte; reloj local, no por frame |
| Ranged | ≤4 / FixedUpdate locomoción; ≤3 rayos / FixedUpdate de disparo | ramas excluyentes, target/visión y estados condicionan; local; eventos externos aparte |
| Assassin | ≤20 / búsqueda; ≤40 / Update si coinciden predicción y recálculo Blink | 5 candidatos × hasta 4; aborta al primer aceptado o comprobación fallida; reloj local para estados, predicción no depende de cooldown |
| Blink | ≤76 / búsqueda patrulla, ≤10 combate; ≤81/≤13 / FixedUpdate con búsqueda fallida y movimiento posterior | hasta 38/5 candidatos × 2; corta al aceptar o por proximidad; telegraph y revalidación en otro paso; local |
| Turret | ≤2 raycasts / Update, detección y disparo coincidentes | rango, target, tiempos y LOS cortocircuitan; tiempo global escalado, lookup no escalado |
| Flying | ≤2 / FixedUpdate, ≤1 / evento daño | visión y cast condicionados; sin cast con distancia cero; local salvo búsqueda global no escalada |
| Melee | ≤2 raycasts / Update; ≤4 / FixedUpdate Patrol o ≤3 Chase/Return | hasta dos direcciones y cortocircuitos; callbacks hitbox aparte; local |
| Crawler | ≤21 / FixedUpdate en fallo de seguimiento y reenganche; ≤17 / búsqueda radial | 16 direcciones más comprobaciones condicionadas; estados y distancia cero reducen; local, reenganche puede continuar a 0 |

### Asignaciones y saturación

| Fuente | CONFIRMED_STATIC y límites | Interpretación |
|---|---|---|
| Archer EA-02; Basic EA-04 | cinco sitios `*All` Archer y uno `OverlapBoxAll` Basic devuelven arrays; Archer crea además array de pies | asignaciones de resultados; bytes, incidencia temporal y GC reales PROFILER_REQUIRED |
| Basic/Ranged | buffers movimiento/suelo 4/4, visión 8 y ruido 16 | reutilizados; EA-13 filtrado posterior puede ocultar objetivo/muro. Omisiones reproducidas artificialmente, no gameplay demostrado |
| Assassin/Blink | cast/overlap 16/16 por instancia, reutilizados | EA-09 omisión en geometría sintética; no demuestra teletransporte incorrecto completo en gameplay; no hay recuperación de lleno |
| Melee, Flying, Turret | Melee 12; Flying 8/8; Turret visión 8 | truncamiento potencial y filtrado posterior, impacto funcional real no demostrado |
| Crawler | arrays superficie/movimiento 16/16; lista de obstáculos capacidad inicial 16 | arrays pueden truncar; lista es ampliable y puede asignar al crecer, no límite fijo de 16 |
| Proyectiles EA-05 | Ranged/Archer/Turret instancian; `EnemyProjectile` destruye por impacto/vida | gestión recurrente y riesgo de picos potenciales; pooling y ahorro requieren perfil y validación de identidad, física y ciclo de vida |
| Otras rutas | Assassin `float[5]`, Blink offsets y GetComponents arrays; corrutinas y esperas por muerte; Melee HashSet puede crecer; reflexión/boxing y strings de estado | condiciones y costes difieren por consumidor. Reutilizar buffers no acredita GC cero; montos y frecuencia PROFILER_REQUIRED |

### Matriz temporal

| Controlador | Reloj, movimiento, ataque y respawn | Escala local cero / callbacks |
|---|---|---|
| Basic | EnemyLocalClock; ataque scaled local, percepción y esperas unscaled local; respawn tiempo real | callbacks, visión y casts pueden continuar; daño propio independiente |
| Ranged | EnemyLocalClock; ataque/ráfaga scaled local, memoria y patrulla unscaled local; respawn tiempo real | percepción/memoria y callbacks continúan condicionalmente; proyectil nace con escala propia |
| Melee | EnemyLocalClock unscaled local y Animator.speed; Recovery/cooldown local; respawn `WaitForSeconds` global escalado | consultas y eventos externos pueden continuar; ventana armada puede recibir triggers |
| Assassin | EnemyLocalClock unscaled local y Animator.speed; Blink/Recovery locales; respawn tiempo real | predicción y consultas continúan con target válido; hitbox puede seguir recibiendo callbacks |
| Blink | EnemyLocalClock unscaled local para teleport, scaled local para ataque; respawn tiempo real | detección y consultas ya debidas pueden continuar; sin predicción continua |
| Flying | EnemyLocalClock unscaled y fijo local; lookup global no escalado; respawn tiempo real | visión/lookup continúan; cast de movimiento se evita con distancia cero, snap a origen posible |
| Crawler | EnemyLocalClock y fijo local; respawn tiempo real | adherido no avanza FollowSurface con distancia cero; desprendido puede reengancharse |
| Archer | sin EnemyLocalClock de controlador; tiempo global escalado, evento de animación, muerte diferida | escala local de otros receptores no implica congelación del controlador |
| Turret | sin EnemyLocalClock; detección/disparos global escalado, retry global no escalado | no recibe automáticamente escala local; condiciones ya cumplidas pueden procesarse |

En todos, callbacks dependen de habilitación y eventos de Unity; cero local no implica detener física global. DamageableDummy y proyectil tienen mínimo 0,01 independiente. EA-01 es decisión de diseño pendiente, no política nueva. F4.4 conserva entradas por reflexión y resultados limitados, incluidos NOT_RUN/INCONCLUSIVE.

### Registro de incidencias y prioridades

| EA | Clasificación y estado conservado |
|---|---|
| 01 | DESIGN_DECISION_REQUIRED / FUNCTIONAL_RISK: capacidades temporales y magnéticas distintas; pendiente. |
| 02 | CONFIRMED_STATIC / PERFORMANCE_HYPOTHESIS / PROFILER_REQUIRED: arrays y segmentos Archer; pendiente. |
| 03 | FUNCTIONAL_RISK: apertura Assassin depende de evento; incertidumbre causal Recovery, sin cierre funcional universal. |
| 04 | CONFIRMED_STATIC / PROFILER_REQUIRED: array Basic en ataque; pendiente. |
| 05 | CONFIRMED_STATIC / PERFORMANCE_HYPOTHESIS / PROFILER_REQUIRED: Instantiate/Destroy; pooling sin decisión. |
| 06 | CONFIRMED_STATIC: deuda de coordinación histórica; TargetMemory/Perception extraídos dentro de alcance F4, sin afirmar eliminación integral de deuda. |
| 07 | FUNCTIONAL_RISK: recuperación aérea Archer hipotética, no reproducida; pendiente. |
| 08 | FUNCTIONAL_RISK / DESIGN_DECISION_REQUIRED: ataque visual Archer sin disparo bajo condiciones/evento; pendiente. |
| 09 | FUNCTIONAL_RISK: saturación espacial sintética reproducida; impacto en gameplay PROFILER_REQUIRED, P2 provisional. |
| 10 | FUNCTIONAL_RISK: espera Animator Ranged potencial, no reproducida; pendiente. |
| 11 | CONFIRMED_STATIC / PROFILER_REQUIRED: búsquedas globales según controlador; coste y selección real pendientes. |
| 12 | FUNCTIONAL_RISK: primera colisión válida de tiro Archer y combinaciones pendientes. |
| 13 | FUNCTIONAL_RISK: saturación percepción sintética reproducida; impacto en gameplay PROFILER_REQUIRED, P2 provisional. |
| 14 | FUNCTIONAL_RISK: configuración visual Ranged estándar, origen e intención desconocidos; pendiente. |

Para **profiling**, investigar primero EA-02 y predicción Assassin por cotas/arrays y frecuencia potencial; después EA-05 por cadencia y concurrencia, EA-04 y EA-11 por frecuencia efectiva. Es orden de investigación, no ranking de CPU ni cambio de prioridad histórica. Para **corrección funcional**, tratar EA-01 como decisión y caracterizar EA-09/13 y EA-03 por separado, con prioridad de validación según riesgo; preservar EA-07/08/10/12/14 y casos históricos. Cualquier implementación requiere evidencia, autorización y regresión dirigida. No procede prescribir extracción universal de módulos como optimización: NOT_APPLICABLE sin beneficio medido.

Pendientes PROFILER_REQUIRED: tasas por estado y callback, saturación representativa, CPU, GC Alloc, concurrencia de proyectiles, percentiles de frame y costes reales por variante. No se realizaron mediciones. Las secciones individuales detallan filtros, condiciones, rutas y pruebas históricas; los planes generales no se modifican aquí.

## F5.0.1 — progreso grupo A

Trazado incremental, rutas relativas a `Assets/Scripts/Gameplay/`. No son recuentos de runtime. Para el detalle previo de arrays y filtros consultar las secciones inferiores.

| Controlador | Entradas de ciclo y eventos observadas | Consultas y condición |
|---|---|---|
| BasicEnemyAI | Awake 197, OnEnable 229, OnDisable 237, Update 246, FixedUpdate 251, daño HandleDamage 455, muerte HandleDeath 534, corrutina respawn 556 | HitPlayerInRange 1380: OverlapBoxAll 1387 por ataque, playerLayerMask; GetAllowedHorizontalDistance 1448: Collider2D.Cast 1451 buffer movimiento 4 y filtro mundo; HasGroundAhead 1491: Raycast 1498 buffer suelo 4 y filtro mundo. Perception visión 854 y ruido 785 delegan rayos, buffers 8/16. Trabajo condicionado por estado, pasos físicos o evento de ruido, frecuencia real PROFILER_REQUIRED. |

| BasicEnemyMeleeAI | Awake 105, OnEnable 130, OnDisable 137, Update 154, FixedUpdate 195, eventos espada 237–261, corrutina muerte 682 | HasLineOfSight 329: RaycastNonAlloc 345; GetAllowedHorizontalDistance 512: Collider2D.Cast 517; HasGroundAhead 539: RaycastNonAlloc 543; obstacleMask, buffer reutilizado 12. Visión y movimiento dependen de estado/objetivo, no una consulta garantizada por frame. Eventos del relay y fallback propio. |
| BugCrawlerAI | Awake 78, OnEnable 88, Start 94, OnDisable 100, Update 111, FixedUpdate 116, corrutina respawn 624 | TryFindInternalCorner 320: Collider2D.Cast 327; TryRaycastSurface 458: Raycast 471; IsBlockedByMovableObstacle 528: Collider2D.Cast 539 con filtro sin triggers; buffers reutilizables, pruebas de superficie y obstáculos en rutas de locomoción condicionadas. |

### F5.0.2-B — BasicEnemyAI, trazado parcial

**GO_F5_0_BASIC_ENEMY_STATIC_AUDIT_COMPLETE** para el alcance individual. Tres puntos físicos directos y dos delegados; rutas relativas a `Assets/Scripts/Gameplay/`. No contar las dos llamadas de Perception una segunda vez en el controlador. F5 general continúa parcial.

| Archivo y línea | Método | Cadena de llamada | Estado | API | Condición/frecuencia | Máscara y filtro | Triggers | Buffer/array | Asignación | Saturación | Límite |
|---|---|---|---|---|---|---|---|---|---|---|---|
| BasicEnemyAI.cs:1387 | HitPlayerInRange | FixedUpdate → UpdateMovement → UpdateAttack → BeginActiveAttack o ataque activo → HitPlayerInRange | ataque | OverlapBoxAll | hasta una por ejecución de ataque activo si aún no acertó | playerLayerMask | configuración global de consultas | array Collider2D | array de resultados, bytes PROFILER_REQUIRED | sin buffer fijo | ≤1 por invocación |
| BasicEnemyAI.cs:1451 | GetAllowedHorizontalDistance | UpdateMovement → ShouldTurnAround → IsWallAhead → GetAllowedHorizontalDistance; o MoveHorizontally → GetAllowedHorizontalDistance; UpdateDisengage también usa ambas | Patrol, Chase, Disengage | Collider2D.Cast | condicionado por movimiento y pared | worldLayerMask, CreateWorldFilter | excluidos | movementHits[4] reutilizado | no array de resultados nuevo en sitio | puede truncar, filtra hits después | ≤2 por FixedUpdate |
| BasicEnemyAI.cs:1498 | HasGroundAhead | UpdateMovement → ShouldTurnAround → HasGroundAhead; también UpdateDisengage | Patrol, Chase, Disengage | Raycast | condicionado por movimiento/obstáculo | worldLayerMask, CreateWorldFilter | excluidos | groundHits[4] reutilizado | sin array nuevo en sitio | puede truncar, inspección posterior | ≤1 por FixedUpdate |
| Perception.cs:22 | HasLineOfSight | FixedUpdate → UpdateMovement → CanSeePlayer → HasLineOfSightToTarget; HandleNoise → CanSeePlayer; StartTelegraph → CanSeePlayer | vivo, estados y eventos condicionados | Raycast | target válido y distancia no cero; se repite en distintas rutas | worldLayerMask, ContactFilter2D | excluidos | lineOfSightHits[8] | sin array nuevo en sitio | EA-13: hits excluidos tras consulta pueden ocupar capacidad | ≤1 por invocación de HasLineOfSight |
| Perception.cs:43 | IsNoiseOccluded | NoiseEmitter.NoiseEmitted → HandleNoise → IsNoiseOccluded | vivo, evento sin visión y dentro del radio | Raycast | máximo una por evento elegible, distancia no cero | worldLayerMask, ContactFilter2D | excluidos | noiseOcclusionHits[16] | sin array nuevo en sitio | EA-13: muro puede quedar fuera | ≤1 por evento elegible |

EA-04: `HitPlayerInRange` se repite en pasos activos hasta acertar y solo entonces evita nuevas consultas; impacto GC y frecuencia real PROFILER_REQUIRED. EA-11: `Awake` 212–219 busca Player una vez si target es nulo; no se ha identificado búsqueda de reacquisición en BasicEnemyAI. Cuando target desaparece `CanSeePlayer` 1144–1149 devuelve false; no inferir reacquisición automática. EA-13 mantiene P2 provisional: las omisiones visuales y acústicas se reprodujeron históricamente en montajes sintéticos; frecuencia e impacto en gameplay siguen PROFILER_REQUIRED. TargetMemory `Remember/Clear` almacena posición sin consulta física; se alimenta por visión/ruido. `UpdateMovement` llama `CanSeePlayer` antes de comprobar knockback y recovery, y `Update` refresca el reloj: escala local cero no deshabilita callbacks ni garantiza ausencia de consultas. La frecuencia y el impacto reales requieren medición.

#### F5.0.2-B.1 — rutas pendientes y cotas

| Método y línea | Llamadores y condiciones | Delegación, física y memoria | Tiempo/frecuencia |
|---|---|---|---|
| ShouldTurnAround 857 | UpdateMovement 408 o UpdateDisengage 1131; Patrol, Chase, Disengage | límite de patrulla retorna antes; si no, IsWallAhead → GetAllowedHorizontalDistance hace hasta un Cast buffer 4; si no hay pared, HasGroundAhead hace hasta un Raycast buffer 4. Filtro mundo sin triggers; ambos buffers reutilizados, sin array nuevo en sitio. | hasta una invocación por FixedUpdate de este controlador; sin lectura directa de reloj |
| MoveHorizontally 871 | UpdateMovement 424 o UpdateDisengage 1135, si dirección y comprobaciones permiten movimiento | GetAllowedHorizontalDistance hace un Cast buffer 4 con filtro mundo sin triggers; MovePosition si distancia permitida no es aproximadamente cero. No crea array. | hasta una invocación por FixedUpdate; distancia recibe velocidad × fixedDeltaTime local, que es cero a escala cero; aun así se invoca Cast con separación de contacto |
| HandleDamage 455 | evento DamageableDummy.Damaged, suscripción OnEnable 229; rechaza muerto/daño no positivo y omite visión si ya alertado | FaceAttacker y cancelaciones; CanSeePlayer → Perception.HasLineOfSight realiza hasta un Raycast buffer 8, filtro mundo sin triggers; si ve, TargetMemory.Remember por UpdateLastKnownPlayerPosition. No crea array de consulta en sitio. | por evento de daño, no por frame; no lee reloj directamente, pero puede preparar hitRecoveryPending |
| RespawnAfterDeath 556 | corrutina iniciada una vez por HandleDeath 534, con guardia respawnRoutine | no hace consultas físicas; SetEnemyVisible, RestoreFullHealth, TargetMemory.Clear y cancelaciones; restaura posición, velocidades, collider y estado Patrol. El iterador y dos `new WaitForSecondsRealtime` son objetos administrados por muerte; coste real PROFILER_REQUIRED. | esperas de tiempo real global, no EnemyLocalClock; duración efectiva depende de planificación de corrutinas |

**Cotas por invocación, no tasas observadas:** Update 246 solo refresca reloj: 0 consultas. Por FixedUpdate vivo, visión inicial ≤1 y una visión adicional por FinishDetectionReaction **o** StartTelegraph: ≤2 rayos de visión. El primero termina en Chase y el segundo requiere Stop; no se suman como tres. Según ruta, locomoción hace ≤2 casts y ≤1 rayo de suelo; o ataque activo hace ≤1 overlap. Así la cota conservadora conjunta es ≤5 consultas por FixedUpdate (2 visión + 2 cast + 1 suelo); overlap de ataque y desplazamiento son excluyentes en ese paso. En Stop/ataque hasta 2 consultas de visión o 1 visión + 1 overlap; en Disengage hasta 1 visión + 2 casts + 1 suelo; durante recovery que sigue activo hasta 1 visión y ninguna locomoción/ataque. Los retornos por muerto, bloqueo, pérdida, espera y filtros pueden reducirlas. Al completar recovery puede continuarse al resto de UpdateMovement ese mismo paso. Las consultas que pudiera provocar código externo reentrante o DamageableDummy se cuentan aparte, no en esta cota del controlador.

Por evento de ruido, HandleNoise puede ejecutar ≤1 visión y, si no ve y ruido está en radio, ≤1 rayo de oclusión; por evento Damaged, ≤1 visión; por muerte/respawn, cero consultas directas en estas rutas. Múltiples eventos o pasos por frame hacen que no exista máximo por frame renderizado derivable sin limitar su número. Si N enemigos ejecutan simultáneamente el caso de cota de cinco por paso, el máximo conservador es 5N: N=1/10/25/50/100 → 5/50/125/250/500; no implica que todos alcancen la cota o que FixedUpdate ocurra una vez por frame. Frecuencias efectivas, hits, asignación real y CPU: PROFILER_REQUIRED.

**Escala local cero — inspección estática:** `EnemyLocalClock` (`IDamageable.cs:35`) detiene avance de `time` y `unscaledTime` locales y devuelve fixedDeltaTime/unscaledDeltaTime cero; no inhibe callbacks. Permanecen Update/FixedUpdate, Refresh, visión, decisiones cuyo umbral ya esté satisfecho, casts condicionales, visuales, eventos de ruido/daño y posible overlap; los plazos locales futuros no avanzan hasta restaurar escala. La consulta de pared/suelo puede seguir ejecutándose y MoveHorizontally puede lanzar cast pese a distancia cero. DamageableDummy tiene reloj/escala propios y mínimo 0,01; knockback y atracción pueden progresar, stagger usa tiempo global, y su física es independiente. Las dos esperas de muerte usan WaitForSecondsRealtime y pueden avanzar con el reloj enemigo congelado; el estado habilitado y planificación de Unity condicionan ejecución. F4.4 documenta pruebas dirigidas y limitaciones en `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`; no extrapolar esas pruebas a todas las combinaciones ni confundirlas con esta inferencia estática.
### F5.0.2-I — BugCrawlerAI: consultas

**3 puntos directos, 0 delegados**, ninguna API retorna un array nuevo de resultados. `surfaceHits[16]` y `movementHits[16]` se reutilizan; `obstacleHits` es `List<RaycastHit2D>` reutilizada con **capacidad inicial 16**, no límite fijo (`BugCrawlerAI.cs:46–48`). Si Unity necesita más capacidad la lista puede crecer y asignar; coste real PROFILER_REQUIRED. Los arrays fijos pueden truncar hits sin detección de lleno ni fallback; un obstáculo/suelo puede quedar omitido después del filtrado, riesgo potencial sin atribuir EA-09 a este controlador.

| Archivo:línea / método | Cadena y condición | API / frecuencia | Filtro / triggers / buffer | Memoria / saturación / tiempo |
|---|---|---|---|---|
| BugCrawlerAI.cs:327 TryFindInternalCorner | FixedUpdate → FollowSurface, adherido y distancia positiva, tras prueba de obstáculo móvil | Collider2D.Cast tangencial, ≤1/paso; elige normal opuesta y hit válido más próximo | CreateWorldFilter: worldLayerMask, triggers false; movementHits[16] | sin array nuevo; truncamiento posible; distancia usa fixedDeltaTime local |
| BugCrawlerAI.cs:471 TryRaycastSurface | Start o respawn → TryAttachToNearbySurface; FixedUpdate → reenganche o FollowSurface → suelo/esquina/reenganche | Physics2D.Raycast; hasta 16 por búsqueda radial, más hasta 2 en FollowSurface; rechaza dirección o distancia degenerada | filtro mundo sin triggers; surfaceHits[16] | sin array nuevo; filtrado posterior puede perder superficie; reenganche no exige avance de reloj local |
| BugCrawlerAI.cs:539 IsBlockedByMovableObstacle | FollowSurface antes de moverse; MoveToSurfacePose en esquina/superficie; TryAttachToNearbySurface tras encontrar superficie | Collider2D.Cast con List, ≤2 por FixedUpdate en las rutas pertinentes; evita consulta si desplazamiento ≤epsilon | ContactFilter2D sin máscara de capa explícita (`useLayerMask=false`), triggers false; List capacidad inicial 16 | lista crece según necesidad, sin truncamiento por capacidad inicial fija; posible asignación al crecer PROFILER_REQUIRED |

`IsValidSurface` 494 excluye propio/hijos, trigger, PlayerHealth, DamageableDummy, objetos `IBugCrawlerObstacle` y cuerpos dinámicos; `IsMovableObstacle` 522 busca interfaz en ancestros y el cast de obstáculos no está limitado a worldLayerMask. No se contabiliza dos veces un punto que aparece en varias cadenas.

#### Locomoción, contacto y ciclo

`Awake` 78 cachea cuerpo/círculo/daño, posición y rotación; `Start` 94 intenta adherirse y programa decisiones. Estados propios solo `Moving` y `Stopped`: no hay detección de jugador, persecución ni ataque. `FollowSurface` 269 usa tangente de la normal, detecta obstáculo móvil y esquina interior con cast; prueba superficie prevista con rayo, luego esquina exterior con otro rayo y, si falla, pierde adhesión y busca superficie radial. `AdvanceExternalCorner` 386 gira normal progresivamente; `MoveToSurfacePose` 562 comprueba obstáculo móvil y usa Rigidbody2D.MovePosition/MoveRotation. `TurnAwayFromObstacle` invierte dirección y anula velocidades; decisiones aleatorias también paran o invierten. La rotación sigue la normal de superficie, no se limita a suelo horizontal.

`EnemyContactDamage.cs:18–39`, presente en prefab, recibe OnCollisionStay2D: si no está muerto, busca PlayerHealth en padre y llama TakeDamage; sin cooldown propio ni trigger. Hay como máximo un intento por callback elegible, pero `PlayerHealth.cs:88–130` puede rechazarlo por escudo, dash, invulnerabilidad, muerte o inmunidad, o absorberlo. No implica daño efectivo; frecuencia de callbacks, coste de búsqueda y asignaciones PROFILER_REQUIRED. `ENEMY_AI_F4_COMBAT_REPORT.md:28,49` documenta el contrato, no una tasa medida.

Crawler no suscribe Damaged; `FixedUpdate` comprueba knockback/pull y pierde adhesión, o retorna durante stagger. `HandleDeath` 612 inicia `RespawnAfterDeath` 624 con iterador y dos WaitForSecondsRealtime; restaura posición, rotación, velocidades, salud, collider, visibilidad, adhesión y decisiones. Puede intentar hasta 16 raycasts y un cast de obstáculo al reenganchar; objetos de espera/corrutina son asignaciones por muerte. `ENEMY_AI_F4_CONDITIONAL_CLOSEOUT_REPORT.md` registra movimiento inicial histórico y bloqueo posterior de validación BugCrawler, sin inferir regresión integral ni ejecutar infraestructura suspendida.

#### Prefab, escala cero y cotas

`Assets/Prefabs/Enemies/Melee/BugCrawler.prefab:135–152`: moveSpeed 1,5, adhesionDistance 0,06, surfaceProbeDistance 0,2, cornerProbeDistance 0,25, reattachSearchDistance 1,25, worldLayerMask todas las capas, decisión 1,5–4 s y variación ±12 %. CircleCollider2D no trigger radio local 0,26, Rigidbody2D cinemático, gravedad 0, simulado, contactos cinemáticos completos y detección continua (`:48–102`); daño contacto 1 (`:168`). Tiene SpriteRenderer y **no Animator serializado**. El controlador implementa `ITimePulseTarget` e `IMagneticPullTarget`; capacidades condicionadas por DamageableDummy.

A escala local 0 se congela avance de `Time.time`, `Time.unscaledTime` y distancia de movimiento. Si está adherido, el retorno por distancia ≤epsilon evita FollowSurface y sus consultas; si está desprendido, `FixedUpdate` sigue intentando hasta 16 rayos y un cast de obstáculo al reenganchar, y puede establecer posición/rotación. Pull/knockback, daño y contacto tienen dependencias externas; DamageableDummy aplica mínimo propio 0,01. El reloj global de WaitForSecondsRealtime permite progresar respawn pese a escala local cero. F4.4 caracteriza estas fuentes y no acredita congelación física universal (`ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md:28`); no extrapolar a pruebas no ejecutadas.

**Cotas conservadoras por callback propio:** Update refresca reloj y hace 0 consultas. Start, respawn o FixedUpdate desprendido: ≤16 raycasts + ≤1 cast móvil = 17. FixedUpdate adherido en movimiento: peor ruta `FollowSurface` tras fallo de esquina externa y reenganche radial: ≤18 raycasts (suelo previsto, esquina externa y 16 radiales) + ≤3 casts (obstáculo inicial, esquina interior y obstáculo del reenganche) = **21**. Ruta de avance en esquina ya iniciada: ≤1 cast móvil; parado, knockback/pull o stagger: 0 consultas propias en ese FixedUpdate. Cambios de dirección sin movimiento no añaden consultas. Se omiten llamadas externas y callbacks de física; no hay cota por frame renderizado sin limitar pasos y eventos.

| Crawler N | Peor ruta FollowSurface ≤21N / FixedUpdate | Desprendido ≤17N / FixedUpdate, también a escala 0 |
|---:|---:|---:|
| 1 | 21 | 17 |
| 10 | 210 | 170 |
| 25 | 525 | 425 |
| 50 | 1050 | 850 |
| 100 | 2100 | 1700 |

Las cotas suponen que todos recorren la rama máxima y las consultas no son degeneradas; no son tasas observadas. Contacto y daño dependen de número de callbacks; no existe Handler Damaged con consulta propia. Frecuencia efectiva, CPU, GC, ocupación de buffers y callbacks PROFILER_REQUIRED. **GO_F5_0_BUG_CRAWLER_STATIC_AUDIT_COMPLETE** para el alcance individual; F5 general continúa sin consolidar.

### F5.0.2-H — BasicEnemyMeleeAI: consultas

**3 puntos directos, 0 delegados**, ninguna API devuelve un array nuevo: `castHits[12]` es reutilizado por instancia (`BasicEnemyMeleeAI.cs:76`), compartido entre visión, pared y suelo. Las dos sobrecargas RaycastNonAlloc usan `obstacleMask` y triggers según `Physics2D.queriesHitTriggers`, luego excluyen triggers en bucle; el cast usa ContactFilter2D con máscara y `useTriggers=false`. Llenar el buffer puede omitir un hit válido; no hay detección de saturación, ampliación ni fallback. Filtrar después no recupera lo omitido. CPU, GC y ocupación real PROFILER_REQUIRED.

| Archivo:línea / método | Cadena y estado | API / condición | Filtro / buffer | Frecuencia y tiempo |
|---|---|---|---|---|
| `BasicEnemyMeleeAI.cs:345` HasLineOfSight | Update → CanDetectTarget desde Idle/Patrol/Return; también UpdateChaseDecision y UpdateRecovery; ResumeAfterInterruption → CanDetectTarget | RaycastNonAlloc, target válido, distancia no cero; ignora self/hijos, target/hijos y triggers | obstacleMask, castHits 12; triggers inicialmente sujetos a ajuste global | hasta 2 por Update si detección entra en Chase y UpdateChaseDecision consulta otra vez; Recovery y Hurt hasta 1; sin temporizador propio de consulta |
| `BasicEnemyMeleeAI.cs:517` GetAllowedHorizontalDistance | FixedUpdate → UpdatePatrolMovement / MoveTowardTarget / MoveTowardPatrolCenter → IsBlocked o MoveHorizontally | Collider2D.Cast; pared o distancia solicitada, filtra propios/target y normal | obstacleMask, ContactFilter2D sin triggers, castHits 12 | hasta 2 casts por FixedUpdate; movimiento usa fixedDeltaTime local |
| `BasicEnemyMeleeAI.cs:543` HasGroundAhead | FixedUpdate → locomoción → IsBlocked, solo si cast no bloquea | RaycastNonAlloc hacia abajo, filtra triggers/propios/target | obstacleMask, castHits 12; triggers globales inicialmente | hasta 2 por paso en Patrol con dos direcciones; 1 en Chase/Return |

`Awake` 105 cachea componentes, fija origen, reloj, facing y desarma; OnEnable 130 suscribe daño/muerte e inicia Idle; Update 154 busca target, detecta, decide Chase/Return/Attack/Recovery; FixedUpdate 195 mueve en Patrol/Chase/Return. `RefreshTarget` 305 busca Player por etiqueta **cada Update vivo con target inválido**, sin retry; coste y frecuencia efectiva PROFILER_REQUIRED. `SetFacing` cambia flip y posición local de hitbox. `UpdateChaseDecision` 360 usa distancia y gracia local de visión, `UpdateReturnDecision` 424 y `MoveTowardPatrolCenter` 481 gobiernan retorno. Las consultas de la misma llamada delegada no se cuentan dos veces.

#### Combate y variantes

`UpdateChaseDecision` 360 inicia ataque si target válido, distancia ≤attackRange y visión vigente; `EnterAttack` desarma y fija fin local. `BasicEnemyMeleeAnimationRelay.cs` reenvía eventos abrir, cerrar y completar; `UpdateAttack` 384 también invoca los tres al alcanzar windup, fin de ventana y duración, con guardias. `MeleeWeaponHitbox.cs:31–82` arma collider trigger, limpia HashSet de PlayerHealth e intenta daño en OnTriggerEnter2D/Stay2D; `Add` evita repetir intento por objetivo en una ventana, independientemente de si PlayerHealth acepta daño. El crecimiento del HashSet puede asignar; cantidad de callbacks/GC PROFILER_REQUIRED. `EnterRecovery` fija `attackCooldown` local; `UpdateRecovery` vuelve a evaluar visión y rango. Las consultas explícitas pertenecen al controlador; callbacks de hitbox y física de DamageableDummy se contabilizan aparte.

Prefabs reales bajo `Assets/Prefabs/Enemies/Melee/`: `BasicEnemy_Melee.prefab` (Deku), `BasicEnemy_Melee_Champes.prefab`, `BasicEnemy_Plant.prefab`. Los tres serializan patrolSpeed 1,5, chaseSpeed 3,5, returnSpeed 1,5, patrolDistance 2,5, detección 5, pérdida 7, máscara obstacleMask todas las capas, daño 1 y cooldown 1,5; Rigidbody2D cinemático, gravedad 0 y collider de cuerpo no trigger. Hitboxes locales son BoxCollider2D trigger inicialmente deshabilitados; tamaños serializados locales, sujetos a escala de jerarquía.

| Variante | Idle normal | Collider cuerpo local | Hitbox local | Alcance / windup / activo / duración | Animator |
|---|---|---|---|---|---|
| Deku | 2–4 s | 0,50390536 × 0,50390536 | 1,1 × 0,8 | 1,1 / 0,25 / 0,08333334 / 0,4166667 | `2f7f7b489a774df0b1c85d6c1d1c3e71` |
| Champes | 5–7 s | 0,62 × 0,92 | 0,95 × 0,55 | 1,15 / 0,33333334 / 0,083333336 / 0,5 | `6313a1f060ba65c4d82041adbe7fbb51` |
| Plant | 5–7 s | 0,48 × 0,68 | 2,2 × 0,85 | 1,1 / 0,25 / 0,33333334 / 0,6666667 | `e8032202e460d2546b2ce52d9d0ef3aa` |

Clips `Assets/Art/EnemyAnimations/Forest/{Deku,Champes,Plant}/Animations/*_Attack.anim` contienen eventos Open/Close/Complete. Plant activa `enableSpecialIdle`, espera 4 s locales durante Idle y reproduce Idle2 durante hasta 7,8 s locales; `Plant_Idle2.anim:96` completa mediante evento, con fallback temporizado (`UpdateIdle` 270). Se ejecuta una vez por entrada a Idle y puede interrumpirse al detectar objetivo. No se afirma sincronización o coste medido de clips solo por inspección; F4.5/F4.6 mantienen límites de validación propios de cada variante.

#### Tiempo, ciclo y cotas

`HandleDamage` 652 cancela ataque, orienta y entra Hurt por el máximo de hurtDuration y stagger; `HandleDeath` 669 desarma y arranca `DeathAndRespawnRoutine` 682. La corrutina crea dos `WaitForSeconds` **de tiempo global escalado**, no WaitForSecondsRealtime: oculta visual/collider y restaura posición, salud e Idle. Pull se delega a DamageableDummy y cancela ataque; FixedUpdate retorna durante knockback/stagger, pero no comprueba explícitamente `IsBeingMagneticallyPulled`. No presumir que todo desplazamiento queda bloqueado por este controlador durante pull.

A escala local 0, `localClock.unscaledTime` y fixedDeltaTime se congelan; Update/FixedUpdate, búsqueda por etiqueta y consultas pueden seguir. `GetAllowedHorizontalDistance` se llama incluso con distancia de movimiento cero; las comprobaciones de pared/suelo también pueden continuar. Los plazos locales futuros de ataque, Recovery, Idle2 y búsqueda de salida no avanzan; umbrales ya satisfechos pueden ejecutar decisiones. Animator.speed se fija a 0, sin impedir necesariamente eventos ya entregados o callbacks externos; una hitbox armada puede recibir triggers. DamageableDummy usa mínimo independiente 0,01; espera de muerte depende del tiempo global escalado. F4.4 observó Recovery Melee congelado y reanudado con entrada por reflexión (`ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md:56,83`); F4.5 conserva límites de escenarios y no acredita todas las combinaciones de habilidades.

Por **Update**, hasta 2 raycasts de visión si Idle/Patrol/Return detecta y la misma iteración ya procesa Chase; Chase, Recovery al vencer o Hurt al salir hacen hasta 1; Attack hace 0 consultas propias. Por **FixedUpdate**, Patrol hasta 4 consultas (2 casts y 2 rayos de suelo en dos direcciones); Chase/Return hasta 3 (2 casts y 1 rayo); Idle/Attack/Recovery/Hurt cero. Los dos callbacks no equivalen a un frame, y eventos de daño/trigger y DamageableDummy se cuentan aparte. HandleDamage no consulta Physics2D; cada callback de hitbox hace hasta un intento por objetivo aún no registrado. Escala local cero no elimina necesariamente las cotas de consultas.

| N | Visión ≤2N / Update | Patrol ≤4N / FixedUpdate | Chase/Return ≤3N / FixedUpdate |
|---:|---:|---:|---:|
| 1 | 2 | 4 | 3 |
| 10 | 20 | 40 | 30 |
| 25 | 50 | 100 | 75 |
| 50 | 100 | 200 | 150 |
| 100 | 200 | 400 | 300 |

Son cotas condicionadas, no frecuencias observadas ni garantía de sincronía; detección, geometría, retornos y estados pueden reducirlas. Riesgo de truncamiento de buffer 12 y búsquedas repetidas son hechos/hipótesis estáticas, no nueva incidencia resuelta; frecuencias efectivas, CPU, GC, ocupación y callbacks PROFILER_REQUIRED. **GO_F5_0_BASIC_ENEMY_MELEE_STATIC_AUDIT_COMPLETE** para el alcance individual; F5 general continúa parcial.

Queda pendiente precisar para los otros controladores de este grupo sus cadenas de llamada, máscaras, saturación y callbacks.

## F5.0.1 — progreso grupo B

| Controlador | Entradas observadas | Consultas por ruta |
|---|---|---|
| ForestAssassinAI | Awake 118, OnEnable 136, OnDisable 147, Update 161, FixedUpdate 199, eventos 226/233/238, HandleDamage 665, HandleDeath 674, corrutina 683 | GetAllowedHorizontalDistance: cast 455; HasGroundAhead: SpatialQueries.Raycast 474; TryFindGroundedPlacement: raycast 527; HasFullGroundSupport: raycast 561 por lado, máximo dos; IsPlacementClear: overlap 583. Buffer cast y overlap 16, filtro `CreateWorldFilter` 613. Destino dependiente de candidato; soporte y ocupación cortocircuitan. EA-09. |
| BlinkMeleeAI | Awake 113, OnEnable 137, OnDisable 146, Update 159, FixedUpdate 164, HandleDeath 895, corrutina 908 | TryFindGroundedPlacement: SpatialQueries.Raycast 547; IsPlacementClear: OverlapBox 584; HitPlayerInRange: OverlapBox 758; GetAllowedHorizontalDistance: cast 836; HasGroundAhead: raycast 867. Buffers reutilizados 16, EA-09; consulta de ataque y destino comparten overlap, filtros y condiciones difieren. |
| FlyingEnemyAI | Awake 73, OnEnable 84, OnDisable 91, Update 103, FixedUpdate 108, HandleDamage 449, HandleDeath 463, corrutina 474 | MoveSafely: cast 285; HasLineOfSightToTarget: raycast 344; buffers 8, filtro mundo 319. Búsqueda de objetivo global con intervalo no escalado 424–442. Estado/objetivo determinan consultas, frecuencia real PROFILER_REQUIRED. |

### F5.0.2-G — FlyingEnemyAI: consultas y locomoción

**2 puntos directos, 0 delegados**, ninguna API retorna array nuevo: buffers `movementHits[8]` y `lineOfSightHits[8]` se crean por instancia y se reutilizan (`FlyingEnemyAI.cs:43–44`). `ContactFilter2D` es struct. Se excluyen consultas autónomas de DamageableDummy; no hay llamadas a Perception/SpatialQueries.

| Archivo:línea / método | Cadena y estado | API / condición y frecuencia | Filtro / triggers / buffer | Memoria / saturación / tiempo |
|---|---|---|---|---|
| `FlyingEnemyAI.cs:285`, `MoveSafely` 276 | FixedUpdate → UpdateFlight → UpdatePatrol, UpdateChase o UpdateReturnToPatrol; Patrol/Chase/ReturnToPatrol | Collider2D.Cast; ≤1 por paso, solo dirección y distancia mayores que epsilon; normaliza y filtra dirección opuesta | CreateWorldFilter 319, worldLayerMask, triggers false, movementHits 8 | sin array nuevo; sin aviso/reintento al llenarse, posible obstáculo omitido; distancia depende de fixedDeltaTime local |
| `FlyingEnemyAI.cs:344`, `HasLineOfSightToTarget` 329 | FixedUpdate → UpdateFlight → CanSeePlayer; Damaged → HandleDamage → CanSeePlayer | Physics2D.Raycast; target dentro de detectionRange y distancia no cero; ≤1 por paso o callback daño | mismo filtro, triggers false; lineOfSightHits 8 | sin array nuevo; filtra self/hijos, target/hijos y DamageableDummy después; saturación puede ocultar muro; sin recuperación. Frecuencia dinámica PROFILER_REQUIRED |

`Awake` 73 cachea componentes, origen y escala visual y resuelve target. `Update` 103 refresca reloj; `FixedUpdate` 108 refresca, retorna por muerte, pull, knockback o stagger, busca target y llama UpdateFlight 151. Patrulla 256 mueve horizontal entre extremos; Chase 209 normaliza vector bidimensional hacia target y mantiene distancia mínima; ReturnToPatrol 225 interpola dirección y velocidad hacia origen. Las rutas son excluyentes por paso, salvo transición de estado que continúa en una de ellas; cada una llama MoveSafely a lo sumo una vez. `MovePosition` se usa para movimiento permitido y snap directo a origen dentro de tolerancia; `FaceDirection` 410 ajusta escala local del visual, no rota Rigidbody2D. Vector2.Distance, magnitude, normalización, Lerp y SmoothStep son operaciones condicionadas por estado; impacto CPU PROFILER_REQUIRED.

`ResolveTarget` 435 busca por etiqueta en Awake si falta, y `TryResolveMissingTarget` 424 reintenta con `UnityEngine.Time.unscaledTime` global y mínimo 0,1 s; también puede llamarse desde HandleDamage. `CanSeePlayer` primero verifica rango y después raycast; pérdida sostenida usa gracia local 0,35, `ExitCombat` y retorno interpolado 0,6 locales. EA-11 sigue pendiente de medición; la resolución no garantiza frecuencia real ni selección con varios jugadores.

#### Contacto, daño y ciclo de vida

Los tres prefabs incluyen `EnemyContactDamage`: `OnCollisionStay2D` (`EnemyContactDamage.cs:18–39`) retorna si DamageableDummy está muerto, busca `PlayerHealth` en padre del collider y llama `TakeDamage` con dirección horizontal; no implementa callbacks trigger ni cooldown propio. Es **un intento por callback elegible**, no un golpe garantizado: `PlayerHealth.cs:85–130` puede rechazar por escudo, dash, muerte, inmunidad o invulnerabilidad de `Time.time`, o absorber daño. GetComponentInParent se repite por callback, sin consulta Physics2D explícita; frecuencia de callbacks, asignaciones internas y salud efectivamente perdida PROFILER_REQUIRED. `ENEMY_AI_F4_COMBAT_REPORT.md:28,49` caracteriza el contrato histórico; no demuestra frecuencia de contacto ni equivale a regresión integral F4.8.

`OnEnable` 84 suscribe Damaged/Died; `HandleDamage` 449, si daño positivo y vivo, intenta resolver target y puede hacer un raycast de visión y entrar en Chase. `FixedUpdate` interrumpe vuelo durante pull, knockback y stagger, cuyas reglas/movimiento corresponden a DamageableDummy. `HandleDeath` 463 inicia una corrutina; `RespawnAfterDeath` 474 usa dos `WaitForSecondsRealtime`, restaura posición, velocidades, salud, collider, visibilidad, estado Patrol y orientación. Iterador y esperas son objetos gestionados por muerte; GC real PROFILER_REQUIRED.

Escala local cero detiene avance de reloj y distancia solicitada de vuelo; `MoveSafely` retorna antes del cast cuando distancia ≤epsilon. Update y FixedUpdate siguen ejecutándose si habilitados, igual que búsqueda global no escalada, visión y callbacks externos; `UpdateReturnToPatrol` puede hacer snap a origen aun con escala cero si ya está dentro de tolerancia. DamageableDummy tiene mínimo de escala 0,01 y sus propias reglas; esperas de respawn son tiempo real. No se afirma inmovilidad física absoluta ni se atribuye al controlador el coste de sus dependencias. El antecedente F4.4 conserva límites de pruebas y activación integral pendiente (`ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`); esta conclusión procede de inspección estática.

#### Variantes y escalabilidad

Comparación textual completa de los tres YAML en `Assets/Prefabs/Enemies/Flying/`: difieren en nombre, tamaño BoxCollider2D, escala visual, sprite y GUID de Animator; el resto serializado coincide. Los tres usan Rigidbody2D cinemático (`m_BodyType: 1`), simulado, gravedad 0, `m_UseFullKinematicContacts: 0`, mismo material y restricciones; BoxCollider2D no trigger, máscara mundo `4294967295`, daño de contacto 1 y mismo controlador/interfaces temporales. En los tres: velocidad patrulla 1,5, persecución 2,5, distancia patrulla 2,5, detección 6, pérdida 8, distancia mínima 1,25, tolerancia 0,1. El tamaño local del collider afecta geometría y candidatos físicos; raíz tiene escala (1,2; 0,75), por lo que no confundir tamaño serializado con bounds en mundo.

| Prefab | Tamaño local BoxCollider2D | Escala visual local x/y | Animator controller GUID |
|---|---|---|---|
| FlyingEnemy | 0,36493972 × 0,36493972 | 0,36493972 / 0,5474096 | `64a6f197fa1b4a548fe1d181bad81578` |
| FlyingEnemy02 | 0,34282216 × 0,34282216 | 0,34282216 / 0,51423323 | `1f0c3f1f680743e892c498f40064de4f` |
| FlyingEnemy03 | 0,43120044 × 0,43120044 | 0,43120044 / 0,5605606 | `fa459515c1db4934b161a4d358a519a4` |

Los sprites y controladores visuales difieren; su coste de animación no se deduce de los GUID. Geometría y escala pueden alterar contactos, casts y visibilidad, sin demostrar diferencia de rendimiento.

Por enemigo y FixedUpdate elegible: ≤1 visión + ≤1 cast = **2 consultas** en patrulla, persecución o retorno; `MoveSafely` evita cast si distancia es cero. Con escala local cero, cota propia ≤1 visión por FixedUpdate, aunque snap, contacto o física de DamageableDummy siguen siendo posibles. `Update` propio hace 0 consultas; `HandleDamage` hace ≤1 visión por evento. Un callback OnCollisionStay2D hace ≤1 intento de daño; cantidad de callbacks no se deduce del número de enemigos. Eventos externos y pasos por frame son variables.

| N | Visión + locomoción, ≤2N / FixedUpdate | Escala local cero, ≤N / FixedUpdate | Visión por N eventos de daño |
|---:|---:|---:|---:|
| 1 | 2 | 1 | 1 |
| 10 | 20 | 10 | 10 |
| 25 | 50 | 25 | 25 |
| 50 | 100 | 50 | 50 |
| 100 | 200 | 100 | 100 |

Son cotas estructurales condicionadas, no tasas ni suposición de que todos vean y se muevan. El filtrado posterior en buffers de 8 presenta riesgo potencial de omitir obstáculos, sin evidencia aquí de defecto real; no duplicar EA-13, que describe percepción Basic/Ranged. Frecuencias efectivas, CPU, GC, ocupación de buffers y callbacks de colisión son PROFILER_REQUIRED. **GO_F5_0_FLYING_ENEMY_STATIC_AUDIT_COMPLETE** para el alcance individual; EA-11 y las limitaciones funcionales históricas siguen vigentes.

### F5.0.2-E — BlinkMeleeAI: consultas

Alcance: controlador y SpatialQueries; consultas autónomas de DamageableDummy excluidas. **1 punto directo y 4 delegados**, ninguna API retorna array de resultados: `castHits` y `overlapHits` son reutilizados, capacidad 16 cada uno (`BlinkMeleeAI.cs:78–79`). `SpatialQueries.cs:7–14` solo reenvía, sin contar dos veces. ContactFilter2D es struct; su construcción no demuestra asignación en heap.

| Archivo:línea / método | Cadena y condición | API y frecuencia | Filtro / triggers / buffer | Saturación / tiempo |
|---|---|---|---|---|
| BlinkMeleeAI.cs:836 GetAllowedHorizontalDistance | FixedUpdate → UpdatePatrol/UpdateCombat → CanMoveHorizontally → IsWallAhead o MoveHorizontally | Collider2D.Cast directo; hasta 3/paso Patrol, 2 Combat | CreateWorldFilter: worldLayerMask, triggers false; castHits 16 | sin detección de lleno; filtra self/normal después. Desplazamiento usa fixedDeltaTime local |
| BlinkMeleeAI.cs:867 HasGroundAhead | FixedUpdate → UpdatePatrol/UpdateCombat → CanMoveHorizontally, tras pared libre | SpatialQueries.Raycast; hasta 2/paso Patrol, 1 Combat | filtro mundo sin triggers; castHits 16 | truncamiento posible; filtra sólidos después |
| BlinkMeleeAI.cs:547 TryFindGroundedPlacement | FixedUpdate → UpdatePatrol → TryFindPatrolTeleport o UpdateCombat → TryFindCombatTeleport | SpatialQueries.Raycast por candidato elegible, busca suelo válido más cercano, normal ≥0,6 | filtro mundo sin triggers; castHits 16 | puede omitir suelo; selección programada por tiempos locales |
| BlinkMeleeAI.cs:584 IsPlacementClear | búsqueda → TryFindGroundedPlacement o FixedUpdate → UpdateTeleport | SpatialQueries.OverlapBox tras suelo, y otra al terminar telegraph | filtro mundo sin triggers; overlapHits 16 | puede omitir obstáculo; sin recuperación al llenarse |
| BlinkMeleeAI.cs:758 HitPlayerInRange | FixedUpdate → UpdateAttack → HitPlayerInRange si targetHealth existe y no se acertó | SpatialQueries.OverlapBox hasta 1/paso activo | playerLayerMask, triggers true; overlapHits 16 compartido con destino | posible omisión de target; ataque usa `Time.time` local |

`AcquireTarget` 277 crea array `GetComponents<MonoBehaviour>` en adquisición; `TryFindCombatTeleport` 507 crea array de cinco offsets por búsqueda; `PropertyInfo.GetValue` 533 puede boxear float. Arrays de resultados no se crean en los cinco sitios físicos; CPU/GC real PROFILER_REQUIRED.

#### Teletransporte y saturación

`UpdateCombatState` 299 usa distancia de jugador, sin línea de visión. `UpdatePatrol` 335 programa chequeo aleatorio local y llama `TryFindPatrolTeleport` 463: hasta **6 muestras aleatorias + 32 muestras de reserva = 38 candidatos**. `TryFindPatrolPlacement` rechaza antes de consultar candidatos demasiado próximos. `UpdateCombat` 431 fija cooldown local antes de `TryFindCombatTeleport` 504: **5 offsets** delante del objetivo; con prefab `BlinkMelee.prefab:160–163`, distancia 1,5 y separación 0,45 producen 1,5; 1,95; 1,05; 2,4; 0,6. No hay predicción en cada frame. La búsqueda para en primer candidato aceptado; por candidato elegible hay hasta **1 raycast suelo + 1 overlap = 2 consultas**, sin rayos de apoyo bilateral: cotas **76 por intento de patrulla** y **10 por intento de combate**.

`BeginTeleport` 645 guarda destino y empieza telegraph; `UpdateTeleport` 654 al vencer no recalcula candidatos ni suelo: vuelve a llamar `IsPlacementClear` una vez y mueve solo si sigue libre; retorna siempre ese paso. Esta validación adicional está fuera de la cota de búsqueda, normalmente en paso posterior; incluso con telegraph cero `BeginTeleport` sale y UpdateTeleport ya se ejecutó ese paso. En una búsqueda de patrulla fallida el mismo FixedUpdate continúa con hasta 3 casts y 2 rayos de locomoción: **cota conservadora 81**. En combate fallido continúa con hasta 2 casts y 1 rayo: **13**. Éxito retorna tras búsqueda; paso de telegraph/revalidación ≤1, ataque activo ≤1; Update solo refresca reloj y no consulta. Los callbacks, candidatos y condiciones son mutuamente excluyentes donde se indica; no sumar indiscriminadamente.

EA-09: la máscara `worldLayerMask` del prefab incluye todas las capas (`BlinkMelee.prefab:172–174`); sin triggers. `IsSolidWorldCollider` 628 excluye propio, hijos, PlayerHealth, DamageableDummy y cuerpos dinámicos; `IsPlacementClear` 581 rechaza target y sólidos y compara AABB ampliada del collider del jugador. Buffers 16 se filtran después, sin detección de lleno ni reintento; pueden omitirse suelo u obstáculos. `AUDITORIA_ENEMY_AI.md:7` y `ENEMY_AI_F4_CHARACTERIZATION.md` registran omisión de obstáculo con overlap sintético y rechazo por suelo omitido; F4.3 preservó truncamiento (`ENEMY_AI_F4_SPATIAL_QUERIES_REPORT.md`). No se ha demostrado teletransporte incorrecto completo en gameplay; EA-09 abierta, ocupación e impacto reales PROFILER_REQUIRED.

#### Combate, ciclo y tiempo

`UpdateAttack` 696 usa flags de telegraph y ataque, `Time.time` local y `nextAttackTime`; al pasar a activo y cada paso activo invoca `HitPlayerInRange` 747 hasta acertar. El overlap de ataque incluye triggers y filtra al target/hijos después; `targetHealth.TakeDamage` se invoca una vez por ataque. No hay hitbox física propia ni estado Recovery independiente: al terminar activo se cancela y fija cooldown. `FixedUpdate` 164 cancela ataque y teleport ante pull, knockback o stagger; `TryBeginMagneticPull` 209 también cancela. No hay callback `Damaged` propio: se suscribe solo a `Died` en OnEnable 137. `HandleDeath` 895 inicia `RespawnAfterDeath` 908, con iterador y dos objetos WaitForSecondsRealtime por muerte, restablece cuerpo, collider, salud y comportamiento. Frecuencia de eventos y GC real PROFILER_REQUIRED.

A escala local 0, `EnemyLocalClock` deja de avanzar `time`, `unscaledTime` y fixedDeltaTime; Update/FixedUpdate, detección por distancia, búsqueda o validación ya debidas, y consultas de pared/suelo pueden continuar. No existe predicción continua. Telegraph, ataque y cooldown con plazos futuros quedan detenidos; un plazo ya satisfecho puede causar transición/consulta aun congelado. Los callbacks de daño del componente DamageableDummy y muerte dependen de sus emisores; este controlador detecta knockback/stagger/pull en FixedUpdate. DamageableDummy tiene mínimo de escala 0,01 y sus propios relojes; esperas de muerte son tiempo real global. F4.4 observó telegraph congelado con entrada por reflexión y posterior restauración (`ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`, evidencia `F4EnemyLocalClockPending.evidence.txt`); no demuestra cobertura natural completa ni ausencia universal de movimiento residual.

#### Comparación y escala

| Aspecto | BlinkMeleeAI | ForestAssassinAI, referencia F5.0.2-D |
|---|---|---|
| Candidatos / consultas por candidato | patrulla ≤38, combate ≤5; ≤2 | ≤5; ≤4, incluyendo dos apoyos |
| Buffers / EA-09 | cast 16, overlap 16 compartido con ataque; sin recuperación al llenarse | cast 16, overlap 16; sin recuperación al llenarse |
| Frecuencia | búsqueda solo al vencer controles de patrulla/combate; revalidación al terminar telegraph | predicción por Update vivo con objetivo válido, más recálculo al terminar Blink |
| Cota búsqueda / callback | 76 patrulla, 10 combate; FixedUpdate ≤81 o ≤13 al fallar y caminar | 20 por búsqueda, Update ≤40; FixedUpdate Patrol ≤5 |
| Tiempo | relojes locales, telegraph unscaled local y ataque scaled local | reloj local unscaled en blink/ataque/recovery; Animator.speed también se ajusta |

| Enemigos N | Patrulla: ≤81N consultas / FixedUpdate | Combate: ≤13N consultas / FixedUpdate |
|---:|---:|---:|
| 1 | 81 | 13 |
| 10 | 810 | 130 |
| 25 | 2025 | 325 |
| 50 | 4050 | 650 |
| 100 | 8100 | 1300 |

Son máximos estructurales condicionados, no carga observada; dependen de tiradas aleatorias, candidatos, geometría, estados y llamadas. Frecuencias efectivas, CPU, GC y ocupación real de buffers son PROFILER_REQUIRED. **GO_F5_0_BLINK_MELEE_STATIC_AUDIT_COMPLETE** para el alcance individual; EA-09 sigue abierta y F5 general continúa parcial.

### F5.0.2-D — ForestAssassinAI: consultas

Alcance: controlador y SpatialQueries, no consultas autónomas de DamageableDummy. **1 punto directo y 4 delegados**, ninguna API retorna un array nuevo de resultados. `castHits` y `overlapHits` son arrays reutilizados de 16 (`ForestAssassinAI.cs:86–87`); SpatialQueries.cs:7–14 solo reenvía, sin duplicar consulta. `CreateWorldFilter` 613 usa `worldLayerMask` y `useTriggers=false`; sus struct no prueban asignación de heap. En los cinco sitios no hay detección de saturación, ampliación ni reintento con buffer mayor; al llenarse puede omitirse un hit válido. Coste y ocupación real PROFILER_REQUIRED.

| Archivo:línea / método | Cadena y estado | API y condición | Filtro / buffer / límite |
|---|---|---|---|
| ForestAssassinAI.cs:455 GetAllowedHorizontalDistance | FixedUpdate → UpdatePatrolMovement o MoveTowardTarget → IsBlocked o MoveHorizontally; Patrol/Chase | Collider2D.Cast directo, distancia pared o desplazamiento; filtra self, hijos y target, normal opuesta | filtro mundo sin triggers; castHits 16; hasta 3 casts/paso Patrol, 2 Chase |
| ForestAssassinAI.cs:474 HasGroundAhead | FixedUpdate → movimiento → IsBlocked; Patrol/Chase | SpatialQueries.Raycast, solo si cast de pared no bloquea; primer suelo sólido válido | filtro mundo sin triggers; castHits 16; hasta 2/paso Patrol, 1 Chase |
| ForestAssassinAI.cs:527 TryFindGroundedPlacement | Update → UpdatePredictedBlinkDestination o UpdateBlink → TryFindBlinkDestination → candidato | SpatialQueries.Raycast, selecciona suelo válido más cercano y normal ≥0,6; si no hay, rechaza | filtro mundo sin triggers; castHits 16; 1/candidato |
| ForestAssassinAI.cs:561 HasFullGroundSupport | misma cadena → TryFindGroundedPlacement → HasFullGroundSupport | SpatialQueries.Raycast por cada lado; primer lado sin apoyo rechaza | filtro mundo sin triggers; castHits 16; ≤2/candidato |
| ForestAssassinAI.cs:583 IsPlacementClear | misma cadena → TryFindGroundedPlacement → IsPlacementClear después de ambos apoyos | SpatialQueries.OverlapBox; rechaza objetivo y sólidos válidos, luego compara AABB ampliada del collider del jugador | filtro mundo sin triggers; overlapHits 16; ≤1/candidato |

Los cuatro puntos delegados no asignan arrays de resultados; `TryFindBlinkDestination` sí crea un `float[5]` por invocación (`:490`), y `AcquireTarget` crea array `GetComponentsInParent<MonoBehaviour>` (`:262`); `PropertyInfo.GetValue` (`:516`) devuelve object, con posible boxing del float. `PlayState` (`:636–643`) interpola string al cambiar estado; coste real de asignación y reflexión PROFILER_REQUIRED.

#### Teletransporte y EA-09

`CanDetectTarget` 287 usa distancia y objetivo válido, sin raycast. `Update` 161–168 llama `UpdatePredictedBlinkDestination` 479 para cualquier estado vivo con target válido, no solo Chase/Blink. `UpdateChaseDecision` 292 exige persecución mínima, rango y cooldown local; `BeginBlink` 314 inicia telegraph. `UpdateBlink` 323 espera `stateEndsAt`, recalcula destino actual y ejecuta `body.position` si tiene éxito; fija cooldown local, o retry local al fallar, y pasa a Attack o Chase respectivamente. Prefab `BasicEnemy_ForestAssassin.prefab:285–302`: persecución mínima 0,15, blink duración 0,1, cooldown 2,5, retry 0,25 y máscara mundo todas las capas; configuraciones pueden variar.

`TryFindBlinkDestination` 484 crea cinco candidatos detrás de la orientación del target: offset, offset + spacing, max(0,2; offset − spacing), offset + 2 spacing, max(0,2; offset − 2 spacing). Con valores del prefab 0,85 y 0,3 son **0,85; 1,15; 0,55; 1,45; 0,25** unidades; no presupone que destinos sean distintos para cualquier configuración. Cada candidato realiza hasta **1 rayo de suelo + 2 rayos de apoyo + 1 overlap = 4 consultas**; retorna al primer suelo ausente, apoyo fallido, ocupación o candidato aceptado. AABB de jugador, GetComponent y selección de hits no añaden consultas Physics2D. Cota por búsqueda **20**, por Update hasta **40** cuando coinciden predicción y recálculo de Blink al terminar, con objetivo válido; si los primeros cuatro se rechazan tras overlap y el quinto llega a overlap, la cota estructural puede alcanzarse. La búsqueda prevista no mueve al enemigo y no está limitada por cooldown. `IsSolidWorldCollider` 606 excluye propios, triggers, PlayerHealth, DamageableDummy y cuerpos dinámicos; el overlap además rechaza target, luego AABB protege contra proximidad.

**EA-09 FUNCTIONAL_RISK:** 16 resultados y filtrado posterior pueden omitir obstáculo o suelo; no existe recuperación al alcanzar capacidad. `AUDITORIA_ENEMY_AI.md:7` y `ENEMY_AI_F4_CHARACTERIZATION.md` documentan disposición sintética en que overlap omitió obstáculo y aceptó caja ocupada, y otra con suelo omitido; F4.3 preservó este comportamiento (`ENEMY_AI_F4_SPATIAL_QUERIES_REPORT.md`). Son resultados de consulta en geometría artificial, no demostración de teletransporte incorrecto completo en gameplay. Impacto real y frecuencia PROFILER_REQUIRED; EA-09 no resuelta.

#### Combate, callbacks y reloj

`EnterAttack` 353 desarma y entra Attack tras Blink o al estar en rango durante cooldown; relay `ForestAssassinAnimationRelay.cs:9–11` llama eventos de apertura, cierre y fin. Apertura 226 arma `MeleeWeaponHitbox` una vez; `UpdateAttack` 345 únicamente cierra una ventana ya abierta y completa el ataque por tiempo, no abre hitbox por fallback. `EnterRecovery` 368 desarma y fija espera local `max(recoveryDuration, attackCooldown)`; `UpdateRecovery` 375 reanuda Chase o Idle. EA-03 sigue vigente: apertura depende de evento; incertidumbre causal Recovery y entradas artificiales permanecen en `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`, sin atribuir cierre causal al fallback.

`MeleeWeaponHitbox.cs:31–82`: Arm/Disarm limpia HashSet y habilita collider; OnTriggerEnter2D/Stay2D buscan PlayerHealth y registran intentos por objetivo, daño con owner null. Es callback de física, no consulta Physics2D explícita; crecimiento del HashSet puede asignar, frecuencia y GC PROFILER_REQUIRED. `HandleDamage` 665 cancela acciones, entra Hurt y fija temporizador; `HandleDeath` 674 inicia una corrutina con dos WaitForSecondsRealtime 683–700: objetos administrados por muerte; respawn restaura cuerpo, collider, salud e Idle. No añadir consultas físicas de DamageableDummy a las cotas del controlador.

Con escala local 0, `localClock.unscaledTime` y fixedDeltaTime se congelan; tiempos futuros de blink, retry, ataque, recovery y búsqueda no progresan. `Update` y FixedUpdate siguen llamados mientras habilitado: adquisición, detección por distancia, predicción y sus consultas pueden continuar; si un plazo ya está satisfecho puede ejecutarse una transición o dispararse el recálculo. `SetTimePulseScale` 219 fija Animator.speed a cero y pasa escala a DamageableDummy, cuyo mínimo independiente es 0,01; callbacks de daño y eventos externos siguen dependiendo de sus emisores. Una hitbox ya armada puede seguir recibiendo triggers; WaitForSecondsRealtime avanza con tiempo real y no con reloj local. Cero desplazamiento solicitado no demuestra ausencia de casts o de movimiento físico residual.

F4.4 observó en montajes dirigidos congelación del reloj y Animator y un impacto con hitbox activa durante congelación; varias entradas fueron por reflexión. Recovery tiene incertidumbre causal residual y no se extrapola cobertura natural integral. Ver `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md` y `ENEMY_AI_F4_DEFERRED_VALIDATION_REGISTER.md`.

#### Escalabilidad y cotas

Por enemigo vivo con target válido: Idle, Patrol, Chase, Attack y Recovery pueden ejecutar predicción en cada Update: hasta 20 consultas, incluso sin intento real; Blink al llegar al fin puede sumar recálculo hasta 40. Detección por distancia añade cero consultas. FixedUpdate Patrol: hasta 3 casts y 2 rayos de suelo (dirección inicial bloqueada, opuesta libre y cast de movimiento); Chase hasta 2 casts y 1 rayo; Idle/Blink/Attack/Recovery cero consultas propias en FixedUpdate. Eventos de animación/hitbox/daño no añaden consultas explícitas del controlador. Actualizaciones y pasos físicos no son equivalentes y pueden ocurrir en distinta cantidad por frame.

| Instancias N | Predicción, ≤20N / Update | Predicción + recálculo Blink, ≤40N / Update | Patrulla, ≤5N / FixedUpdate | Chase, ≤3N / FixedUpdate |
|---:|---:|---:|---:|---:|
| 1 | 20 | 40 | 5 | 3 |
| 10 | 200 | 400 | 50 | 30 |
| 25 | 500 | 1000 | 125 | 75 |
| 50 | 1000 | 2000 | 250 | 150 |
| 100 | 2000 | 4000 | 500 | 300 |

Estas cotas no suponen que todos entren en los estados o recorran todos los candidatos; dependen de objetivo válido, geometría, retornos y activación. CPU, GC, ocupación real de buffers, frecuencia efectiva y simultaneidad son PROFILER_REQUIRED. **GO_F5_0_FOREST_ASSASSIN_STATIC_AUDIT_COMPLETE** para el alcance individual; EA-03/09 permanecen abiertas y F5 general continúa parcial.

Los métodos SpatialQueries delegan una sola consulta a Physics2D, sin contabilizarla dos veces. Los demás controladores del grupo conservan sus pendientes previos.

## F5.0.1 — progreso grupo C

| Controlador | Entradas observadas | Consultas por ruta |
|---|---|---|
| RangedEnemyAI | Awake 221, OnEnable 242, OnDisable 250, Update 261, LateUpdate 266, FixedUpdate 271, HandleDamage 1706, HandleDeath 1787, corrutina 1803 | Visión y ruido delegados a Perception 615/965, buffers 8/16; cast 1637 y raycast suelo 1684, buffers 4 y filtro mundo 1696. Ráfagas instancian proyectil; frecuencias de estados y eventos PROFILER_REQUIRED. EA-05/13. |
| ForestArcherAI | Awake 66, OnEnable 76, OnDisable 82, FixedUpdate 88, evento 166, OnDamaged 318, OnDied 319 | IsClearSegment BoxCastAll 230; HasGroundAt RaycastAll 243 por pie; IsDestinationFree OverlapBoxAll 256; IsGrounded RaycastAll 272; HasShotLine RaycastAll 293. Máscara obstructionMask, resultados en arrays, triggers y propios filtrados posteriormente. Destino evalúa hasta 24 segmentos/candidato, soporte hasta dos rayos; cortocircuitos. Durante salto se comprueba segmento por paso condicionado. EA-02. |
| BurstTurretAI | Awake 58, Start 65, Update 71 | UpdatePlayerDetection 229 limita frecuencia con intervalo mínimo 0,02 s escalados; Raycast 310 con buffer 8 condicionado por objetivo. Ráfaga y proyectil por estado. EA-05/11. |

### F5.0.2-F — BurstTurretAI: detección y consultas

**1 punto Physics2D directo, 0 delegados**, ninguna API devuelve array nuevo. `BurstTurretAI.cs:44` reserva por instancia `RaycastHit2D[8]`, reutilizado. Se excluyen callbacks/física propios de los proyectiles; no hay otras consultas explícitas en el controlador.

| Archivo y método | Cadena / estado | API y condición | Filtro / triggers | Buffer / memoria y saturación | Frecuencia y reloj |
|---|---|---|---|---|---|
| `BurstTurretAI.cs:310`, `CanSeePlayer` 284 | `Update` → `UpdatePlayerDetection` → `CanSeePlayer`, cualquier estado; o `Update` → `UpdateBurst` → `FireProjectile` → `CanSeePlayer` | Physics2D.Raycast; objetivo válido, distancia dentro del rango y mayor que epsilon; disparo además exige plantilla y firePoint | `ContactFilter2D`, `worldLayerMask`, `useTriggers=false`; máscara predeterminada `~0`, campo no presente en YAML del prefab | buffer reutilizable 8; struct no acredita heap. Si se llena, sin reintento ni detección de saturación, un obstáculo puede quedar omitido tras filtrar self/hijos, target/hijos y otros DamageableDummy | ≤1 por cada ruta; **≤2 por Update** si coinciden detección y disparo. Detección controlada por `Time.time`, intervalo `max(0,02; detectionCheckInterval)`; llamada de disparo es adicional |

`CanSeePlayer` retorna true sin raycast si distancia ≤epsilon, false fuera de rango; recorre hits hasta el primer obstáculo no excluido. Saturación es FUNCTIONAL_RISK potencial, frecuencia e impacto PROFILER_REQUIRED, no se asigna un EA existente ajeno a torreta sin evidencia.

#### Estados, capacidades y relojes

`Awake` 58 obtiene collider, aplica montura y retrae; `Start` 65 inicia Retracted. `Update` 71 llama detección y después una rama de `Retracted`, `Deploying`, `Burst`, `Waiting` o `Retracting`. No implementa `FixedUpdate`, LateUpdate, corrutinas ni eventos de animación. `UpdatePlayerDetection` 229 usa rango de detección o pérdida, `ExitCombat` 249 cancela ráfaga y repliega. `TryResolveTarget` 336 busca por etiqueta si target nulo, con retry mínimo 0,05 s de `Time.unscaledTime` cuando falla; si detecta pierde target, intenta resolverlo de nuevo. La detección periódica se programa con `Time.time` y predeterminado 0,1 s; sin catch-up de llamadas perdidas. `BeginDeploying`/`UpdateDeploymentTransition` 177/214 interpolan desplazamiento; `ApplyMounting` 359 fija orientación suelo/techo, no existe giro continuo de torreta hacia objetivo. `FireProjectile` 261 apunta vector desde firePoint hacia target, o arriba/abajo si coincide. `BeginBurst` 186 y `UpdateBurst` 121 manejan tiros; `BeginWaiting` 193 aplica cooldown, `UpdateRetracting` 170 retorna a Retracted. El YAML incluye `activationDelay: 0.5` obsoleto sin campo ni lectura en clase; no añadir espera de activación inferida.

El controlador no implementa recepción de daño, muerte, respawn, `ITimePulseTarget` ni `IMagneticPullTarget`; el prefab raíz declara collider y este script, sin DamageableDummy. La ausencia de interfaces no demuestra inmunidad de todo un montaje o intención de diseño. **EA-01 DESIGN_DECISION_REQUIRED** sigue abierta. Torreta no usa EnemyLocalClock: despliegue, detección, disparos y cooldown usan `Time.time` global escalado; retry usa `Time.unscaledTime` global. Alteración temporal local sobre otros receptores no modifica automáticamente este controlador; ante pausa global `Time.time` detenido, umbrales futuros se detienen pero Update puede ejecutarse y condiciones ya satisfechas aún pueden procesarse. Proyectiles tienen escala independiente. No inferir cobertura de habilidades de F4.4 más allá de `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`.

#### EA-05, proyectiles y escala

`BurstTurret.prefab:101–105` referencia `EnemyProjectile.prefab` y configura **3 disparos por ráfaga**, intervalo **0,18 s**, espera **2 s**, despliegue **0,35 s**. `OnValidate` fuerza 3 al validar; no asumir esa ejecución en runtime ni extrapolar a instancias alteradas. `BeginBurst` fija `nextShotTime = Time.time`; el primer intento sucede en un Update posterior de Burst, y como máximo **un intento y una instancia por Update**. `UpdateBurst` incrementa `shotsFired` aunque `FireProjectile` retorne por falta de plantilla/firePoint/visión, por lo que 3 es cota de instancias, no garantía. Pérdida de detección puede interrumpir. Cooldown comienza tras tercer intento; intervalos son mínimos de reloj global sujetos a discretización de Update, no cadencia real medida.

`FireProjectile` 261–283 hace Instantiate, `Initialize(Vector2)` y activa; apunta al target en 2D, a diferencia del disparo horizontal de Ranged. `EnemyProjectile.prefab:123–129`: velocidad 6, daño 1, vida 3 s, duración de impacto exitoso 0,2 s y sin orientación automática; `EnemyProjectile.cs:42–159` inicia escala propia 1, mínimo 0,01 cuando se altera, mueve en FixedUpdate, pasa propietario `null`, ignora DamageableDummy y triggers, aplica daño a PlayerHealth y destruye por vida o impacto, o tras animación de impacto. `OnEnable` puede ocurrir al instanciar antes de Initialize. `Destroy` ocurre en el proyectil, no en la torreta.

**EA-05 CONFIRMED_STATIC / PERFORMANCE_HYPOTHESIS / PROFILER_REQUIRED:** creación y destrucción recurrentes son posibles; picos y costes no medidos. Pooling futuro tendría que reiniciar posición, rotación, dirección, velocidad lineal/angular, collider, vida, flags y temporizador de impacto, reloj/escala, Animator, referencias, identidad y orden OnEnable/Initialize; sustituir Destroy con control de callbacks tardíos y validar daño, colisiones y reuso. No implementado ni resuelto.

| Torretas N | Hasta instancias en un Update sincronizado | Hasta instancias por una ráfaga completa cada una | Raycasts en un Update de detección + disparo |
|---:|---:|---:|---:|
| 1 | 1 | 3 | 2 |
| 10 | 10 | 30 | 20 |
| 25 | 25 | 75 | 50 |
| 50 | 50 | 150 | 100 |
| 100 | 100 | 300 | 200 |

Los máximos suponen torretas activas, objetivos y condiciones favorables; no describen simultaneidad observada. Retracted, Deploying, Waiting y Retracting pueden realizar hasta 1 raycast de detección por Update elegible; Burst hasta 2. La espera no dispara; sincronización puede agrupar Instantiate y, tras vida o impactos similares, Destroy. No hay cota universal de proyectiles simultáneos deducible solo de N sin fijar escala, vida, duración de impactos y configuración. Frecuencias efectivas, CPU, GC y concurrencia real PROFILER_REQUIRED.

**GO_F5_0_BURST_TURRET_STATIC_AUDIT_COMPLETE** para el alcance individual. EA-05 y EA-01 siguen abiertas; F5 general continúa parcial.

### F5.0.2-C — RangedEnemyAI: consultas físicas

Alcance de consultas: controlador y llamadas delegadas a Perception, excluyendo consultas autónomas de DamageableDummy y proyectiles. **Dos puntos físicos directos y dos delegados**, ninguna API de estos cuatro devuelve arrays nuevos. `movementHits[4]`, `groundHits[4]`, `lineOfSightHits[8]`, `noiseOcclusionHits[16]` se crean por instancia y se reutilizan (`RangedEnemyAI.cs:104–107`). ContactFilter2D es struct; su construcción no acredita heap. No duplicar las llamadas delegadas.

| Archivo:línea / método | Cadena y condición | API / filtro y triggers | Buffer / saturación | Frecuencia y tiempo |
|---|---|---|---|---|
| RangedEnemyAI.cs:1637 GetAllowedHorizontalDistance | FixedUpdate → UpdatePatrol, UpdateDisengage o ramas de movimiento → CanMove → IsWallAhead; y → MoveHorizontally | Collider2D.Cast; CreateWorldFilter 1696: worldLayerMask, triggers false | 4 reutilizado; al llenarse puede omitir bloqueantes; filtra self y normal después | ≤2 por paso; distancia del movimiento usa fixedDeltaTime local, chequeo de pared no |
| RangedEnemyAI.cs:1684 HasGroundAhead | FixedUpdate → ramas de movimiento → CanMove; solo tras pared libre | Physics2D.Raycast; mismo filtro mundo sin triggers | 4 reutilizado, al llenarse puede omitir suelo; filtra self después | ≤1 por paso, sujeto a cortocircuito |
| Perception.cs:22 HasLineOfSight | FixedUpdate → CanSeePlayer; también StartTelegraph, BeginBurst, UpdateBurst y FireNextBurstProjectile; evento HandleNoise o HandleDamage → CanSeePlayer | Physics2D.Raycast; worldLayerMask, ContactFilter2D sin triggers; distancia cero retorna sin consultar | 8 reutilizado; selecciona hit válido más cercano tras excluir propio/hijos y otros DamageableDummy; objetivo o muro pueden quedar fuera | ≤3 por FixedUpdate, o ≤1 por callback ruido/daño; no programado directamente por reloj |
| Perception.cs:43 IsNoiseOccluded | NoiseEmitted → HandleNoise → IsNoiseOccluded, tras no ver y estar dentro del radio | Physics2D.Raycast; worldLayerMask, ContactFilter2D sin triggers; distancia cero evita consulta | 16 reutilizado; excluye propio/hijos/objetivo tras consulta; muro puede quedar fuera | ≤1 por evento elegible; sin intervalo físico fijo |

**EA-13 FUNCTIONAL_RISK:** lleno indica posible truncamiento, no prueba de hit omitido. Reproducciones históricas sintéticas y con prefabs alineados constan en `AUDITORIA_ENEMY_AI.md`; incidencia y frecuencia en juego PROFILER_REQUIRED, sin cambio de prioridad ni corrección.

#### Estados y entradas de Ranged

Ranged usa flags, no un enum de estados de IA; `VisualState` 15 es solo presentación. `Awake` 221 inicializa y busca objetivo; `OnEnable` 242 suscribe daño, muerte y ruido; `OnDisable` 250 cancela y desuscribe; `Update` 261 refresca reloj, `LateUpdate` 266 actualiza presentación, `FixedUpdate` 271 gobierna decisiones. Los dos primeros callbacks no ejecutan consultas de este inventario.

| Ruta | Métodos reales y condiciones |
|---|---|
| Patrulla | `UpdatePatrol` 1203, espera/idle y `CanMove` 1486; comprueba pared y suelo, `MoveHorizontally` 1538 y aceleración. |
| Detección | `CanSeePlayer` 1150 delega visión y rango a Perception; `HandleNoise` 904 comprueba visión, radio y oclusión, luego `TargetMemory.Remember`. Visión válida actualiza memoria 595; `ClearLastKnownPlayerPosition` 607 llama Clear. |
| Distancia | `GetMoveDirection` 575 retorna acercamiento por encima de preferredDistance, retroceso debajo de tooCloseDistance, cero en banda; memoria y ruido tienen rutas de movimiento separadas en FixedUpdate 404–446. |
| Ataque | `StartTelegraph` 618; `BeginBurst` 647 y `UpdateBurst` 672 vuelven a verificar visión; `FireNextBurstProjectile` 705 vuelve a verificar. Interrupción llama `CancelAttackSequence` 792. |
| Pérdida y retorno | `UpdateLostSight` 1164 usa gracia local; `ExitCombat` 1085 y `UpdateDisengage` 1104 retornan hacia zona de patrulla; `ReengageCombat` 1126 recupera alerta. |
| Daño/muerte | `HandleDamage` 1706 puede verificar visión y cancelar secuencia; `HandleDeath` 1787 inicia `RespawnAfterDeath` 1803. Iterador y dos WaitForSecondsRealtime por muerte son objetos administrados; restauración usa tiempo real, no reloj local. |

EA-11: `Awake` 230–236 busca `FindGameObjectWithTag` una sola vez si target nulo; no hay búsqueda periódica de reacquisición en este controlador. Si desaparece, `CanSeePlayer` devuelve false; `FixedUpdate` 337–361 puede patrullar o disengage, y si `isVisuallyAlerted` retorna en esa rama; no presumir resolución automática. EA-11 sigue pendiente de medición y decisión, sin afirmar fallo real.

#### EA-05 — variantes y ciclo de proyectil

| Prefab de enemigo | Parámetros serializados relevantes | Proyectil y límite de ataque |
|---|---|---|
| `Ranged/RangedEnemy.prefab:175` | cooldown 1,5 s, telegraph 0,4 s; campos de ráfaga ausentes en YAML, inicializadores de clase: 1 disparo, sin sincronización | `EnemyProjectile.prefab`; hasta 1 instancia por secuencia completa, si hay plantilla y se mantiene visión |
| `Ranged/RangedEnemy_Triple.prefab:175` | 3 disparos, intervalo/ciclo 0,8 s, cooldown 3 s, sincronización activada, punto de disparo 0,5 s, telegraph 0,4 s | `ForestProjectile.prefab`; hasta 3 instancias por secuencia completa |

`BeginBurst`/`UpdateBurst`/`FireNextBurstProjectile` 647–753 usan temporizadores de `EnemyLocalClock.time`, no eventos de animación para generar disparos. Triple programa ciclo de duración `max(0,8;0,5)=0,8` y disparo al umbral local 0,5; el paso físico y reinicios pueden retrasarlo, no garantizan instante exacto. Simple dispara al iniciar ráfaga; cooldown se aplica al terminar, Triple espera además fin del ciclo. Cancelación por pérdida de visión/daño puede reducir disparos. `Instantiate` 726 y `Initialize(shotDirection)` 730, activación 731; dirección horizontal se recalcula hacia target. `EnemyProjectile.cs:103–110` normaliza signo. Ambas plantillas serializan velocidad 6, daño 1, vida 3 y duración hit 0,2; Forest orienta al viaje y estándar no. El proyectil gestiona FixedUpdate, desplazamiento y lifetime con escala propia inicial 1 y mínimo 0,01 (`EnemyProjectile.cs:42–99`); no hereda automáticamente el reloj del enemigo. `OnTriggerEnter2D` 127 daña `PlayerHealth` pasando owner null, ignora otros DamageableDummy y triggers, destruye en impacto sólido, expiración o fin del hit animado. `OnEnable` puede ejecutarse durante Instantiate antes de Initialize; preservar orden y activación al evaluar pooling.

Pooling es PERFORMANCE_HYPOTHESIS / PROFILER_REQUIRED, EA-05 sigue abierta. Reinicialización futura requiere dirección, posición/rotación, Rigidbody2D posición, velocidad y velocidad angular, collider habilitado, flags de impacto, tiempos de vida/hit, escala, estado y velocidad Animator, configuración de cada prefab, referencias externas e identidad; sustituir Destroy y garantizar cancelación y ausencia de callbacks tardíos exige validación dirigida. Sin evidencia, no atribuir un ahorro concreto.

#### Tiempo local y escalabilidad

Escala local cero detiene el avance de los tiempos `time` y `unscaledTime` locales y pone a cero `fixedDeltaTime` local (`IDamageable.cs:35–89`); no desactiva `Update`, `LateUpdate`, `FixedUpdate`, percepción ni eventos externos. Pueden seguir lecturas de target, memoria, ruido, daño y consultas. Cast de comprobación puede ocurrir aun con desplazamiento solicitado cero; condición de temporizador ya cumplida puede ejecutar transición o disparo, pero un plazo futuro local no avanza. La memoria puede cambiar por visión o ruido incluso a cero. Animator y proyectil no se congelan necesariamente: el controlador delega escala a `DamageableDummy`, que tiene mínimo independiente 0,01, y el proyectil nace con escala propia 1; sus cambios temporales requieren aplicación independiente. Esperas de respawn son `WaitForSecondsRealtime`. F4.4 conserva pruebas dirigidas y ataques/ráfagas bajo alteración temporal NOT_RUN; no se infiere equivalencia integral con Basic.

**Cotas conservadoras, no mediciones:** por `Update` y `LateUpdate`, cero consultas de este inventario; por `FixedUpdate`, hasta 4 en locomoción (1 visión + 1 cast pared + 1 rayo suelo + 1 cast movimiento), o hasta 3 rayos de visión en inicio/actualización de ráfaga (visión principal + BeginBurst/UpdateBurst + FireNextBurstProjectile), ramas que retornan antes de movimiento. Patrulla sin target puede alcanzar 3 de locomoción; pérdida/disengage hasta 4; telegraph o espera sin disparo hasta 2 de visión; daño ≤1 visión/evento; ruido ≤1 visión + 1 oclusión/evento. Múltiples eventos, pasos físicos y callbacks de otras clases se contabilizan aparte. Con N enemigos todos en la ruta de locomoción máxima: N=1/10/25/50/100 → 4/40/100/200/400 consultas por paso; en ráfaga máxima → 3/30/75/150/300. Son cotas por controlador, no promesa de simultaneidad ni por frame renderizado.

Por ataque completo autorizado con plantilla: estándar ≤N disparos y Triple ≤3N, es decir estándar 1/10/25/50/100 y Triple 3/30/75/150/300; cada `FixedUpdate` de un enemigo produce como máximo un proyectil. Los proyectiles simultáneos no tienen cota numérica universal a partir solo de N: dependen de solapamiento entre secuencias, escalas propias, vida, impactos, configuración y pasos. Si hay P proyectiles activos habilitados, hasta P ejecuciones de su FixedUpdate por paso correspondiente, además de consultas/callbacks de enemigos; no equivale a P instanciaciones por frame. CPU, GC, ocupación de buffers y concurrencia real PROFILER_REQUIRED.

**GO_F5_0_RANGED_ENEMY_STATIC_AUDIT_COMPLETE** para el alcance individual. F5 general continúa parcial; EA-05, EA-11 y EA-13 no se declaran resueltas.

### F5.0.2-A — Forest Archer: auditoría individual completa

**GO_F5_0_FOREST_ARCHER_STATIC_AUDIT_COMPLETE.** Alcance: consultas invocadas por `ForestArcherAI` y su relay de animación; no atribuye las consultas autónomas de `DamageableDummy` ni las del proyectil al controlador. Cinco puntos de llamada Physics2D, cinco APIs que devuelven arrays; no hay consultas delegadas a Perception ni SpatialQueries. Los accesos a `Physics2D.gravity` en 105 y 193 son lecturas de gravedad, no consultas. Ruta común en la tabla: `Assets/Scripts/Gameplay/ForestArcherAI.cs`. Las cinco sobrecargas usan `obstructionMask`, sin `ContactFilter2D` explícito; la inclusión inicial de triggers depende de `Physics2D.queriesHitTriggers` global y luego se ignoran explícitamente en el bucle. En el prefab `Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab:314` la máscara es 4294967295, todas las capas; instancias pueden sobrescribirla. Cada API `*All` retorna un array nuevo de resultados, sin buffer reutilizable de capacidad fija del controlador; el número de resultados y bytes reales requiere profiling. Sin límite de buffer fijo aquí: no se aplica el riesgo de truncamiento EA-09; no se afirma que la física nativa carezca de otros límites.

| Archivo y línea | Método | Cadena de llamada | Estado de IA | API física | Condición y frecuencia | Máscara y filtro | Triggers | Buffer o array | Asignación | Saturación | Límite teórico |
|---|---|---|---|---|---|---|---|---|---|---|---|
| ForestArcherAI.cs:230 | IsClearSegment | FixedUpdate → EvaluateIdle → TryStartBackJump → TryFindJumpDestination → IsSafeArc → IsClearSegment; también FixedUpdate → IsClearSegment | Idle o Recovery recién completado para planificación; BackJump para movimiento | BoxCastAll | Uno por segmento no degenerado; en BackJump uno por FixedUpdate no bloqueado y paso no degenerado. `delta.sqrMagnitude < 0.000001` evita consulta; salida al primer sólido propio excluido con normal opuesta. | obstructionMask, sin ContactFilter2D | Global en consulta; excluidos después | array RaycastHit2D[] | array de resultados; GC real PROFILER_REQUIRED | Sin capacidad fija | ≤24 por candidato; ≤1 por paso BackJump |
| ForestArcherAI.cs:243 | HasGroundAt | FixedUpdate → EvaluateIdle → TryStartBackJump → TryFindJumpDestination → HasGroundAt, tras IsSafeArc | Idle o Recovery recién completado | RaycastAll | Hasta uno por pie tras arco seguro; termina si un pie carece de soporte o primer hit válido por pie. | obstructionMask, sin ContactFilter2D | Global en consulta; excluidos después | array RaycastHit2D[] | array resultados; además `new[] {-1f,1f}` crea array de pies una vez por llamada, línea 239 | Sin capacidad fija | ≤2 por candidato que supera arco |
| ForestArcherAI.cs:256 | IsDestinationFree | FixedUpdate → EvaluateIdle → TryStartBackJump → TryFindJumpDestination → IsDestinationFree, tras arco y apoyo | Idle o Recovery recién completado | OverlapBoxAll | Uno por candidato con arco seguro y ambos pies soportados; ignora propios y soportes enteramente por debajo; termina al primer obstáculo restante. | obstructionMask, sin ContactFilter2D | Global en consulta; excluidos después | array Collider2D[] | array resultados; GC real PROFILER_REQUIRED | Sin capacidad fija | ≤1 por candidato que supera apoyo |
| ForestArcherAI.cs:272 | IsGrounded | FixedUpdate → IsGrounded desde BackJump; o FixedUpdate → rama airborneHurt → IsGrounded | BackJump; Hurt tras daño aéreo | RaycastAll | Hasta uno por FixedUpdate en rama elegible; sin consulta si velocidad vertical >0,05 o antes de jumpStartedAt + 0,12 s; rama airborneHurt exige además ausencia de knockback. Sale al primer suelo válido. | obstructionMask, sin ContactFilter2D | Global en consulta; excluidos después | array RaycastHit2D[] | array resultados; GC real PROFILER_REQUIRED | Sin capacidad fija | ≤1 por paso físico elegible |
| ForestArcherAI.cs:293 | HasShotLine | FixedUpdate → EvaluateIdle → HasShotLine; FixedUpdate → rama Attack → HasShotLine; ForestArcherAnimationRelay.AnimationEvent_FireProjectile → AnimationEvent_FireProjectile → HasShotLine | Idle o Recovery recién completado; Attack; evento Attack | RaycastAll | Objetivo válido y condiciones de rango/cooldown de la ruta; al disparar también exige !dead, !shotFired y Attack. Tras ignorar triggers/propios decide con primer hit válido; sin hit válido devuelve true. | obstructionMask, sin ContactFilter2D | Global en consulta; excluidos después | array RaycastHit2D[] | array resultados; GC real PROFILER_REQUIRED | Sin capacidad fija; EA-12 depende de primer resultado válido | ≤1 por ejecución de cada ruta; un evento puede coincidir con un paso físico |

**BackJump / EA-02.** `TryFindJumpDestination` 198–206 prueba distancias decrecientes en pasos de 0,5 mientras `distance >= minimumJumpDistance`. En el prefab, 3,5 y 0,7 (`BasicEnemy_ForestArcher.prefab:317,322`) producen como máximo **6 candidatos: 3,5; 3; 2,5; 2; 1,5; 1**. Para valores finitos ordinarios configurados con D ≥ m, la cota matemática es `floor((D-m)/0,5)+1`, con cautela por redondeo float; si D < m, cero. `IsSafeArc` 209–220 calcula hasta **24 segmentos por candidato**, uno `BoxCastAll` por segmento no degenerado; abandona al primer segmento bloqueado. Solo con arco seguro prueba dos pies como máximo; falla al primer pie sin soporte. Solo con ambos apoyados consulta ocupación; abandona la búsqueda en el primer candidato aceptado. Por intento del prefab: hasta **144 BoxCastAll + 12 RaycastAll + 6 OverlapBoxAll = 162 consultas**, cota condicionada alcanzable estructuralmente si cinco destinos se rechazan por ocupación y el sexto llega a esa comprobación; geometría concreta y orden pueden reducirla. No incluye consultas posteriores del salto ni de disparo. Si el intento falla, `nextJump` solo se actualiza al éxito (`180–190`), por lo que puede reintentarse en cada FixedUpdate elegible, sin intervalo mínimo garantizado para fallos. Durante BackJump hay hasta un BoxCastAll y un RaycastAll de suelo por paso elegible, y al daño aéreo solo el RaycastAll de suelo condicionado; no existe una cota fija de pasos derivable únicamente del código.

**EA-02 CONFIRMED_STATIC / PERFORMANCE_HYPOTHESIS / PROFILER_REQUIRED / FUNCTIONAL_RISK:** arrays y bucles son hechos estáticos; frecuencia efectiva de candidatos, segmentos, hits, asignación en bytes, GC y CPU requieren Profiler. El orden de hits, selección del primer obstáculo válido, máscaras, triggers, condiciones de suelo y cortocircuitos son relevantes para comportamiento; no se declara EA-02 resuelta. La lógica usa `Time.time` y `Time.fixedDeltaTime` globales, no EnemyLocalClock; FixedUpdate y eventos de animación no equivalen a fotogramas de render.

Pendiente: trazado completo de llamadores, configuración y saturación específicos por punto, y correlación con callbacks compartidos; las rutas listadas no acreditan todavía cobertura exhaustiva de todas las dependencias.

**Dictamen: PARTIAL_F5_0_STATIC_AUDIT.** Inventario y candidatos principales inspeccionados; no se ha completado el trazado exhaustivo de todas las rutas, filtros y callbacks ni la atribución cuantitativa por controlador. No hay mediciones de CPU, GC ni Physics2D. La frecuencia dinámica depende de estados, escenarios, pasos físicos y configuración. Los documentos asociados son `ENEMY_AI_F5_OPTIMIZATION_PLAN.md` y `ENEMY_AI_F5_PROFILING_PLAN.md`.

F5.0.1: grupos A, B y C guardados con inventario incremental de los nueve controladores; cierre general aún parcial. Pendiente para **Basic, BasicMelee y Crawler**: cadenas completas de llamadas, filtros, triggers, saturación y callbacks de daño/animación compartidos. Para **Assassin, Blink y Flying**: condiciones y frecuencia estática por llamada, máscaras/triggers y saturación de todas las rutas. Para **Ranged y Turret**: llamadores completos, filtros, saturación y eventos compartidos. F5.0.2-A completa la revisión individual de consultas de Archer arriba; no confundir la deuda estática restante con frecuencias reales PROFILER_REQUIRED.

Verificación final F5.0.1: main y HEAD esperados, índice vacío, 21/21 SHA256 protegidos coincidentes, incluido Prologue; ref experimental apunta a `553e31fda652c8b7c3dd249d2c89e8920e656d0d`. El diff normalizado de archivos rastreados sigue limitado a las 120 líneas protegidas preexistentes de Prologue; el coordinador mantiene diferencia aparente de finales de línea. El estado Git coincide con el inicial salvo los contenidos de estos tres documentos, ya no rastreados previamente. No se acredita integridad exhaustiva de archivos ignorados ni se inició Unity o pruebas.

## Preflight y límites

- `main`, HEAD `f72e50b81fa345208bb032db033870ea6f2f1170`, índice vacío. Las 21 entradas EXCLUDE_PROTECTED de `ENEMY_AI_F4_PRESERVATION_MANIFEST.md` existen y sus SHA256 coinciden, incluido Prologue `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Prologue tiene 120 líneas añadidas frente a HEAD: diferencia real preexistente y protegida, no corrupción inferida. No se modificó.
- Git señala `Assets/Editor/EnemyAIValidationCoordinator.cs`; `git diff --ignore-space-at-eol` no detecta diferencias: modificación aparente por finales de línea. El único diff de contenido rastreado restante es Prologue. Los otros 20 elementos protegidos aparecen sin seguimiento. Esta revisión no acredita integridad de archivos ignorados.
- F4 está F4_CONDITIONALLY_CLOSED; F4.8 PENDING_FULL_REGRESSION se traslada a F7. El commit experimental `553e31fda652c8b7c3dd249d2c89e8920e656d0d` permanece SUSPENDED_PENDING_VALIDATION. No se ejecutó ni se sorteó su barrera. EA-03, incertidumbre causal Recovery, EA-01 y validaciones NOT_RUN/INCONCLUSIVE siguen vigentes; consultar `ENEMY_AI_F4_CONDITIONAL_CLOSEOUT_REPORT.md` y `ENEMY_AI_F4_DEFERRED_VALIDATION_REGISTER.md`.

## Inventario y matriz

Rutas de scripts: `Assets/Scripts/Gameplay/<clase>.cs`. Prefabs bajo `Assets/Prefabs/Enemies/`; asignación obtenida del GUID del MonoScript, no por nombre supuesto. U=Update, F=FixedUpdate, L=LateUpdate. F no equivale a un frame renderizado. Las llamadas Unity se producen solo mientras componente/objeto estén habilitados, salvo destrucción y eventos pertinentes.

| Controlador | Prefabs | Ciclo y carga condicionada visible | Percepción / espacial y tiempo |
|---|---|---|---|
| BasicEnemyAI | Melee/BasicEnemy | U 246; F 251; corrutina muerte 556; ataque `OverlapBoxAll` 1387 | percepción en movimiento F 260–280, filtros y memoria; rayos y casts; reloj local, daño propio |
| BasicEnemyMeleeAI | Melee/BasicEnemy_Melee, BasicEnemy_Melee_Champes, BasicEnemy_Plant | U 154, F 195; corrutina 682; eventos espada 237–261 | `RaycastNonAlloc` 345, 543 y cast 517, buffer 12; estados y temporizadores propios |
| ForestAssassinAI | Melee/BasicEnemy_ForestAssassin | U 161, F 199; corrutina 683; eventos/relay | detección y destino condicionado en U; rayos/overlap buffer 16; reloj local, movimiento F |
| BlinkMeleeAI | Melee/BlinkMelee | U 159, F 164; corrutina 908 | búsqueda y teleport/ataque por estado; SpatialQueries y cast buffers 16; reloj local |
| BugCrawlerAI | Melee/BugCrawler | U 111, F 116; corrutina 624 | superficie/movimiento condicionados; rayos y cast buffers 16; reloj local |
| FlyingEnemyAI | Flying/FlyingEnemy, FlyingEnemy02, FlyingEnemy03 | U 103, F 108; corrutina 474 | visión y cast buffers 8; búsqueda target con intervalo global no escalado, 426–432; reloj local |
| RangedEnemyAI | Ranged/RangedEnemy, RangedEnemy_Triple | U 261, L 266, F 271; corrutina 1803; ráfagas | Perception y memoria; rayos/casts buffers 4/8/16; reloj local; instancia proyectiles 726 |
| ForestArcherAI | Ranged/BasicEnemy_ForestArcher | F 88; evento disparo 166, relay; muerte Destroy diferido 319 | consultas de salto, aterrizaje y tiro por estado 198–296; tiempo global; sin reloj local del controlador |
| BurstTurretAI | Ranged/BurstTurret | U 71; estados detección/ráfaga | detección temporizada: intervalo al menos 0,02 s de tiempo global 231–236; raycast buffer 8; proyectil 276 |

Frecuencias numéricas de consultas, búsquedas, animaciones y daño para todas las rutas y variantes **pendientes**. En Assassin U sigue llamando RefreshTarget y UpdatePredictedBlinkDestination mientras no esté muerto; congelar el reloj local no deshabilita el callback. Basic/Blink/Crawler/Flying/Ranged refrescan reloj desde U; `EnemyLocalClock` está en `IDamageable.cs:35–89`, no en archivo homónimo. Archer y torreta usan tiempo global. `DamageableDummy.cs:69,84` también tiene U/F; su escala y la de proyectil tienen mínimo 0,01, mientras reloj local admite 0. No se deduce que toda física o trabajo cese en pausa. Corrutinas se crean en muerte/respawn, no se presume una asignación por frame. `MeleeWeaponHitbox.cs:55–72` procesa trigger enter/stay y busca PlayerHealth; relays reales: `BasicEnemyMeleeAnimationRelay.cs`, `ForestAssassinAnimationRelay.cs`, `ForestArcherAnimationRelay.cs`. Atribución exhaustiva de Animation Events/pausas y frecuencias queda pendiente.

## Física y memoria

**EA-02 CONFIRMED_STATIC / PROFILER_REQUIRED:** Archer `TryFindJumpDestination` 198 e `IsSafeArc` 209: hasta 24 segmentos por candidato; `BoxCastAll` 230, `RaycastAll` 243/272/293, `OverlapBoxAll` 256 devuelven arrays; `new[]` 240 crea array de pies cada llamada. Cortocircuitos reducen consultas. Durante BackJump se ejecuta comprobación de segmento por paso 105–108, condicionada por estado. Coste y GC reales no medidos. Máscaras `obstructionMask`, filtros de triggers y propios posteriores; preservar selección, apoyo y orden.

**EA-04 CONFIRMED_STATIC / PROFILER_REQUIRED:** Basic `OverlapBoxAll` 1387 devuelve array en ataque con `playerLayerMask`; frecuencia efectiva y bytes sin medir. **EA-09 FUNCTIONAL_RISK:** Assassin y Blink buffers 16 y filtrado posterior, `ForestAssassinAI.cs:86–87,526–593`, `BlinkMeleeAI.cs:78–79,547,584,758`; al llenarse pueden omitirse resultados, sin fallback general de saturación acreditado. Ensayos sintéticos históricos observaron omisiones, no prevalencia real. **EA-13 FUNCTIONAL_RISK:** Basic/Ranged visión buffer 8, ruido 16, `Perception.cs:14–50`; filtra después, máscara mundo y `useTriggers=false`. Historial en `AUDITORIA_ENEMY_AI.md` y `ENEMY_AI_F4_CHARACTERIZATION.md`: geometría sintética y prefabs alineados, sin frecuencia ni impacto real. No cambiar capacidad como optimización implícita.

Otros buffers: Basic/Ranged movimiento y suelo 4, visión 8, ruido 16; Melee 12; Flying 8; Crawler 16; Turret visión 8; DamageableDummy movimiento 16. `SpatialQueries.cs:7–14` delega arrays suministrados sin nueva política. No se ha completado inventario exhaustivo de BoxCast, RaycastAll, OverlapCircle, filtros globales, saturación y máximos por ruta: ausencia de mención no prueba ausencia. `GetComponent` inicial está cacheado en muchos controladores, pero `Perception.cs:16,30`, filtros de colisiones y hitboxes hacen búsquedas repetidas condicionadas; búsqueda global por pérdida de objetivo en varias clases (EA-11). Assassin `GetTargetFacingDirection` 511–517 usa reflexión y `object`, con boxing potencial del valor float: frecuencia/coste requieren medición. Sus `GetComponentsInParent<MonoBehaviour>()` 262 y Blink `GetComponents<MonoBehaviour>()` 277 devuelven arrays al resolver objetivo. Basic tiene logs de transición, p. ej. 268/493, no necesariamente cada frame. No se ha demostrado una asignación por LINQ, closure o concatenación en las rutas revisadas; falta barrido exhaustivo y medición, no declarar ausencia universal. `new ContactFilter2D` es struct y no demuestra asignación en heap.

## Proyectiles y escala

Referencias serializadas: `EnemyProjectile.prefab` en Ranged estándar y BurstTurret; `ForestProjectile.prefab` en Ranged Triple; `ForestArcherProjectile.prefab` en Archer. Scripts generadores: `RangedEnemyAI.cs:726`, `ForestArcherAI.cs:174`, `BurstTurretAI.cs:276`. `EnemyProjectile.cs:12–29,42–159`: lifetime por defecto 3 s serializable, daño 1, velocidad 6, modificables por prefab; FixedUpdate consume tiempo local y mueve Rigidbody2D, OnTriggerEnter2D daña PlayerHealth, ignora DamageableDummy/triggers y destruye por impacto/vida; impacto válido animado puede esperar 0,2 s serializables. `TryTakeDamage` pasa propietario `null`, no se debe inventar propietario de disparo. TimePulse mínimo 0,01; impacto deshabilita collider, pone velocidades a cero y desplaza al punto de impacto. `OnEnable` reinicia parte del estado; Initialize establece dirección. Pooling EA-05 exige además posición/rotación, velocidad/angular, dirección, vida, flags de hit, escalas y Animator, collider, configuración por prefab, colisiones y referencias externas/identidad; `Destroy` diferido y ciclo OnEnable/Initialize deben rediseñarse y validarse. Viabilidad hipotética, no decisión de implementación.

Para N enemigos, si todos ejecutan una ruta exactamente una vez por paso, sus llamadas son N: para N=1/10/25/50/100 corresponden 1/10/25/50/100, condición explícita, no conteo observado. Archer por intento: hasta 24 BoxCastAll por candidato evaluado, con C candidatos 24C como cota de segmentos, sin contar otras consultas y sujeto a cortocircuitos; C depende de distancias serializadas. Proyectiles añaden un FixedUpdate por proyectil activo mientras habilitado. Suma de trabajo por instancia es lineal bajo entorno fijo; crecimiento de colliders examinados por consulta y eventos compartidos puede generar costes superlineales, no demostrados por este inventario ni cuantificables solo con N.
