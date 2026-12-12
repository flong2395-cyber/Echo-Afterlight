# Enemy AI 2.0 — F4.7-A: States & Capabilities

**GO_STATES_CAPABILITIES_ARCHITECTURE_NO_EXTRACTION_RECOMMENDED — NO_EXTRACTION_RECOMMENDED.** Auditoría estática de nueve controladores y 14 prefabs; no se ejecutó Unity ni pruebas nuevas. La similitud de nombres y delegaciones no demuestra equivalencia funcional: estados, orden de interrupción, animación, capacidades y muerte/respawn tienen dueños y fuentes temporales distintos. No se recomienda `EnemyStateMachine`, `EnemyCapabilities`, clase base universal, gestor genérico de ciclo de vida ni interfaces duplicadas. EA-01 es una decisión de diseño independiente, no una extracción aprobada.

## Inventario y matriz de transiciones

Rutas bajo `Assets/Prefabs/Enemies/`. Estados son los declarados en código; flags adicionales no son estados de enum. Condiciones resumidas: las ramas específicas y excepciones se encuentran en los métodos citados.

| Controlador / prefabs | Representación e inicio | Entradas, salidas, prioridades y límites | Clasificación |
|---|---|---|---|
| `BasicEnemyAI` — `Melee/BasicEnemy.prefab` | `EnemyState` Patrol, Chase, Stop, Disengage; Patrol por valor inicial del enum; flags de detección, aviso, ataque, recuperación, búsqueda y muerte. | `UpdateState`, `UpdateMovement`, `ExitCombat`, `ReengageCombat` (258, 595, 1089, 1158): visión/rango/memoria → Chase/Stop; pérdida → Disengage → Patrol. Pull, knockback, stagger y recovery alteran prioridad; `HandleDamage`/`HandleDeath` interrumpen; respawn restablece Patrol. Ataque usa reloj local y sus propias ventanas. | KEEP_IN_CONTROLLER |
| `BasicEnemyMeleeAI` — `Melee/BasicEnemy_Melee.prefab` (Deku), `BasicEnemy_Melee_Champes.prefab`, `BasicEnemy_Plant.prefab` | `MeleeState` Idle, Patrol, Chase, Attack, Recovery, Return, Hurt, Death; `OnEnable→EnterIdle`. | `Update`, `FixedUpdate`, `EnterState`, `EnterAttack`, `EnterRecovery`, `HandleDamage` (154,195,605,583,598,652): detección → Chase, rango → Attack, evento o respaldo → Recovery, pérdida/bloqueo → Return; daño → Hurt, muerte → Death, respawn → Idle. `stateEndsAt` local; relay y Animator; Plant Idle2 propio. | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| `ForestAssassinAI` — `Melee/BasicEnemy_ForestAssassin.prefab` | `AssassinState` Idle, Patrol, Chase, Blink, Attack, Recovery, Hurt, Death; `OnEnable→EnterIdle`. | `Update`, `FixedUpdate`, `EnterState`, `UpdateBlink`, `UpdateAttack` (161,199,402,323,345): detección → Chase; selección segura → Blink/Attack; pérdida → Idle; daño/pull → Hurt y cancela ofensiva; muerte → Death, respawn → Idle. Apertura por evento, cierre/fin tienen respaldo; causalidad Recovery exacta **INCONCLUSIVE**, EA-03. | KEEP_IN_CONTROLLER |
| `BlinkMeleeAI` — `Melee/BlinkMelee.prefab` | `EnemyState` Patrol/Combat; `Awake→ResetBehaviour` Patrol; flags independientes de teleport, aviso, ataque y muerte. | `UpdateCombatState`, `EnterPatrol`, `UpdateCombat`, `UpdateAttack` (299,326,431,696): detección/pérdida cambian estado; telegraph y ataque por temporizadores; pull cancela teleport/ataque; muerte inicia respawn Patrol. No equivale al Blink de Assassin. | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| `BugCrawlerAI` — `Melee/BugCrawler.prefab` | `LocomotionState` Moving/Stopped, decisiones/adhesión y muerte separadas; `Start` intenta adherir y reinicia decisiones. | `FixedUpdate`, `ResetLocomotionDecisions`, `FollowSurface`, `HandleDeath`: movimiento/pausa/giros por tiempos y superficie; pull/knockback interrumpe adhesión; sin máquina de ataque propio; muerte y respawn con recuperación de pose. | KEEP_IN_CONTROLLER |
| `FlyingEnemyAI` — `Flying/FlyingEnemy.prefab`, `FlyingEnemy02.prefab`, `FlyingEnemy03.prefab` | `FlightState` Patrol, Chase, ReturnToPatrol; Patrol por valor inicial; flags de daño/muerte. | `UpdateFlight`, `UpdateChase`, `UpdateReturnToPatrol`, `HandleDamage`, `HandleDeath` (151,209,225,449,463): detección → Chase, pérdida → retorno, proximidad al origen → Patrol; daño/knockback condiciona física; muerte/respawn propios. Sin ataque de estado dedicado identificado. | KEEP_IN_CONTROLLER |
| `RangedEnemyAI` — `Ranged/RangedEnemy.prefab`, `RangedEnemy_Triple.prefab` | Estado táctico implícito por flags de alerta, pérdida, espera, telegraph, burst, recuperación y muerte; `VisualState` None/Idle1/Idle2/Walk/Attack es presentación, no FSM táctica. Inicial sin alerta; `Awake` reinicia ciclo de patrulla. | `FixedUpdate`, `StartTelegraph`, `BeginBurst`, `UpdateBurst`, `CancelAttackSequence`, `ExitCombat` (271,618,647,672,792,1085): visión/distancia gobiernan; daño, pérdida y muerte cancelan o cambian recuperación. Triple configura 3 disparos y sincronización; estándar visual sin referencias serializadas, EA-14. | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| `ForestArcherAI` — `Ranged/BasicEnemy_ForestArcher.prefab` | `ArcherState` Idle, Attack, BackJump, Recovery, Hurt, Death; Idle valor inicial. | `FixedUpdate`, `EvaluateIdle`, `StartAttack`, `AnimationEvent_FireProjectile`, `FinishAttack`, `TryStartBackJump`, `OnDamaged`, `OnDied` (88–319): rango/línea disparan o saltan; evento revalida; pérdida/rango cancela; daño aéreo prioriza aterrizaje, EA-07/08; muerte destruye, no afirmar respawn. Tiempo global. | KEEP_IN_CONTROLLER |
| `BurstTurretAI` — `Ranged/BurstTurret.prefab` | `TurretState` Retracted, Deploying, Burst, Waiting, Retracting; `Start` fija Retracted. | `Update`, `BeginDeploying/Burst/Waiting/Retracting`, `UpdatePlayerDetection` (71–252): detección/línea → despliegue/ráfaga/espera; pérdida → retracción. No se identifican callbacks de daño/respawn en controlador; no asumir inmunidad del prefab. | KEEP_IN_CONTROLLER; locomoción N/A |

Deku/Champes/Plant comparten clase pero difieren en configuración de ataque/Animator; Flying 3 comparte clase sin declarar igualdad de todos los overrides; Ranged Triple y estándar difieren en ráfaga y visual; Assassin usa blink y reloj/relays propios. Inventario completo y diferencias serializadas en `ENEMY_AI_F4_LOCOMOTION_REPORT.md` y `ENEMY_AI_F4_COMBAT_REPORT.md`; no se infiere que los 14 recibieran nuevas pruebas F4.7.

## Ciclo de vida y limpieza

| Dueño / métodos | Inicialización, suscripciones y desactivación | Daño, muerte, recuperación y límite |
|---|---|---|
| Basic `Awake` 197, `OnEnable/OnDisable` 229/237, `HandleDeath`, `RespawnAfterDeath` | Inicializa reloj, body, centro, referencias visuales y busca Player por tag si falta; subscribe/unsubscribe a daño, muerte y ruido; disable cancela hit recovery y restaura escala. | Limpia `TargetMemory` en muerte/respawn y salida de combate, cancela ataques según ramas y restablece posición/estado; `WaitForSecondsRealtime`. No declarar limpieza universal de todas las flags en cualquier disable sin prueba. |
| Ranged `Awake` 221, `OnEnable/OnDisable` 242/250, `HandleDeath`, `RespawnAfterDeath` | Busca Player si no hay target, inicializa reloj/patrulla y oculta aviso; subscribe/unsubscribe daño/muerte/ruido; disable cancela recovery, ataque e idle y restaura escala. | Limpieza de memoria por `ClearLastKnownPlayerPosition` en salida/reset; respawn con espera real; proyectiles existentes tienen ciclo independiente. Recovery depende de presencia de objetivo. |
| Melee `Awake/OnEnable/OnDisable` 105/130/137, `HandleDamage/Death`, `DeathAndRespawnRoutine` | Cachea componentes/spawn y offset; desarma hitbox; subscribe eventos e inicia Idle; disable desuscribe, desarma, escala reloj/daño y Animator a 1. `RefreshTarget` busca durante Update. | DamageableDummy emite daño/muerte, controlador cambia Hurt/Death y desarma; `WaitForSeconds` global escalado, restaura salud/pose y entra Idle. No afirmar cancelación explícita de toda coroutine en cualquier disable. |
| Assassin `Awake/OnEnable/OnDisable` 118/136/147, `HandleDamage/Death`, `DeathAndRespawnRoutine` | Adquiere target, desarma, fija facing y subscribe; disable desuscribe, cancela ofensiva y restaura reloj/daño/Animator. | `WaitForSecondsRealtime` global; respawn Idle, `DamageableDummy.RestoreFullHealth`. Orden del relay y fallback Recovery sigue INCONCLUSIVE. |
| Blink `Awake`, `OnEnable/OnDisable`, `HandleDeath`, `RespawnAfterDeath` | Adquiere/cachea target y reinicia comportamiento; suscribe muerte; disable desuscribe, cancela teleport/ataque/pausa y restaura escala. | Detención por daño físico delegado; espera real de muerte/respawn. No se atribuye `TargetMemory` a esta clase. |
| Crawler `Awake/Start/OnEnable/OnDisable`, `HandleDeath`, `RespawnAfterDeath` | Cachea body/collider/pose; Start intenta adhesión; suscribe muerte y desuscribe/restaura reloj y daño. | Esperas reales, reaparición/adhesión propias; sin target/arma ofensiva de FSM. |
| Flying `Awake/OnEnable/OnDisable`, `HandleDamage/Death`, `RespawnAfterDeath` | Guarda posición, resuelve objetivo, suscribe daño/muerte; disable desuscribe y restaura escalas. | Esperas reales y retorno de vuelo; no generalizar reinicio de todas las referencias al objetivo. |
| Archer `Awake/OnEnable/OnDisable`, `OnDamaged/OnDied` | Inicializa body cinemático, visual Idle; suscribe/desuscribe daño/muerte. `FindTarget` busca en ciclo propio. | DamageableDummy notifica; Hurt aéreo/aterrizaje y destrucción diferida son específicos; sin rutina de respawn propia identificada. |
| Turret `Awake/Start` | Cachea collider, monta y retrae; Start inicia Retracted; busca objetivo mediante su lógica. | No se identifican `OnEnable`, `OnDisable`, `OnDestroy` ni suscripción de daño propias en clase; no afirmar restauración/respawn o inmunidad del prefab. |

`DamageableDummy.OnDisable` cancela pull, restaura escala y flash; `RestoreFullHealth` limpia knockback/stagger/pull y escala. `MeleeWeaponHitbox.OnDisable/Disarm` desarma y limpia HashSet. `EnemyProjectile.OnEnable/OnDisable` reinicializa vida/hit/escala y Animator. Sus efectos no equivalen a una limpieza total de controladores o coroutines. No se identificó un contrato común de `OnDestroy` que autorice centralización. Suscripciones, referencias, velocidades, coroutines y ataques deben mantenerse según cada rama; ausencia de cobertura dinámica específica es INCONCLUSIVE, no defecto confirmado.

## Capacidades temporales y magnéticas

`PlayerCombat.RefreshTimePulseTargets` usa `OverlapCircle`, máscara, `GetComponentInParent<ITimePulseTarget>`, `CanBeAffectedByTimePulse`, deduplicación y escala por tipo; al salir/desactivar restaura 1. `GetTimePulseScale` distingue Enemy/Projectile; valores serializados por defecto del consumidor 0,1/0,05 no prueban overrides o activación integrada. `PlayerCombat` busca `IMagneticPullTarget` mediante `OverlapBox`, filtro de daño, objetivo delante, `IDamageable` y deduplicación. Compatibilidad estática no acredita ejecución real de habilidad.

| Controlador / prefabs | Temporal directo: reloj, Animator y alcance | Magnético directo: política y coordinación |
|---|---|---|
| Basic / BasicEnemy | Sí; `SetTimePulseScale` reloj local + daño; movimiento/ventanas/cooldowns locales; no modifica Animator en ese método. Proyectiles N/A. | Sí; delega a DamageableDummy si activo/vivo, FixedUpdate respeta pull/knockback. |
| Melee / Deku, Champes, Plant | Sí; reloj + daño + `animator.speed`; movimiento y estados/recovery locales; muerte `WaitForSeconds` global. | Sí; `TryBeginMagneticPull` cancela ataque y delega; dependencia de estado/arma. |
| Assassin / Forest Assassin | Sí; reloj + daño + `animator.speed`; blink, ataque, cooldown y recovery locales; muerte espera real. | Sí; cancela ofensiva, entra Hurt y delega; preservar hitbox y orden. |
| Blink / BlinkMelee | Sí; reloj + daño; ataque/telegraph local, búsqueda/teleport no escalado local; Animator no se ajusta en ese método. | Sí; cancela teleport y ataque antes de delegar. |
| Crawler / BugCrawler | Sí; reloj + daño, movimiento/decisiones locales; ataque propio N/A, contacto del componente separado. | Sí; delega; pull/knockback afecta adhesión. |
| Flying / tres Flying | Sí; reloj + daño; vuelo local, búsqueda global no escalada y snap de retorno no generalizables; ataque propio N/A. | Sí; delega; movimiento aéreo/daño específico. |
| Ranged / estándar y Triple | Sí; reloj + daño; aviso/burst/cooldown locales, proyectiles son receptores independientes; no se ajusta Animator directamente en setter. | Sí; delega, coordinación por flags y FixedUpdate; no extrapolar con/sin objetivo. |
| Archer / Forest Archer | No declara ITimePulseTarget; ataque/salto/recovery usan tiempo global. `DamageableDummy` posee setter propio pero eso no demuestra exposición por interfaz del controlador o activación integrada. | No declara IMagneticPullTarget; DamageableDummy tiene método de pull, pero no se infiere descubrimiento por PlayerCombat ni inmunidad deliberada. |
| Turret / BurstTurret | No declara ITimePulseTarget; despliegue/ráfaga usan tiempo global. `EnemyProjectile` sí implementa interfaz por instancia. | No declara IMagneticPullTarget; torreta estacionaria no prueba inmunidad deliberada o política de boss. |

Los siete controladores que implementan reloj inicializan escala 1; `EnemyLocalClock.SetTimeScale` limita inferiormente a 0 y no fija máximo explícito en ese método. `DamageableDummy.SetTimePulseScale` y `EnemyProjectile.SetTimePulseScale` limitan a ≥0,01, sin máximo explícito allí. Escala global y valores del consumidor son independientes. Disable restaura escala en los controladores compatibles según código; muerte/respawn pueden emplear tiempos globales y/o `RestoreFullHealth` con sus propias reglas. Proyectiles ya creados no heredan automáticamente el reloj del lanzador. No se asume congelación de gravedad/inercia, contacto o eventos gobernados por otra fuente. F4.4 validó aplicaciones directas representativas, no todos los prefabs ni la activación completa desde habilidad.

`DamageableDummy.CanStartMagneticPull` exige vida y estado físico compatible; `TryBeginMagneticPull` exige source/collider, distancia y duración positivas, establece velocidad inicial cero y usa movimiento/colisiones propios. Sus restricciones y la comprobación de la interfaz del consumidor son distintas. Salida de pull/desactivación/restauración se hace en DamageableDummy; muerte/respawn y cancelación de ataque siguen en cada dueño. No se declara integración real, inmunidad deliberada ni ausencia de efectos laterales únicamente por tipo.

## Interfaces, dependencias y EA-01

| Contrato | Implementación / consumidor / efectos | Evaluación |
|---|---|---|
| `IDamageable.TakeDamage(DamageInfo)` | DamageableDummy; PlayerCombat busca receptor; eventos `Damaged/Died/Defeated` comunican a controladores/EssencePowerAbility. `DamageInfo` transporta daño/dirección, knockback, stagger y atacante. | ALREADY_ABSTRACTED; no interfaz universal de lifecycle identificada. |
| `ITimePulseTarget` | Siete controladores + EnemyProjectile; PlayerCombat consulta capacidad/tipo y restaura escala. | ALREADY_ABSTRACTED; relojes y escalas no uniformes. |
| `IMagneticPullTarget` | Siete controladores; PlayerCombat requiere receptor y `IDamageable`; DamageableDummy ejecuta pull delegado. | ALREADY_ABSTRACTED; cancelaciones y estados son específicos. |
| `IBugCrawlerObstacle` | Contrato específico de obstáculo de Crawler; no una capacidad universal. | KEEP_IN_CONTROLLER / ALREADY_ABSTRACTED donde corresponda. |
| Relays y eventos `DamageableDummy` | Melee/Assassin/Archer reciben callbacks de Animator; eventos C# conectan muerte/daño y recompensa. | ALREADY_ABSTRACTED; orden y desuscripción son contratos propios. |

**EA-01 permanece pendiente, sin cambio de prioridad ni implementación.** Matriz actual: Archer y Turret sin las dos interfaces en sus controladores; proyectiles sí pueden recibir Time Pulse de forma independiente; estacionario no implica automáticamente inmune. Propuestas de diseño futuras, no aprobadas: temporal por defecto o inmunidad configurable; atracción configurable e inmunidad magnética; resistencias individuales y excepciones explícitas para estacionarios y futuros bosses; cooldowns en reloj local cuando el diseño lo exija. Cada combinación afectaría telegraph/burst, Animator/eventos, física y aterrizaje Archer, trayectoria/proyectiles, interrupción, muerte y recuperación. Antes de decidir, diseño debe especificar semántica y overrides por arquetipo y probar activación real, restauración y no regresión; no presupone defecto por ausencia de interfaz.

## Matriz de candidatos y decisión

| Candidato | Duplicación, cobertura y coste/riesgo | Clasificación |
|---|---|---|
| Transición genérica `EnterState` Melee/Assassin | Ambos asignan enum y Animator, pero guardas, Attack/Death, cancelación, Hurt, blink y Return difieren. Parametrizar callbacks y orden añade acoplamiento; evidencia de Recovery Assassin condicionada. | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Limpieza general de OnDisable/respawn | Hay desuscripciones y escala 1 repetidas, pero target, hitbox, ruido, coroutines, Animator y tiempos globales difieren. Cambiar orden/lifecycle arriesga regresión; no se ha demostrado una primitiva sin estado suficientemente útil. | INCONCLUSIVE para equivalencia / KEEP_IN_CONTROLLER |
| Aplicación Time Pulse y pull | Delegación textual repetida, pero Assassin/Melee/Blink cancelan acciones, otros delegan y Animator difiere. Interfaces y reloj ya existen; wrapper de setter añadiría delegación sin reducir políticas. | ALREADY_ABSTRACTED / KEEP_IN_CONTROLLER |
| Gestor universal de FSM o capacidades | Unificar estados implícitos y explícitos introduciría contratos, configuración y transiciones ajenas; torreta/Archer y comportamientos físicos quedarían forzados. Coste y riesgo superan beneficio demostrado. | No extracción; políticas KEEP_IN_CONTROLLER. |

Estimaciones de coste y beneficio son cualitativas, no perfilado. No se identifica candidato con beneficio suficiente; no se requieren pruebas adicionales para una extracción que no se recomienda. Si aparece una necesidad independiente con consumidor y frontera concretos, definir contrato, preservación de orden y pruebas diferenciales mínimas antes de cualquier propuesta.

## Evidencias, limitaciones y F4.7-B

Se consultaron `AUDITORIA_ENEMY_AI.md`, `VALIDACION_ENEMY_AI.md`, `ESTABILIZACION_ENEMY_AI.md`, `ENEMY_AI_F4_CHARACTERIZATION.md`, los informes de TargetMemory, Perception, SpatialQueries, LocalClock, Locomotion y Combat, `ENEMY_AI_F4_ARCHITECTURE.md` y el plan. Evidencia aplicable: `Evidencias/EnemyAI/F44BLocalClock.evidence.txt`, `F44BLocalClockPending.evidence.txt`, derivadas normalizadas F44B41/F44B42, `F45Block.evidence.txt`, `F45CombatInitial.evidence.txt`, `F45CombatTripleRetest.evidence.txt` y `EnemyAIPhase3Coverage.evidence.txt`; conservar sus resultados y trazabilidad originales. La independencia de reloj en montaje con cuerpos inmovilizados no prueba locomoción; ataques/ráfagas Ranged alterados y activación integral de habilidades siguen NOT_RUN. F4.4 Assassin conserva PARTIAL y `GO_F4_4_B_CONDITIONAL_CLOSEOUT`, Recovery causal exacto INCONCLUSIVE y preparaciones por reflexión. F4.5 Locomotion y F4.6 Combat mantienen NO_EXTRACTION_RECOMMENDED; no se duplican repeticiones como cobertura adicional.

Se preservan EA-01/02/03/05/07/08/09/10/12/13/14, limitaciones visuales y geométricas, así como cualquier otra incidencia documentada. F4.7-B **no se inicia**: se propone consolidación documental reducida de esta matriz y decisión; si no surge un candidato concreto con beneficio, cierre sin extracción. No proponer batería completa; una propuesta futura debe justificar las pruebas estrictamente necesarias de interrupción, OnDisable, escala y restauración en los consumidores afectados. No iniciar F4.8.

## Integridad

Rama main, HEAD `e6cbfc59a44761651e8ef2d01700fe00f78aefc7`, índice vacío. Las 16 exclusiones del manifiesto F4.6 incluyen Prologue y 15 evidencias originales y coinciden con sus hashes. Manifiesto `ENEMY_AI_F4_COMBAT_COMMIT_MANIFEST.md` SHA256 `125BBB8AB60FD23108CA66B1CAF01FBB5A4CFA643040C90DD9768A14041FF756`; Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Producción rastreada, validadores, módulos, prefabs, Animator, clips y demás escenas intactos frente a HEAD; no se ejecutaron Unity o pruebas ni se preparó el índice.

## F4.7-B — consolidación contractual y decisión definitiva

**GO_F4_7_STATES_CAPABILITIES_NO_EXTRACTION_APPROVED / F4.7_STATES_CAPABILITIES_NO_EXTRACTION_APPROVED.** Se consolida `NO_EXTRACTION_RECOMMENDED` para los nueve controladores y 14 prefabs enumerados en F4.7-A. La revisión es estática y documental; no añade pruebas ni convierte compatibilidad declarada en comportamiento integrado demostrado.

### Contratos preservados y candidatos

Las matrices F4.7-A mantienen estados explícitos, flags implícitos, prioridades, pérdida de objetivo, ataques, daño, recuperación y retorno en cada controlador. Basic/Ranged tienen memoria y estado táctico diferentes; Melee/Assassin comparten nombres pero difieren en Return, Blink, guardas de Attack y Recovery; Flying/Crawler, Archer y Turret tienen contratos específicos. Una transición con el mismo nombre no garantiza iguales entradas, efectos o reloj.

Awake/Start, OnEnable/OnDisable y las rutinas de muerte conservan adquisición del jugador, suscripciones, limpieza de memoria/temporizadores, cancelación de ataques, hitboxes, escala y respawn según cada implementación. `DamageableDummy`, `MeleeWeaponHitbox` y `EnemyProjectile` ya encapsulan responsabilidades propias; no garantizan por sí solos limpieza universal de referencias, coroutines o estados de controladores.

| Candidato residual | Decisión |
|---|---|
| `EnterState` compartido Melee/Assassin | **DISTINCT_CONTRACT / KEEP_IN_CONTROLLER**: callbacks, orden de cancelación, Return, Blink, Animator y guardas hacen que la parametrización introduzca más acoplamiento y riesgo que el beneficio demostrado. |
| Limpieza genérica de desactivación/respawn | **INCONCLUSIVE** como equivalencia integral; **KEEP_IN_CONTROLLER**: memoria, eventos, escala, hitbox, referencias, tiempos y coroutines difieren. No se convierte incertidumbre en PASS. |
| Delegación de Time Pulse y pull | **ALREADY_ABSTRACTED / KEEP_IN_CONTROLLER**: interfaces y reloj ya existen; Assassin/Melee/Blink cancelan acciones de forma distinta y solo algunos setters actualizan Animator. |
| Gestor universal de estado, capacidades o ciclo de vida | No extracción: unificaría estados y orden no equivalentes sin beneficio suficiente. No hay candidato residual cuya exclusión carezca de justificación. |

Se preservan `EnemyLocalClock`, `ITimePulseTarget`, `IMagneticPullTarget`, `IDamageable` y componentes especializados. El reloj admite escala 0; `DamageableDummy` y `EnemyProjectile` mantienen mínimos independientes 0,01. La aplicación directa de escala y la compatibilidad estática no acreditan activación real de las habilidades del jugador ni congelación de física ajena. TargetMemory, Perception, SpatialQueries, Locomotion y Combat conservan sus decisiones anteriores.

### EA-01 — decisión independiente

**EA-01: DESIGN_DECISION_REQUIRED.** La matriz F4.7-A registra compatibilidad estática por controlador y prefab: siete controladores declaran ambas interfaces; ForestArcherAI y BurstTurretAI no las declaran en sus controladores. El proyectil implementa Time Pulse por separado. La ausencia de interfaz no demuestra defecto ni inmunidad deliberada, ni la presencia demuestra integración real.

Como propuesta futura no aprobada, diseño puede evaluar compatibilidad temporal por defecto, atracción y posibles inmunidades temporales/magnéticas configurables, resistencias individuales y excepciones para estacionarios y futuros bosses. Debe especificar cuándo los cooldowns usan reloj local y sus efectos en gameplay, Animator/eventos, proyectiles, física, interrupciones y recuperación. Una eventual implementación exigiría pruebas dirigidas de activación real, restauración, muerte/respawn y no regresión por capacidad y consumidor afectado. Esto no resuelve, cierra ni cambia EA-01.

Se preservan EA-02/03/05/07/08/09/10/12/13 y las demás incidencias, EA-14 visual y limitaciones geométricas. Recovery de Forest Assassin conserva causalidad **INCONCLUSIVE** y el cierre condicionado existente. Los PASS, INCONCLUSIVE, NOT_RUN, N/A, preparaciones por reflexión y límites de trazabilidad se mantienen en sus fuentes.

### Roadmap y preparación de F4.7-E

| Etapa | Estado |
|---|---|
| F4.7-A | CLOSED |
| F4.7-B | CLOSED_NO_EXTRACTION |
| F4.7-C | N/A_NO_EXTRACTION |
| F4.7-D | N/A_NO_INTEGRATION |
| F4.7-E | PENDING_CONSOLIDATION |
| F4.7-F | PENDING_COMMIT_AND_SYNC |
| F4.8 | PENDING_FULL_REGRESSION |

C y D son N/A, no PASS ni implementaciones. F4.7-E **no se inicia aquí**. Propuesta: comparar HEAD e índice y producción/validadores; verificar hashes de las 16 exclusiones; inventariar documentos y referencias de evidencia reutilizada; revisar privacidad, secretos y whitespace incluso en no rastreados; preparar manifiesto INCLUDE / EXCLUDE / REVIEW. Reservar la regresión funcional integral para F4.8; no repetir una batería por un cierre documental.

Referencias de evidencia enumeradas en F4.7-A verificadas como existentes; sus resultados conservan el alcance original. Integridad: rama main, HEAD `e6cbfc59a44761651e8ef2d01700fe00f78aefc7`, índice vacío; 16 exclusiones coinciden con `ENEMY_AI_F4_COMBAT_COMMIT_MANIFEST.md` SHA256 `125BBB8AB60FD23108CA66B1CAF01FBB5A4CFA643040C90DD9768A14041FF756`. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; producción, validadores, interfaces, módulos, prefabs, Animator, clips y demás escenas sin diff rastreado frente a HEAD.

## F4.7-E — consolidación documental en curso

F4.7-A CLOSED; F4.7-B CLOSED_NO_EXTRACTION; F4.7-C N/A_NO_EXTRACTION; F4.7-D N/A_NO_INTEGRATION; F4.7-E consolidación en curso; F4.7-F PENDING_COMMIT_AND_SYNC; F4.8 PENDING_FULL_REGRESSION. C/D no son PASS ni implementaciones. Se preservan NO_EXTRACTION_RECOMMENDED, estados y capacidades particulares, EnemyLocalClock, interfaces y componentes existentes. EA-01 permanece DESIGN_DECISION_REQUIRED y las propuestas de gameplay no están aprobadas.

La auditoría compara HEAD, validadores, interfaces, producción, las 16 exclusiones y referencias históricas. No se requieren pruebas funcionales nuevas para este cierre documental mientras producción y validadores permanezcan intactos; la regresión integral sigue reservada a F4.8. Se conservan incidencias, límites de trazabilidad y Recovery Assassin INCONCLUSIVE. El inventario, hashes y estado de privacidad/whitespace figuran en `ENEMY_AI_F4_STATES_CAPABILITIES_COMMIT_MANIFEST.md`.
