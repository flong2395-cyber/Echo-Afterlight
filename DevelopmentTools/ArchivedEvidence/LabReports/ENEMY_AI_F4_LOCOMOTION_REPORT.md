# F4.5-A — auditoría arquitectónica de locomoción

**PARTIAL_LOCOMOTION_ARCHITECTURE.** Auditoría estática; no se ejecutó Unity ni pruebas. Hay candidatos de composición, pero no se recomienda extraer aún: falta demostrar equivalencia de filtros, geometría, secuencia física y ciclo de vida. La comprobación de integridad detectó que Prologue no conserva el hash exigido; se dejó intacta. No se inicia F4.5-B.

## Inventario de prefabs

Rutas relativas a `Assets/Prefabs/Enemies/`; valores serializados observados, velocidades en unidades de mundo/s, distancias en unidades. Otros overrides de componentes y variantes requieren inventario campo a campo antes de migrar; ausencia de un campo en esta tabla no afirma equivalencia de prefab.

| Controlador | Prefab(s) | Configuración de movimiento observada |
|---|---|---|
| BasicEnemyAI | `Melee/BasicEnemy.prefab` | patrulla 1,5; radio 2,5; persecución 2,75; cuerpo cinemático, gravedad 0 |
| BasicEnemyMeleeAI | `Melee/BasicEnemy_Melee.prefab`, `Melee/BasicEnemy_Melee_Champes.prefab`, `Melee/BasicEnemy_Plant.prefab` | cada uno patrulla 1,5; radio 2,5; persecución 3,5; retorno 1,5; cinemático, gravedad 0; variantes visuales/ataque no se presumen iguales |
| BugCrawlerAI | `Melee/BugCrawler.prefab` | velocidad base 1,5; superficie y esquinas; cinemático |
| FlyingEnemyAI | `Flying/FlyingEnemy.prefab`, `Flying/FlyingEnemy02.prefab`, `Flying/FlyingEnemy03.prefab` | cada uno patrulla 1,5; persecución 2,5; radio 2,5; cinemático; geometría/otros overrides pendientes de comparación |
| RangedEnemyAI | `Ranged/RangedEnemy.prefab`, `Ranged/RangedEnemy_Triple.prefab` | ambos patrulla 1, radio 2, aproximación/retirada 1,75, preferida 4 y demasiado cerca 2,5; Triple habilita espera de patrulla y 3 disparos; cinemáticos |
| BurstTurretAI | `Ranged/BurstTurret.prefab` | estacionaria; locomoción N/A |
| ForestAssassinAI | `Melee/BasicEnemy_ForestAssassin.prefab` | patrulla 1,5, radio 3, persecución 9; cinemático |
| BlinkMeleeAI | `Melee/BlinkMelee.prefab` | patrulla 1,2, radio 8; cinemático |
| ForestArcherAI | `Ranged/BasicEnemy_ForestArcher.prefab` | BackJump 3,5 unidades / 0,6 s; cuerpo inicialmente cinemático; salto cambia física |

## Responsabilidades y contratos

Referencias bajo `Assets/Scripts/Gameplay/`. N/A significa que no se identificó esa responsabilidad en el controlador, no en el prefab completo. En todos los casos knockback/atracción pueden depender de otros componentes; no se confunde escala local 0 con detener gravedad, inercia o física ajena.

| Controlador / referencias | Decisión, estados, física y dependencias | Tiempo, orientación y límites |
|---|---|---|
| Basic `FixedUpdate` 251, `UpdateMovement` 258, `MoveHorizontally` 871, consultas 1448 | Patrulla, Chase hacia objetivo o memoria y retorno Disengage; `MovePosition` con distancia limitada por cast, suelo delante y pared. Reacción, ataques/recovery, espera, daño, stagger y pull impiden o cambian movimiento; memoria/visión eligen destino. Salto/teletransporte N/A. | `Update` refresca reloj y `FixedUpdate` desplaza por fijo local; 0 detiene desplazamiento solicitado, no toda física; restauración continúa reloj. `UpdateVisuals` usa flip y movimiento en Animator. F4.4-B.2.1 midió escalas, con alerta preparada en parte. |
| Melee `Update` 154, `FixedUpdate` 195, movimiento 432–564 | Decisiones Idle/Patrol/Chase/Return en Update; solo Patrol/Chase/Return mueven en fijo; `MovePosition`, cast y suelo; ataque/recovery/hurt, muerte, knockback/stagger y pull condicionan control. Salto/blink N/A. | `localClock.fixedDeltaTime`; orientación `SetFacing` 698, Animator ajustado por escala. Cero suspende desplazamiento calculado; física externa no garantizada. Evidencia recovery F4.4-B, no validación exhaustiva locomotora. |
| BugCrawler `FixedUpdate` 116, `GetCurrentMovementDistance` 261, `FollowSurface` 269, `MoveToSurfacePose` 562 | Adhesión a superficie, tangente, esquinas y obstáculos; `MovePosition` + `MoveRotation`; pull/knockback desprende, stagger detiene decisiones; variación aleatoria de velocidad. Persecución táctica y salto N/A. | Reloj local y fijo local, decisiones por `time`; velocidad multiplicada por variación. A 0 la distancia calculada es 0, pero adhesión/consultas no se declaran congeladas. Orientación ligada a normal, no flip terrestre equivalente. |
| Flying `FixedUpdate` 108, `UpdateFlight` 151, `UpdateChase` 209, `UpdateReturnToPatrol` 225, `MoveSafely` 273 | Vuelo vectorial, mínimo de distancia al objetivo, cast seguro, retorno interpolado y patrulla; `MovePosition`, incluyendo ajuste directo a origen dentro de tolerancia. Sin precipicios ni salto terrestre; daño/pull/stagger condicionan. | Fijo local; búsqueda de objetivo explícitamente global no escalada según F4.4; retorno incluye snap que impide afirmar inmovilidad absoluta a 0. `FaceDirection`; restauración no reinicia reloj. |
| Ranged `FixedUpdate` 271, `GetMoveDirection` 575, `UpdatePatrol` 1203, `MoveHorizontally` 1538 | Aproxima por encima de distancia preferida, se retira bajo mínimo, mantiene distancia intermedia; sin visión usa memoria. Patrulla con pausas, secuencia y aceleración de reanudación; telegraph/ráfaga, reacción, knockback/stagger/pull condicionan. `MovePosition`, casts, suelo y giro retardado. Salto/blink N/A. | Fijo local y `unscaledTime` local para esperas; `patrolResumeAccelerationElapsed` usa fijo local. 0 congela distancia de IA y reloj, no actualizaciones visibles de memoria. F4.4-B.3 cubre ambas variantes con montaje limitado; no probó ráfaga escalada. |
| Archer `FixedUpdate` 88, `TryStartBackJump` 180, `TryFindJumpDestination` 198, `IsSafeArc` 209, `IsGrounded` 268 | Sin patrulla/persecución: retroceso parabólico según rango de combate, destino y segmentos seguros; usa `linearVelocity`, gravedad, cambio a cuerpo dinámico y vuelve cinemático; bloqueo/hurt y aterrizaje gobiernan recuperación. Consultas físicas y trayectoria específicas; no reemplazar ni optimizar EA-02. | `Time.time` y fijo global, sin EnemyLocalClock/interfaz temporal del controlador. Cero local de otros receptores no implica congelación. `ApplyFacing` bloqueado durante salto, Animator específico. |
| Blink `FixedUpdate` 164, `UpdatePatrol` 335, `UpdateCombat` 431, `MoveHorizontally` 817 | Patrulla, pausas, persecución y teleport con selección/validación propios; `MovePosition`, casts y `linearVelocity` a cero; estados de ataque y telegraph bloquean movimiento. `SpatialQueries` ya envuelve consultas, no sustituye política de destino ni EA-09. | Alias de reloj local, fijo local y pausas locales; `SetTimePulseScale` delega daño. Cero congela progreso local pero no garantiza inmovilidad física; restauración preserva reloj. Orientación visual específica. |
| Assassin `Update` 161, `FixedUpdate` 199, `UpdateBlink` 323, `MoveHorizontally` 447, `SetFacing` 618 | Decisión táctica en Update; Patrol/Chase en fijo; `MovePosition`, cast y suelo; teleport escribe `body.position` y anula velocidad tras seleccionar destino seguro. Ataque, Recovery, Hurt, Blink, muerte y pull bloquean marcha. `SpatialQueries` ya abstrae consultas, no selección. | `localClock.fixedDeltaTime`, `unscaledTime` local; Animator.speed sigue escala; a 0 distancia calculada y reloj se detienen, no se afirma física externa. Recovery causal condicionado F4.4-B.4.2 / EA-03. |
| Turret `Update` 71 | Máquina de despliegue y disparo estacionaria; movimiento, suelo, salto, persecución y Rigidbody locomotor N/A; KEEP_AS_IS. | Tiempo global escalado y búsqueda global no escalada según F4.4; no extrapolar capacidades temporales del prefab. |

Velocidad y aceleración: no se detecta una aceleración locomotora general compartida; Ranged posee aceleración de reanudación y Flying interpolación de dirección/velocidad en retorno. Archer calcula velocidad balística; el resto usa distancia por paso o lógica propia. Orientación/flip y Animator son políticas propias. No se declara equivalencia de aplicación de knockback o Time Pulse integral sin prueba de habilidades.

## Duplicación y composición

| Candidato | Clasificación | Evidencia y decisión |
|---|---|---|
| Desplazamiento horizontal limitado Basic/Ranged | REVIEW | Ambos `MoveHorizontally` y casts tienen forma sintáctica próxima (Basic 871/1448; Ranged 1538/1634). Validar íntegramente filtros, exclusiones, separación y orden antes de afirmar equivalencia funcional; una función pura de distancia permitida es candidata, no módulo universal. |
| Desplazamiento Melee/Assassin | REVIEW | Ambos usan cast y MovePosition (Melee 512/559, Assassin 453/447); diferencias en tipos, filtros, buffers y suelo requieren comparación exacta y pruebas. |
| Suelo y obstáculos | REVIEW | Basic/Ranged usan raycasts y cast propios; Assassin/Blink usan también `SpatialQueries` para consultas concretas. Similitud no prueba mismo filtrado, colisiones o gestión de saturación. |
| `SpatialQueries` en Blink/Assassin | ALREADY_ABSTRACTED | Envoltorios de Raycast/OverlapBox existentes; conservar tamaños, filtros y política; EA-09 sigue P2 provisional. |
| Estrategia de patrulla, aproximación, retirada, chase, giro, ataques y recuperación | KEEP_IN_CONTROLLER | Tácticas, prioridades, memoria, Animator y estados divergentes; compartir nombres no justifica compartir política. |
| Crawler superficies, vuelo, Archer BackJump y ejecución/selección de teleport | KEEP_IN_CONTROLLER | Geometría y físicas particulares; no hay segundo consumidor equivalente demostrado. |
| Interfaz común, clase base, máquina de estados o controlador monolítico | DESIGN_DECISION_REQUIRED | No hay contrato común suficientemente probado; evitar introducirlos como prerequisito. |
| `EnemyLocalClock`, Perception, TargetMemory | ALREADY_ABSTRACTED | Mantener API y políticas existentes; sin temporizadores en TargetMemory. |
| Extracción concreta inmediata | No se clasifica EXTRACT | Aún no se ha demostrado una frontera con equivalencia funcional suficiente; propuesta de composición solo tras caracterización. |

## Caracterización y migración propuesta

1. Inventariar overrides completos, collider, capas, cuerpos y Animator de los 14 prefabs; comparar filtros y funciones de Basic/Ranged y después Melee/Assassin con casos límites. No sustituir SpatialQueries.
2. Basic y ambos Ranged: contrastar desplazamiento, velocidad, pasos, tiempo local, estados y colisiones en patrulla, persecución/memoria, aproximación, retirada, distancia preferida, parada y giro; reutilizar F4.4-B.2.1/B.3, incluidos sus límites y repeticiones. Tolerancias históricas: Basic tres pasos a velocidad más 0,025; Ranged 0,085 patrulla y 0,130 combate, reloj 0,09 s. Añadir límites y contactos no cubiertos, no repetir PASS por rutina.
3. Melee tres prefabs y Assassin: caracterizar suelo, bordes, obstáculo, giros, daño/pull y recuperación antes de comparar; reutilizar F4.4 recovery y F4.4-B.4 ataque sin convertir causalidad Recovery INCONCLUSIVE en PASS. Fijar tolerancias a partir de paso físico y resolución de colisión, antes de ejecutar; no inventar tolerancias existentes.
4. Después, solo si filtros y políticas son demostrablemente equivalentes, extraer una primitiva sin estado para cálculo/aplicación horizontal, con decisiones y relojes en consumidores. Ensayar antes/después en cada prefab; revertir propuesta si cambia orden de física o resultados. Evaluar wrappers de suelo por separado; no forzar interfaz compartida.
5. Mantener Flying, Crawler, Blink y Archer fuera de primera extracción. Caracterizar por separado 2D aéreo/snap a origen, superficies/esquinas, geometría y saturación de teleport, y arcos/aterrizaje de BackJump; no resolver EA-02/09. Turret N/A.

Aceptación futura: equivalencia de estado, desplazamiento, velocidad, pasos, orientación, contacto, continuidad temporal y limpieza, con tolerancias fijadas antes de medir; preservar fuentes globales/locales, inputs y serialización, no modificar escenas ni prefabs de referencia. Casos 1/0,5/0,25/0/1 solo donde aplique; medir física residual a 0. EA-01 diseño pendiente; EA-02 optimización pendiente; EA-03 dependencia e incertidumbre causal; EA-09 y EA-13 P2 provisional. Activación integrada de habilidades y ráfagas Ranged bajo alteración temporal siguen NOT_RUN. Esta auditoría no autoriza implementación.

## Integridad

Rama `main`, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío. Las 11 evidencias originales excluidas coinciden con hashes del manifiesto F4.4. El único diff rastreado frente a HEAD antes de este informe es `Assets/Scenes/Prologue.unity`, EXCLUDE / UNKNOWN_ORIGIN: SHA-256 observado `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, distinto del requerido `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`. No se modificó ni restauró; origen y momento del cambio no establecidos. El resto de producción y módulos rastreados no tiene diff; no se certifica el hash requerido de Prologue. Se requiere investigar esa discrepancia antes de declarar integridad completa.

Investigación posterior F4.5-A.1: ver `ENEMY_AI_F4_PROLOGUE_INTEGRITY_REPORT.md`. El hash anterior no se encontró en las ubicaciones examinadas; las diferencias frente a HEAD no pueden atribuirse íntegramente al cambio entre hashes. La escena permanece excluida y sin restaurar.

## F4.5-A.3 — consolidación y plan de caracterización

**GO_LOCOMOTION_ARCHITECTURE_READY**, limitado a preparar la futura caracterización; no autoriza ejecutar F4.5-B ni extraer código. Resolución de integridad separada: **GO_PROLOGUE_RETENTION_APPROVED_WITH_LIMITATIONS**; ambas instancias se conservan, origen UNKNOWN_ORIGIN e investigación causal INCONCLUSIVE. El SHA-256 protegido para intervenciones posteriores es `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; el histórico `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB` no se borra. La aceptación no demuestra equivalencia funcional. BurstTurret locomoción N/A; vuelo, superficies, BackJump y teleports mantienen sus responsabilidades específicas.

### Grupo 1 — BasicEnemyAI y RangedEnemyAI

Candidatos `MoveHorizontally`, `GetAllowedHorizontalDistance`, `IsWallAhead`, `HasGroundAhead`, `CreateWorldFilter`: Basic líneas 871 y 1448–1518; Ranged 1538 y 1634–1705. En la lectura, los cuerpos de cálculo de cast y suelo son sintácticamente iguales: cast añade separación, ignora el propio collider, filtra normal opuesta y aplica separación al objetivo; raycast de suelo parte de `bounds.min.y+0,05`. Esto no demuestra equivalencia funcional de filtros efectivos, máscaras, buffers, estado, ejecución ni políticas. Basic patrulla/persigue memoria y retorna; Ranged aproxima, retrocede, mantiene distancia y dispone de pausas/aceleración de patrulla. Prefabs: BasicEnemy, RangedEnemy y RangedEnemy_Triple. Desplazamiento horizontal `MovePosition` en FixedUpdate por fijo del reloj local, con condiciones de bloqueo/ataque/pull específicas.

Caracterizar antes de cualquier extracción: suelo continuo, borde, pendientes, obstáculos y normales, triggers/capas, objetivo y colliders hijos, separación, buffers llenos, cambios de dirección y pausas, memoria sin visión y reanudación; escalas 1/0,5/0,25/0/1 y fuerzas físicas externas cuando proceda. Registrar Δx, pasos, tiempo local/global, velocidad, distancias de cast, hits, normal, estado, dirección, Animator y reanudación. Reutilizar F4.4-B.2.1 y B.3 para escalas ya cubiertas: Basic tolerancia tres pasos a velocidad más 0,025; Ranged 0,085 patrulla, 0,130 combate y 0,09 s de reloj. Definir tolerancias de geometría y saturación antes de medir, ligadas al paso y distancia de separación. Aceptar candidato solo si filtros, orden, buffers y observables coinciden en cada prefab; riesgo de falsos bloqueos, cambio de separación y regresión de preferencias tácticas. No repetir PASS sin variación de riesgo justificada.

### Grupo 2 — BasicEnemyMeleeAI y ForestAssassinAI

Candidatos `GetAllowedHorizontalDistance`, `HasGroundAhead`, `MoveHorizontally`: Melee líneas 512–565; Assassin 447–476. Ambos usan cast horizontal, normal opuesta y descuento 0,01, pero no se declaran equivalentes: Melee usa `obstacleMask`, `Physics2D.RaycastNonAlloc`, exclusiones de hijos y objetivo; Assassin usa `CreateWorldFilter`, `SpatialQueries.Raycast` e `IsSolidWorldCollider`; Melee acepta `allowed > 0`, Assassin `> Mathf.Epsilon`. Decisiones y secuencias de estados y blink también difieren. Prefabs afectados: BasicEnemy_Melee/Deku, Champes, Plant y BasicEnemy_ForestAssassin. Las decisiones se actualizan en Update y el desplazamiento físico de patrulla/persecución —y retorno de Melee— en FixedUpdate, con fijo local; las interrupciones y el Animator pertenecen al controlador.

Caracterizar diferencias de máscaras, triggers, hijos propios y del objetivo, geometría de suelo y borde, saturación, pequeños desplazamientos/epsilon, separación y normal; medir Δx, velocidad, pasos, hit y filtro, estado, facing, reloj y Animator; incluir daño, stagger, pull, ataque, recuperación y restauración en los casos no acreditados. Reutilizar evidencias F4.4 de recovery y B.4/B.4.1/B.4.2 para Assassin, manteniendo Recovery causal INCONCLUSIVE y entradas por reflexión. Tolerancias de nuevos casos deben fijarse antes de ejecutar a partir de paso físico, separación y precisión de flotante; no extrapolar las del grupo 1. Riesgos: rechazar suelo válido, bloquear objetivo o alterar prioridad de movimiento/ataque y blink; EA-03 y EA-09 quedan intactas.

Orden propuesto: primero comparar estáticamente configuración y caracterizar Grupo 1 con prefabs reales; luego Grupo 2 por su filtrado y consultas diferenciadas; mantener vuelo, crawler, Blink y Archer fuera de primera propuesta. Un eventual módulo por composición solo se evaluará tras pruebas comparativas y revisión de costos/beneficios, sin clase base universal ni duplicar SpatialQueries o EnemyLocalClock. Criterio general: equivalencia de observables y políticas específicas, restauración de escenas y ausencia de cambios en producción; si no se acredita, KEEP_AS_IS. EA-01, EA-02, EA-03, EA-09 y EA-13 permanecen pendientes; ataques/ráfagas Ranged bajo alteración temporal y activación integrada de habilidades siguen NOT_RUN.

# F4.5-B.1 — ejecución funcional inicial, Grupo 1

**PARTIAL_LOCOMOTION_CHARACTERIZATION.** Se ejecutó Unity 6000.5.10f1, sin cambios de producción, sobre BasicEnemy, RangedEnemy y RangedEnemy_Triple. El prompt detallado F4.5-B.1 no se encontró en los archivos accesibles; se aplicó el plan F4.5-A.3 al subconjunto descrito, sin declarar completada la caracterización.

Validador `Assets/Editor/F45B1.cs`: Tundra 14,38 s sin errores CS; assembly Editor 20:33:42 UTC posterior a fuente 20:32:47, SHA-256 de fuente registrado en evidencia `CF315033EC2292A5439D517B8914D92AB671311A906F597752E3AD4861687416`. Escena temporal, prefabs reales, rigidbodies cinemáticos sin inmovilización horizontal, gravedad 0 para aislar desplazamiento. Distancia de patrulla ampliada a 100 y espera de patrulla Ranged deshabilitada en instancias de ensayo; geometría creada temporalmente. `HasGroundAhead` y `GetAllowedHorizontalDistance` se observan por reflexión, mientras el movimiento ocurre por FixedUpdate real; no constituye prueba de activación integrada de jugador ni cubre estados de combate.

| Caso | BasicEnemy | RangedEnemy | RangedEnemy_Triple |
|---|---|---|---|
| Suelo continuo | PASS Δx 0,690; 23 pasos | PASS Δx 0,420; 21 pasos | PASS Δx 0,440; 22 pasos |
| Borde | PASS Δx 0,180; suelo falso y espera | PASS Δx 0,160; suelo falso y espera | PASS Δx 0; suelo falso y espera |
| Pared sólida | PASS Δx 0,150; distancia permitida 0,045 | PASS Δx 0,160; permitida 0,035 | PASS Δx 0,160; permitida 0,035 |
| Trigger | PASS Δx 0,510; cast permitido 0,5 | PASS Δx 0,360; cast permitido 0,5 | PASS Δx 0,380; cast permitido 0,5 |

Umbrales del montaje: suelo/trigger Δx >0,15; borde/obstáculo Δx <0,4 con suelo ausente o distancia permitida <0,1. La evidencia registra tiempos locales y referencia, pasos, velocidad, estado y constraints; no registra normales ni secuencia completa de hits. Triple borde se detuvo desde el inicio: PASS solo para condición de no avanzar, no para trayecto hasta borde. Escala 1 únicamente; resultados previos de escalas se conservan en F4.4, no se repitieron. No se demostró equivalencia completa entre controladores.

NOT_RUN: pendientes, capas excluidas, normales variadas, separación y colliders de objetivo/hijos, buffers llenos, giro/reanudación completos, memoria sin visión bajo geometría, fuerzas externas, escalas adicionales en estos escenarios y activación integrada. Sin prompt detallado accesible no se afirma cobertura exhaustiva F4.5-B.1. Limpieza del validador PASS: cero raíces y persistentes nuevos; escenas y activa restauradas, timeScale 1; sin auditoría independiente separada. HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, Prologue SHA-256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, 11 evidencias originales excluidas sin discrepancias; índice vacío. Evidencia `Evidencias/EnemyAI/F45B1Initial.evidence.txt` SHA-256 `AA8472D53490EBD51686418D18249927AA3B6AAAFF331CB575D0E1B0835FEFF8`.

# F4.5-B.1.1 — resultados adicionales del Grupo 1

**PARTIAL_LOCOMOTION_GROUP1_CHARACTERIZATION.** Se ejecutaron nuevos escenarios en Unity 6000.5.10f1 y se preservan los PASS de B.1 y F4.4 sin volver a contarlos. Tres compilaciones de validadores Tundra 10,43 / 11,60 / 19,01 s, sin errores CS; las evidencias registran el assembly y hash de fuente. Se usaron prefabs reales en escenas temporales, observación por reflexión de métodos privados y consultas Physics2D reales. La asignación de objetivo y máscaras se efectuó en instancias temporales. Las consultas de filtros se hicieron en posiciones estáticas; no se presentan como desplazamiento funcional ni detección real del jugador.

| Contrato / caso | BasicEnemy | RangedEnemy | Triple | Resultado y límite |
|---|---|---|---|---|
| Capa 8 incluida, obstáculo sólido | 0,245 | 0,245 | 0,245 | OBSERVED distancia permitida, normal (−1,0); mask 256, triggers=false |
| Capa 9 excluida / trigger capa 8 | 1 / 1 | 1 / 1 | 1 / 1 | OBSERVED sin hits físicos para cast de 1,05 |
| Hijo propio | 1 | 1 | 1 | OBSERVED sin hit en este montaje, no demuestra filtro lógico si Physics2D ya lo excluye |
| Objetivo raíz y collider hijo | 0,195 / 0,195 | 0,195 / 0,195 | 0,195 / 0,195 | OBSERVED para distancia física 0,245; separación 0,05. Primer montaje etiquetó incorrectamente hijo como principal: INCONCLUSIVE para raíz en ese registro; corregido en `Targets` |
| Otro enemigo | 0,295 | 0,295 | 0,4462 | OBSERVED distancia permitida; geometría de Triple difiere; sin objetivo asignado |
| Cast 3/4/5 hits físicos | 0,28 / 0,28 / 0,28 | igual | igual | OBSERVED, capacidad 4; 5 hits en consulta de control con buffer 32. Contador de entradas no nulas puede contener valores anteriores y **no** es conteo devuelto por la consulta limitada; orden no garantizado |
| Suelo 3/4/5 hits físicos | True / True / True | igual | igual | OBSERVED, buffer 4; consulta de control con buffer 32. No prueba ausencia de omisiones relevantes bajo otra geometría |

Ambos métodos `GetAllowedHorizontalDistance` y `HasGroundAhead` usan arrays de cuatro; no se confunden con buffers Perception/SpatialQueries. La primitiva sigue **INCONCLUSIVE** para equivalencia general: montajes específicos coinciden, pero no cubren todos los filtros. Patrulla/persecución y las decisiones de distancia/táctica permanecen **KEEP_IN_CONTROLLER**, no se declara equivalencia entre controladores. Las pruebas previas F4.4 cubren escalas y movimientos documentados; no acreditan el resto de esta matriz.

Pendientes: se observó desplazamiento físico en superficies temporales rotadas ±20° y ±55° a escala 1, en dirección positiva. Ejemplos: +20° Basic 0,630 y Ranged/Triple 0,380/0,400; +55° los tres 0 con cast permitido 0; −55° los tres 0 con suelo falso. **OBSERVED, no PASS de contrato de pendientes**: el montaje usa gravedad 0, no asegura contacto inicial equivalente ni transición horizontal-pendiente y no prueba dirección negativa. No se infiere límite de ángulo ni defecto. Evidencia con ruta personal preservada y derivada normalizada registrada separadamente.

NOT_RUN: pendientes en sentido opuesto y transición, jugador delante/detrás durante aproximación/retirada con percepción real, giro completo/flip/Animator y reanudación, impulso horizontal/vertical y knockback a 1/0, interacción completa con combate y retorno, comparaciones representativas de saturación, y verificación de todos los efectos secundarios. Las observaciones previas no permiten cerrar esos contratos; no se autoriza extracción ni se emite GO. EA-01/02/03/09/13 sin cambios.

Limpieza propia PASS en ejecuciones; auditoría independiente posterior: Boot activa, tres raíces, cero objetos/colliders temporales F45B11, cero proyectiles de escena y cero persistentes, timeScale 1. Escenas restauradas; Prologue hash `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, 11 evidencias originales excluidas sin discrepancias; índice vacío. Producción y módulos rastreados sin nuevos cambios frente al inicio.

Evidencias SHA-256: `F45B11FiltersInitial.evidence.txt` `D263CB12CC827741621889D868F56656406EA895C057B1AFA263787A69557016`; fuente histórica `F45B11FiltersInitial.validator.cs.txt` `BCEEB538A5FB168FF3AF790C94C668E05E2F01FE9C8083F2AC4CB328799EA375`; `F45B11Targets.evidence.txt` `A8A7A4EB2797AEF0D1BA4568B6BF31DC230903EA42A2BE9DC824746D679CE520`; `F45B11Slope.evidence.txt` `A4764EF78E9533CBD6E0284D205541F2894B5B5BEBC2C4EC0A7895936FF068B1`; derivada `F45B11Slope.normalized.evidence.txt` `DC5DA87F3B327C154DCA86B0030396939193DE20310004F716A52AD4E1053122`; `F45B11Independent.evidence.txt` `0B4F24C62D0389CDA1953EFA089844208797732C178D97B0399C192375FEF6C1`. Fuentes finales: `F45B11.cs` `9EBBD453EDF54A67D7825FA7E75A38B71696553C59F226962A07115634F62C40`; `F45B11Slope.cs` `C1F4033D01CDA55D927F556D53AD353BD9D527BC09DD29F789038C393786BB99`; `F45B11Audit.cs` `C38AA75F19E9C06581F3973FAD3ED8FBE28746CF31B82AF2230FB06C84365628`.

# F4.5-B.1.2 — giro y orientación Grupo 1

**PARTIAL_LOCOMOTION_GROUP1_TURN_CHARACTERIZATION.** Unity 6000.5.10f1 compiló validador Editor (Tundra 10,27 s; repetición dirigida 15,00 s; assembly 20:55:53 UTC posterior a fuente 20:55:33). Tres prefabs reales, escena temporal y cuerpos libres horizontalmente; suelo y pared artificiales, gravedad 0, `patrolDistance=100`, idle de Ranged deshabilitado. Se establecieron por reflexión `patrolDirection`, `facingDirection` y `lastMoveDirection` como condición inicial; los giros por pared/borde y reanudaciones fueron naturales. No se invocaron métodos de giro.

| Prefab | Pared derecha→izquierda / izquierda→derecha | Borde derecha→izquierda / izquierda→derecha | Visual / Animator |
|---|---|---|---|
| BasicEnemy | PASS repetición / PASS inicial | PASS / PASS inicial | flipX coherente con facing, Animator observado |
| RangedEnemy | PASS lógico/físico repetición / PASS | PASS / PASS repetición | SpriteRenderer hijo queda flipX=false en ambos sentidos; `visualRenderer` y `visualAnimator` del controlador no están asignados y el prefab no tiene Animator en ese visual. No equivale al mecanismo de Triple. |
| RangedEnemy_Triple | PASS / PASS inicial | PASS / PASS inicial | flipX coherente con facing, Animator observado |

La primera ejecución tuvo dos timeouts durante interrupciones del editor (Basic pared hacia derecha y Ranged borde hacia izquierda), y cuatro resultados INCONCLUSIVE de Ranged por sonda visual nula. Se preserva y repite únicamente Basic pared inicial y los cuatro casos Ranged; la repetición observa el SpriteRenderer hijo sin asignarlo al controlador. El `PASS` de Ranged repetido significa que el sprite permaneció sin flip, conforme a esa configuración observada; no afirma coherencia visual con facing. `Animation` del prefab Ranged estándar N/A por ausencia de Animator en su visual. En repetición, desde detección de giro hasta 0,08 unidades de movimiento inverso: Basic pared 0,109 s; Ranged pared 0,116/0,120 y borde 0,107/0,157 s. En ejecución inicial, intervalos y estados completos están en evidencia. La velocidad Rigidbody registrada es cero en un cuerpo cinemático con MovePosition; los desplazamientos y tiempos de muestra permiten estimar velocidad media, no son velocidad instantánea. La dirección etiquetada `direccionCast` se infiere de `patrolDirection` y lectura del código, no es captura de llamadas físicas; no convertirla en verificación directa. Por ello la caracterización de dirección efectiva de consultas y velocidad horizontal/vertical completa sigue **INCONCLUSIVE**, sin GO.

Responsables: Basic `ShouldTurnAround`, `StartPatrolWait`/`FinishPatrolWait`, `CanMoveInDirection`, `UpdateVisuals`; Ranged `UpdatePatrol`, `StartPatrolWait`/`FinishPatrolWait`, `CanMoveInDirection`, `UpdateVisualPresentation`. La separación de orientación y movimiento queda **DISTINCT_CONTRACT** por configuración visual de Ranged estándar y diferencias de Animator/políticas; extracción de orientación común **INCONCLUSIVE** hasta verificar llamadas de cast y velocidad bajo más estados. No se aprueba Locomotion.

Limpieza propia PASS y restauración de escenas; auditoría independiente: Boot activa, tres raíces, cero temporales/colliders/proyectiles/persistentes, timeScale 1. Producción y módulos rastreados intactos frente al inicio; Prologue `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 evidencias originales intactas; índice vacío. Incidencias pendientes sin cambios.

SHA-256: `F45TurnInitial.evidence.txt` `EC0FE24A4C5E2A94FE77438EA5ECDE3DB03367FA900EEF46B278E88F977C13E9`; `F45TurnInitial.validator.cs.txt` `784F5C69168ACD1E5FCBD9D9AE948E4D8F702D3E0DC3DC38A270BB5CE0EAA374`; `F45TurnRetest.evidence.txt` `0FD2FAADFACEC11A9C3C4E63F21C1B6461278B7D65106252563C256312AA67FA`; `F45TurnIndependent.evidence.txt` `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`; `Assets/Editor/F45Turn.cs` `225B8422AD44F70A9A8C4E46818AA997583D73772212F50A6592F03AD6EF3D9E`; `F45TurnAudit.cs` `FAAEBCDDF10D00E93310A189681FA8F49CA63613BA7A9EF96CAF7689826C6A7A`.

# F4.5-B.1.2.1 — cierre dirigido de giro

**REVIEW_LOCOMOTION_GROUP1_TURN_CONDITIONAL_CLOSEOUT.** Unity 6000.5.10f1 compiló `F45TurnClose.cs` (Tundra 12,32 s, sin errores CS; assembly 21:12:33 UTC posterior a fuente 21:11:48) y ejecutó seis escenarios físicos dirigidos, uno por sentido y prefab. Se conservan las pruebas B.1.2 y sus inconclusos; no se repitió la batería completa. Se usaron pared/suelo temporales, gravedad 0, Rigidbody2D sin bloqueo horizontal, escala 1; dirección inicial/facing/lastMove establecidos por reflexión. El giro por pared fue natural.

## Pasos físicos y casts

La sonda de prueba, sin instrumentar producción, calcula velocidad media por paso como Δposición / `Time.fixedDeltaTime` (0,020 s); también registra `Rigidbody2D.linearVelocity`, cero en estos cinemáticos con MovePosition. En los seis giros el paso de espera inmediatamente anterior y el de cambio tuvieron Δx=0 y Δy=0; el primer paso inverso llegó 0,020 s después del giro detectado, con Δy/Δt=0. Antes de detenerse la marcha observada fue ±1,5 unidades/s en Basic y ±1 en ambos Ranged. El registro contiene posiciones y todos los pasos anteriores y posteriores.

| Prefab | Primer paso tras giro derecha→izquierda | Primer paso tras giro izquierda→derecha |
|---|---|---|
| BasicEnemy | −1,5 u/s, facing −1 | +1,5 u/s, facing +1 |
| RangedEnemy | −1 u/s, facing −1 | +1 u/s, facing +1 |
| RangedEnemy_Triple | −1 u/s, facing −1 | +1 u/s, facing +1 |

La muestra visual de la sonda ocurre en FixedUpdate: en Triple el flip todavía mostraba el sentido anterior en el primer paso, mientras B.1.2 observó el flip actualizado posteriormente; no se presupone sincronía entre FixedUpdate y LateUpdate. Ranged estándar mantuvo flip=false. `desdeGiro` mide desde el primer paso en que la sonda detecta cambio de dirección, no el inicio de la espera ante obstáculo.

Con pared asimétrica, invocación por reflexión de `GetAllowedHorizontalDistance` con distancia 2 devolvió delante/detrás 1,095/2 en Basic y Ranged estándar en ambos sentidos; Triple 0,7562/2 y 1,7362/2. Posición y bounds del montaje explican que esas distancias no son una comparación de equivalencia geométrica. Estos valores son **evidencia conductual de las consultas invocadas por el validador** y los giros naturales confirman respuesta a pared; no capturan los argumentos internos durante la llamada natural. La lectura de `ShouldTurnAround`/`CanMove` y `GetAllowedHorizontalDistance` permite inferir la dirección, pero inferencia estática y captura directa no son equivalentes. Captura directa sin instrumentar controladores no quedó disponible. Se propone cierre condicionado para el contrato observado, no PASS de captura directa.

## Configuración visual Ranged estándar

`RangedEnemy.prefab` serializa `enemyVisual` al hijo con SpriteRenderer; no serializa referencias `visualRenderer` ni `visualAnimator` en el controlador y el hijo visual no contiene Animator. `RangedEnemyAI.Awake` no asigna automáticamente esas referencias; `UpdateVisualPresentation` solo actualiza flip/animación si no son null. No se encontró mecanismo alternativo de orientación visual ni animación en ese controlador para dicha instancia. `RangedEnemy_Triple.prefab` sí enlaza `visualRenderer` y `visualAnimator` y contiene Animator. La sonda y B.1.2 observaron flip=false en estándar incluso mirando a la izquierda. **Posible defecto de configuración / UNKNOWN_ORIGIN**, pendiente de revisión; no se ha demostrado una intención de diseño ni un fallo funcional en gameplay. No se asignaron referencias ni corrigió el prefab.

Clasificación: **DISTINCT_CONTRACT** para orientación visual efectiva entre variantes; decisiones de giro/espera **KEEP_IN_CONTROLLER**; extracción de primitiva común **INCONCLUSIVE** hasta decidir cómo preservar explícitamente la variante sin renderer. La aceptación condicionada no autoriza Locomotion ni declara equivalencia global. Los demás contratos Grupo 1 siguen pendientes.

Limpieza propia PASS; auditoría independiente: Boot activa, tres raíces, cero temporales/colliders/proyectiles/persistentes, timeScale 1; escenas restauradas. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; Prologue `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, 11 evidencias originales intactas; producción y módulos sin nuevos diffs. Incidencias existentes intactas.

Evidencia `Evidencias/EnemyAI/F45TurnClose.evidence.txt` SHA-256 `282B583E713DEC70874E4B6C84A40AA39FFC8C3C6BC97B78649424C08FB76A56`; auditoría `F45TurnCloseIndependent.evidence.txt` `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`; fuente `Assets/Editor/F45TurnClose.cs` `37120EFBA93F0B44878EB38F55BFF60E8A77D5977FF864649A0C8F0B87A51043`.

# F4.5-B.1.3 — fuerzas externas y knockback Grupo 1

**PARTIAL_LOCOMOTION_GROUP1_EXTERNAL_FORCES_CHARACTERIZATION.** Se acepta arquitectónicamente **GO_LOCOMOTION_GROUP1_TURN_CONDITIONAL_CLOSEOUT**, preservando el dictamen histórico REVIEW y la ausencia de captura directa de casts. Hallazgo visual Ranged estándar registrado como **EA-14 P2 provisional / UNKNOWN_ORIGIN**, sin corregir referencias.

Unity 6000.5.10f1 compiló `F45Force.cs` (Tundra 17,70 s) y `F45ForceZero.cs` (12,28 s); assemblies posteriores a fuentes, sin errores CS. Prefabs reales en escenas temporales: cuerpos cinemáticos, masa 1, gravedad original 0 y FreezeRotation; sin inmovilización horizontal. `patrolDistance=100` y se deshabilitó idle de Ranged en instancias temporales. En reposo se fijó/liberó la espera por reflexión; no es reposo natural. Sonda Editor registra cada paso, posición, velocidad Rigidbody, Δposición/paso, raycast de suelo, knockback, stagger y movimiento; Δposición/paso es velocidad efectiva, no `linearVelocity`.

| Prefab | Impulsos ±X, reposo y +Y a escala 1 | Daño real a 1 | Daño real a 0 y restauración |
|---|---|---|---|
| BasicEnemy | OBSERVED: `AddForce` impulso 2, velocidad inmediata (0,0); patrulla prosigue. Reposo preparado por reflexión se libera. | OBSERVED: daño aceptado; pasos de retroceso −5 u/s, vertical +8/+4/0/−4/−8; marcha +1,5 observada después. | OBSERVED: knockback activo y Δx/paso ≈−0,001 (−0,05 u/s), Δy inicial ≈0,0998 u/s a escala 0; termina tras restaurar. |
| RangedEnemy | OBSERVED: mismos impulsos y velocidad inmediata (0,0); patrulla prosigue. | OBSERVED: daño aceptado; retroceso −5, arco vertical y marcha +1 u/s posterior. | OBSERVED: retroceso lento a escala 0 y finalización tras restaurar. |
| RangedEnemy_Triple | OBSERVED: mismos impulsos y velocidad inmediata (0,0); en escenario de reposo preparado no se observó reanudación dentro de ventana: INCONCLUSIVE. | OBSERVED: daño aceptado; retroceso −5, arco vertical y marcha +1 u/s posterior. | OBSERVED: retroceso lento a escala 0 y finalización tras restaurar. |

A escala 0 se ensayaron adicionalmente impulso horizontal (+2,0) y vertical (0,+2), seguidos de restauración 1; velocidad inmediata permaneció (0,0) y se observaron posiciones finales tras restaurar. **Corrección de etiqueta:** `F45ForceZero` llama al escenario 1 «impulso contrario», pero el vector registrado y aplicado es (0,2): es vertical, no evidencia de impulso contrario a 0. No se modifica la evidencia. No se observó despegue por AddForce ni aterrizaje asociado: con prefabs cinemáticos/gravedad 0, esos subcasos son INCONCLUSIVE, no prueba de física aérea ni justificación para cambiar bodyType. Comparar evolución de pasos, no atribuir un supuesto impulso conservado o amortiguado que no se produjo.

Operaciones originales: Basic `MoveHorizontally` y Ranged `MoveHorizontally` usan `MovePosition`; Ranged `StopPatrolHorizontalMotion` pone X a 0 y conserva Y; ambos tienen otros resets de `linearVelocity` en ciclo de vida. `DamageableDummy.TakeDamage` inicia `ApplyKnockback`; `FixedUpdate` usa `Time.fixedDeltaTime * localTimeScale` y trayectoria `MovePosition`, no un impulso. A escala 0 del EnemyLocalClock, DamageableDummy aplica mínimo independiente 0,01: knockback no se congela completamente. Los controladores comprueban `IsInKnockback`/`IsStaggered`; el orden de FixedUpdate produce un paso pendiente alrededor de la transición, por lo que no se supone simultaneidad exacta. Tiempos y velocidades por paso constan en evidencias; no se modificó `Time.timeScale` global.

Clasificación: movimiento de daño y bloqueo **KEEP_IN_CONTROLLER / DISTINCT_CONTRACT** respecto al avance normal y reloj; extracción horizontal **INCONCLUSIVE**, no aprobada. NOT_RUN/INCONCLUSIVE: impulso contrario y reposo a escala 0, pérdida de contacto y aterrizaje por impulso, comportamiento con velocidad externa distinta de cero, reanudación de Triple en ventana de reposo, tolerancias de bloqueo/cooldown y medición precisa del reloj local/primer paso de recuperación en todos los escenarios; no se extrapola a fuerzas magnéticas ni cuerpos dinámicos. EA-01/02/03/09/13 intactas.

Limpieza propia PASS y restauración de escenas; auditoría independiente: Boot activa, 3 raíces, cero temporales/colliders/proyectiles/persistentes, timeScale 1. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; Prologue SHA-256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 evidencias originales intactas. Sin cambios de producción o módulos respecto al inicio.

SHA-256 evidencias: `F45ForceInitial.evidence.txt` `DF6755DD3E12F5FF97AB13607AFBFCE6DE6957A2A313C80F2446234B7F9BA2EE`; `F45ForceZero.evidence.txt` `02A0A308A878B65A2E175D4629605DB0702BEC89FCA7691BB689D86B2B3A6C54`; `F45ForceIndependent.evidence.txt` `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`. Fuentes `F45Force.cs` `8B3A2D4A2B68A6BD0DFEAFC021776F18E2B7DD988F1A3C847EB41A84DD1B9870`; `F45ForceZero.cs` `0AE80966CA20F9236D0551B4F2132C085312E74B53CB9E7AE72010671040774C`; `F45ForceAudit.cs` `FFA6FCEE7F3EE47800E2C21DFA674BBF0DD3BB087D0437209D6C01F845F74413`.

## F4.5-B.1.3 — continuación dirigida de casos pendientes

**PARTIAL_LOCOMOTION_GROUP1_EXTERNAL_FORCES_CHARACTERIZATION**, sin sustituir el registro anterior. Unity 6000.5.10f1 compiló `F45ForceFinish.cs` (Tundra 19,94 s; assembly 04:31:07 UTC posterior a fuente 04:30:12, sin errores CS) y ejecutó instancias temporales de los tres prefabs. Los casos existentes de giro, pendientes y knockback PASS no se repitieron. Los cuerpos conservaron configuración de prefab: cinemáticos, masa 1, gravedad 0, sin inmovilización horizontal. Reposo/espera preparado y liberado por reflexión; `patrolDistance=100` e idle Ranged deshabilitado. `Time.timeScale` global sin cambios.

| Caso dirigido | Basic | Ranged | Triple |
|---|---|---|---|
| Impulso contrario −2 a escala 0 | OBSERVED: velocidad inmediata 0, marcha tras restaurar | OBSERVED: igual | OBSERVED: igual |
| Impulso +2 en reposo a 0 y restauración | OBSERVED: velocidad inmediata 0; marcha tras liberar y restaurar | OBSERVED: igual | OBSERVED: igual |
| Velocidad externa asignada (1,1) a escala 0 y `AddForce` vertical (0,2) | OBSERVED: velocidad permanece (1,1), movimiento físico Δ(0,02,0,02) por paso fijo de 0,02 s | OBSERVED: igual | OBSERVED: igual |
| Reposición preparada a 1, ventana ampliada | OBSERVED marcha tras liberar | OBSERVED marcha tras liberar | OBSERVED marcha tras liberar: x 0,49→1,91 al final de ventana; resuelve observación inconclusa anterior bajo montaje artificial |

La velocidad (1,1) se **asignó directamente por el validador a la instancia**, no se presenta como respuesta al impulso. En esos casos escala local cero no inmovilizó la física cinemática; la velocidad externa se conservó en los pasos registrados y el impulso no produjo cambio inmediato. Tras restaurar 1 se observó posición final y velocidad, pero no se ha aislado en todos los pasos la suma de movimiento de IA y velocidad externa. El despegue por `AddForce` y aterrizaje siguen **INCONCLUSIVE**: bajo configuración cinemática y gravedad 0 el impulso no originó un salto; no se modificó bodyType o gravedad para fabricar uno. La sonda de suelo es un raycast diagnóstico, no `IsTouching` ni prueba concluyente de contacto físico.

La evidencia previa `F45ForceInitial.evidence.txt` demuestra daño aceptado y trayectoria de knockback por pasos a 1 y a 0 con mínimo propio 0,01; no se reetiqueta como impulso. Sigue pendiente instrumentar el valor acumulado del EnemyLocalClock y medir inequívocamente duración de bloqueo y primer paso de recuperación en cada escenario, así como aislar recuperación/aterrizaje de una velocidad externa vertical impuesta. No se declaran PASS sobre esas mediciones. La primitiva horizontal permanece **INCONCLUSIVE**; la táctica y el daño **KEEP_IN_CONTROLLER**, sin extracción aprobada. EA-14 P2 provisional y EA-01/02/03/09/13 permanecen pendientes.

Limpieza propia PASS y restauración de escenas; auditoría independiente posterior: Boot activa, tres raíces, cero temporales/colliders/proyectiles/persistentes, timeScale 1. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; Prologue `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, 11 evidencias originales intactas. Ningún cambio nuevo de producción o módulos respecto al inicio.

SHA-256: `Evidencias/EnemyAI/F45ForceFinish.evidence.txt` `73AB503454B325E87D7F9EB9D09647C1B844674105C0FA4584A7275181700FAF`; `F45ForceFinishIndependent.evidence.txt` `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`; `Assets/Editor/F45ForceFinish.cs` `DA875489F1181E7F1C7E0B465C79FBB11F8CE0DA169C00CD52C0F9EB8E152B82`.

## F4.5-B.1.3.1 — cierre dirigido de daño y recuperación

**REVIEW_LOCOMOTION_GROUP1_EXTERNAL_FORCES_CONDITIONAL_CLOSEOUT.** Se conservan el PARTIAL y los INCONCLUSIVE de B.1.3; no se repitió la batería. En ella, `AddForce` no produjo cambio inmediato de velocidad; la velocidad asignada (1,1) sí produjo movimiento físico con reloj local a cero. Son mecanismos distintos. Se conservan los resultados de impulso contrario y reposo a cero y la reanudación de Triple tras liberar el reposo artificial.

### Daño real y bloqueo

Se instanciaron los tres prefabs reales y se llamó `DamageableDummy.TakeDamage` con daño 1, dirección izquierda, knockback 1 y stagger 0,08 s. El validador amplió la distancia de patrulla y deshabilitó el reposo aleatorio de Ranged **únicamente en las instancias de prueba**; no hubo estado Hurt ni liberación de reposo establecidos por reflexión. Sin objetivo, las observaciones de Ranged corresponden a su rama de patrulla; no caracterizan combate con objetivo. `None` en el campo estado de Ranged es una limitación de lectura de la sonda, no un estado demostrado. Se inspeccionaron los flags reales y movimiento. Los registros por paso contienen posición, `rbVel`, desplazamiento dividido por paso, flags y tiempos. `vxDelta/vyDelta` son velocidades efectivas del desplazamiento, no `Rigidbody2D.linearVelocity`. La muestra n=10 captura valores anteriores al daño dentro del mismo paso; la marca DANO registra el resultado inmediato. Paso fijo 0,02 s: resolución temporal aproximada ±0,02 s, sin implicar tolerancia funcional nueva.

| Prefab | Escala inicial | Fin knockback real / local desde daño (s) | Primera traslación positiva observada real / local desde daño (s) | Velocidad efectiva posterior X/Y (u/s) | Expiración del temporizador |
|---|---:|---:|---:|---:|---|
| BasicEnemy | 1 | 0,12 / 0,12 | 0,26 / 0,26 | 1,5 / 0 | 0,12 s local tras fin knockback; movimiento ordenado en paso 0,24 |
| BasicEnemy | 0 → 1 | 0,62 / 0,10 | 0,76 / 0,24 | 1,5 / 0 | tras restauración, 0,12 s local tras fin knockback |
| RangedEnemy | 1 | 0,12 / 0,12 | 0,14 / 0,14 | 1 / 0 | 0,12 s local tras fin knockback |
| RangedEnemy | 0 → 1 | 0,62 / 0,10 | 0,64 / 0,12 | 1 / 0 | 0,12 s local tras fin knockback |
| RangedEnemy_Triple | 1 | 0,12 / 0,12 | 0,14 / 0,14 | 1 / 0 | 0,12 s local tras fin knockback |
| RangedEnemy_Triple | 0 → 1 | 0,62 / 0,10 | 0,64 / 0,12 | 1 / 0 | 0,12 s local tras fin knockback |

**PASS, seis casos:** daño aceptado, knockback y stagger observados, finalización y movimiento posterior medidos. Los marcadores `RECUPERADO` de la evidencia comprueban simultáneamente expiración y desplazamiento, y **no** son necesariamente el primer movimiento: en ambas variantes Ranged, sin objetivo, `movio=True` ya aparece al terminar knockback y la primera traslación positiva se observa en el paso siguiente, mientras el temporizador sigue activo. En Basic el bloqueo se mantiene hasta expirar el temporizador. El orden de consultas en `FixedUpdate` y la rama temprana de patrulla de Ranged explican esta diferencia; no se supone defecto. En los tres casos a cero se restauró tras 0,52 s reales: el reloj del controlador acumuló 0 s, pero `DamageableDummy` aplicó su mínimo 0,01 y el knockback siguió moviéndose lentamente (ejemplo vx efectivo -0,05 u/s y vy aproximadamente +0,098 u/s). Tras restaurar, finalizaron knockback y recuperación. `Time.timeScale` no se modificó. No se midió independientemente una transición visual de Animator Hurt: **NOT_RUN**, no inferir bloqueo de ella.

### Aplicabilidad vertical y clasificación

**PASS configuración:** los tres Rigidbody2D instanciados son Kinematic, masa 1, gravityScale 0, simulated y FreezeRotation; no se alteraron sus ajustes. El mecanismo de locomoción usa `MovePosition`; el movimiento vertical del daño real es desplazamiento programado de `DamageableDummy`, no integración de gravedad. El knockback real produjo valores efectivos ascendentes y descendentes (p. ej. Basic a escala 1: +8, +4, 0, -4 y -8 u/s en pasos sucesivos). **N/A**: exigir despegue y aterrizaje balístico por `AddForce` bajo esa configuración cinemática; la prueba previa no observó respuesta inmediata. Esto no implica que la prueba haya demostrado un aterrizaje bajo gravedad ni que todos los cuerpos cinemáticos compartan todas las políticas. La detección por raycast en el montaje no certifica por sí sola contacto físico de suelo.

**DISTINCT_CONTRACT / KEEP_IN_CONTROLLER:** bloqueo y orden de recuperación de Basic frente a Ranged; dirección, `MovePosition`, estado y relación con daño deben preservarse. **KEEP_IN_CONTROLLER:** coordinación con el knockback vertical y sus escalas independientes. La aplicabilidad de una futura primitiva horizontal sin alterar esos efectos queda **INCONCLUSIVE** hasta caracterización adicional; no se autoriza extracción. Escenarios con objetivo/combatientes activos, transiciones de animación y tiempos distintos a los probados permanecen NOT_RUN para esta intervención. EA-01, EA-02, EA-03, EA-09, EA-13 y el hallazgo de referencias visuales de Ranged estándar se preservan sin resolución.

### Ejecución, limpieza e integridad

Unity 6000.5.10f1 compiló el validador con éxito, sin errores; se registraron avisos preexistentes. La evidencia vincula el SHA256 de la fuente y el assembly cargado en `Library/ScriptAssemblies`, compilado 2026-12-03T04:49:45Z. El validador informó cero raíces temporales y nuevos persistentes, restauración de escenas y escena activa `Assets/Scenes/Boot.unity`, `Time.timeScale=1`. Auditoría independiente posterior de objetos activos e inactivos: Boot, tres raíces, cero objetos y colliders F45Block, cero proyectiles y cero persistentes. Se conserva el inventario de persistentes previos; no se eliminaron objetos legítimos. Esta auditoría independiente comprueba la escena activa, no vuelve a comparar por separado la lista completa de escenas, comprobada por el validador.

Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío. Producción y módulos rastreados sin nuevos cambios: los diffs preexistentes incluyen Prologue y documentación. Prologue sigue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED, SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 originales excluidos coinciden con el manifiesto F4.4. No se alteraron prefabs, escenas, Animator ni clips.

Evidencias persistentes:

- `Evidencias/EnemyAI/F45Block.evidence.txt`: `6D5826ADE005B17ADD0FC9D1AC7753B3FF79D13227F10ECA90773E38531FD083`.
- `Evidencias/EnemyAI/F45BlockIndependent.evidence.txt`: `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`.
- `Assets/Editor/F45Block.cs`: `9AA0CB1CC610B1819149454351054B9DDBCE813BADFC3303A434D53D7D6443A6`.
- `Assets/Editor/F45BlockAudit.cs`: `D87FA8AB9914B62B8B1E2D7241BC654A8734377F206AE207CC80F7C44F9CF98F`.

## F4.5-B.1.4 — pendientes y transiciones geométricas

**PARTIAL_LOCOMOTION_GROUP1_SLOPES_CHARACTERIZATION.** Se acepta arquitectónicamente `GO_LOCOMOTION_GROUP1_EXTERNAL_FORCES_CONDITIONAL_CLOSEOUT`, conservando el REVIEW histórico: coordinación física KEEP_IN_CONTROLLER; despegue/aterrizaje balístico AddForce N/A con la configuración cinemática; knockback vertical observado por separado; diferencias de recuperación Basic/Ranged y mínimo 0,01 de DamageableDummy preservados. La recuperación de Ranged con objetivo activo se traslada a B.1.5; Hurt visual queda fuera de esta intervención.

Unity 6000.5.10f1 compiló sin errores el validador actualizado; se conservan avisos previos. Se ejecutaron 24 combinaciones por ejecución: tres prefabs, ángulos +20, -20, +55 y -55°, y ambos sentidos. La geometría temporal de capa 0 es un único polígono continuo con rampa entre x=-0,5 y +0,5 y tramos horizontales a ambos lados; sin pared adicional ni material asignado. Posición de inicio x=±1,25. Se prepararon por reflexión únicamente las tres direcciones iniciales; los límites de patrulla y las propiedades físicas y de locomoción del prefab se conservaron. No se modificó el tiempo global. `HasGroundAhead` e `IsWallAhead` fueron invocados por separado como diagnósticos; no son captura directa de los argumentos de los casts internos del controlador. La sonda registra posición, velocidad efectiva por desplazamiento, velocidad del cuerpo, consultas, contacto, estado leído y paso; `None` de Ranged es una limitación de lectura y no prueba un estado del controlador. Velocidad por desplazamiento y `linearVelocity` son métricas diferentes. Muestreo físico 0,02 s; registros detallados espaciados aproximadamente 0,1 s, con resolución de evento de un paso.

| Prefab | Ascenso proyectado ±20° | Descenso proyectado ±20° | Ascenso proyectado ±55° | Descenso proyectado ±55° |
|---|---|---|---|---|
| BasicEnemy | CRUCE en X, final ±0,73; 1,33–1,34 s, vx ±1,5, vy 0 | GIRO en ±0,56; 0,82–0,83 s; suelo diagnóstico falso | GIRO en ±0,98; 0,54–0,56 s; pared diagnóstico verdadera | GIRO en ±0,95; 0,56–0,57 s; suelo diagnóstico falso |
| RangedEnemy | CRUCE en X, final ±0,71; 1,96–1,97 s, vx ±1,0, vy 0 | GIRO en ±0,57; 1,15–1,16 s; suelo falso | GIRO en ±0,99; 0,72–0,74 s; pared verdadera | GIRO en ±0,95; 0,77 s; suelo falso |
| RangedEnemy_Triple | CRUCE en X, final ±0,71; 1,96–1,97 s, vx ±1,0, vy 0 | GIRO en ±0,41; 1,31–1,32 s; suelo falso | GIRO en ±0,83; 0,88–0,89 s; pared verdadera | GIRO en ±0,81; 0,90–0,91 s; suelo falso |

Ascenso significa +20/+55 hacia derecha o -20/-55 hacia izquierda; descenso las combinaciones inversas. **CRUCE solo indica que el centro superó la coordenada horizontal opuesta**, no que el cuerpo ascendiera pegado a la superficie. Los giros son observaciones, no fallos. Las consultas son instantáneas y no establecen por sí solas la causa interna exacta. La sonda de contacto `IsTouchingLayers` registró falso en las muestras; con cuerpos cinemáticos, sin gravedad y colocación inicial con separación, esto no acredita contacto sostenido ni ausencia universal de solapamiento. El rayo externo filtrado encontró geometría en varias muestras, pero no equivale a contacto físico. Las transiciones horizontal→pendiente y pendiente→horizontal **con contacto sostenido son INCONCLUSIVE**, así como ascenso/descenso físico adherido; el montaje no demuestra ausencia de obstáculos accidentales por posible penetración o separación. No se infiere límite angular ni defecto del producto. No se cambió Body Type para forzar resultado.

Primera ejecución: **INCONCLUSIVE para rayo de suelo**, pues detectaba el propio enemigo. Se preservó con su fuente y resultados completos. Repetición justificada: el rayo externo excluye jerarquía propia; los 24 resultados y detecciones se conservan independientemente, sin convertir la primera en PASS. Los resultados históricos B.1.1 en ±20 y ±55 siguen OBSERVED con sus limitaciones; no se suman como cobertura independiente de contacto. Las pruebas bajo otras escalas, con materiales distintos o cambios de física son NOT_RUN.

Clasificación: **KEEP_IN_CONTROLLER** para decisiones de borde/pared y patrulla; diferencias de geometría y configuración entre prefabs **DISTINCT_CONTRACT**; equivalencia o parametrización de una primitiva con soporte físico de pendiente **INCONCLUSIVE**. No se aprueba extracción. EA-01/02/03/09/13 y el hallazgo de referencias visuales de Ranged permanecen pendientes.

Ambas ejecuciones informaron limpieza y restauración de escenas PASS; auditoría independiente posterior de objetos activos e inactivos: Boot activa, tres raíces, cero objetos y colliders F45Slope, proyectiles y persistentes; timeScale 1. La comparación completa de escenas la hizo el validador, no la auditoría independiente. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; producción y módulos sin nuevos diffs frente al inicio. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 originales excluidos coinciden con sus hashes. No se alteraron prefabs, Animator, clips ni escenas.

Evidencias y fuentes SHA256:

- `Evidencias/EnemyAI/F45SlopeInitial.evidence.txt`: `ADEA2E66580BD5477E397966CABAC49F2EF215C21A5F6447B9C802950D262BA5`.
- `Evidencias/EnemyAI/F45SlopeInitial.validator.cs.txt`: `284AF821C9E8E174F9E684E903D196EACCB21A77119C682D620AF9D77BEC91BE`.
- `Evidencias/EnemyAI/F45SlopeRetest.evidence.txt`: `8EF5588C9FDB8DD1B9944A3F0BD53392B9DCC4D29396C1B86924884097188D09`.
- `Evidencias/EnemyAI/F45SlopeIndependent.evidence.txt`: `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`.
- `Assets/Editor/F45Slope.cs`: `D1F3A0747DDD8DB7CE637FA719A13BF66030DB358FCD68FDB22C12B1D913B6CF`.
- `Assets/Editor/F45SlopeAudit.cs`: `19DF4A1E87A7AA10254DD9E6D75D450E8798E2C12636F07757ABD02C19D8D4FA`.

## F4.5-B.1.4.1 — contacto geométrico dirigido

**REVIEW_LOCOMOTION_GROUP1_SLOPES_CONDITIONAL_CLOSEOUT.** Se preservan las 24 combinaciones de B.1.4, la ejecución inicial, la repetición y sus INCONCLUSIVE. El cierre propuesto se limita al montaje ensayado; no autoriza extracción ni convierte en PASS la adherencia a pendientes.

### Calibración y límites

La sonda externa utiliza `Physics2D.Distance` entre el BoxCollider2D principal real del prefab y el PolygonCollider2D del terreno temporal, sin cambiar Body Type, gravedad, constraints, Full Kinematic Contacts, colliders, materiales ni locomoción. Registra distancia firmada, `isValid`, `isOverlapped`, puntos y normal devueltos, posición, velocidad efectiva por desplazamiento, velocidad del Rigidbody2D y `IsTouchingLayers`. El rayo auxiliar excluye la jerarquía propia y no acredita contacto. Estado Basic `Patrol`; el valor `None` de Ranged es limitación de la sonda. Se prepara por reflexión únicamente dirección inicial/facing/última dirección. El ajuste vertical se hace una sola vez al montar, no durante la medición.

Primera calibración con dos cajas nominales de lado 1: FAIL con tolerancia 0,001, distancias previstas +0,2/0/−0,2 y observadas +0,18/−0,02/−0,22. La ejecución se detuvo antes del piloto. Segunda calibración de cajas: FAIL, el desfase 0,02 persistió y sus `edgeRadius` serializados eran cero; no se ha determinado su causa. La atribución inicial del desfase a esos radios fue incorrecta. Ambas ejecuciones y fuentes se conservan. Tercera calibración con dos círculos de radio 0,5: **PASS para círculos**, valores esperados y observados +0,2/0/−0,2, tolerancia 0,001; después se ejecutó el piloto Basic y la muestra dirigida. La exactitud subcentimétrica para el par caja/polígono real sigue **INCONCLUSIVE**: la calibración circular no prueba el margen específico del par real. No se interpreta −0,01 como penetración física concluyente ni se extrapola el desfase 0,02 como corrección de los prefabs.

### Mediciones

Se ejecutaron 12 casos: tres prefabs, +20° y +55°, en ambos sentidos, con suelo horizontal–rampa–suelo horizontal de B.1.4. El piloto fue Basic +20° hacia la derecha. Se registraron pasos físicos consecutivos, 0,02 s por paso; coordenadas/normal mostradas por Vector2 tienen precisión de visualización limitada, distancia con seis decimales. La distancia firmada procede de la API entre el collider principal y el polígono, no de callbacks de contacto; `IsTouchingLayers=False` no demuestra separación geométrica en cinemáticos. Las observaciones de cast son consultas externas repetidas, no captura de llamadas internas.

| Prefab | +20° ascenso hacia derecha | +20° descenso hacia izquierda | +55° ascenso y descenso |
|---|---|---|---|
| BasicEnemy | cruza X de −1,25 a +0,73 en 67 pasos; Y≈0,58; distancia mínima −0,373970 | gira en x≈+0,56, 42 pasos; distancia −0,01 en muestras | gira en x≈−0,98 / +0,95, 28 / 29 pasos; distancia −0,01 en muestras |
| RangedEnemy | cruza X de −1,25 a +0,71 en 99 pasos; Y≈0,58; mínimo −0,373970 | gira en x≈+0,57, 58 pasos; distancia −0,01 | gira en x≈−0,99 / +0,95, 37 / 39 pasos; distancia −0,01 |
| RangedEnemy_Triple | cruza X de −1,25 a +0,71 en 99 pasos; Y≈0,57; mínimo −0,373970 | gira en x≈+0,41, 66 pasos; distancia −0,01 | gira en x≈−0,83 / +0,81, 45 / 46 pasos; distancia −0,01 |

**OBSERVED:** en los tres ascensos moderados la distancia de la API se hace considerablemente negativa y la posición Y permanece constante; en este montaje existe solapamiento profundo reportado por la consulta, no ascenso adherido demostrado. Es mucho mayor que el desfase de 0,02 observado en la calibración de cajas, pero no se presenta esa diferencia como una corrección exacta. La entrada y salida se cruzaron en proyección X mientras se medía el solapamiento; contacto sostenido y salida adherida **INCONCLUSIVE**. En descensos/pronunciadas se observó giro sin alcanzar el otro tramo; separación/contacto de magnitud 0,01 **INCONCLUSIVE**. No se repitieron pendientes negativas: se conservan los giros y cruces especulares B.1.4. No se deduce un límite angular universal.

El solapamiento observado es un **posible problema dependiente del montaje**, no un defecto independiente confirmado: el polígono temporal, la colocación inicial y el régimen cinemático pueden influir. Se recomienda revisar contra geometría real del juego y calibrar específicamente caja–polígono antes de atribuirlo a producción; no se abre incidencia de producción sin esa evidencia. Decisiones de patrulla y coordinación física **KEEP_IN_CONTROLLER**, diferencias **DISTINCT_CONTRACT**, equivalencia de primitiva común **INCONCLUSIVE**. Escenarios de terrenos reales y adherencia bajo todas las configuraciones siguen NOT_RUN. Incidencias existentes intactas.

Unity 6000.5.10f1 compiló sin errores; la evidencia final identifica la fuente y assembly actualizado. Los validadores notificaron limpieza y restauración completa de escenas y escena activa; auditoría independiente posterior de activos e inactivos: Boot activa, tres raíces, cero objetos y colliders F45Contact, proyectiles y persistentes; timeScale 1. La auditoría independiente no vuelve a comparar la lista completa de escenas. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; producción y módulos sin nuevos diffs. Prologue permanece EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED, SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 originales excluidos verificados.

Evidencias SHA256:

- `Evidencias/EnemyAI/F45ContactInitial.evidence.txt`: `4961813E972A6E3BDE92085A5085001AF993A05C145E9910BA2CD814CCF8BF0A`; fuente `F45ContactInitial.validator.cs.txt`: `C70B2774EF7A2FBA71BE01C8A3CC75BA51D3EF03D2132BE8C8B7DA31DD56E8D4`.
- `Evidencias/EnemyAI/F45ContactCalibration2.evidence.txt`: `871AAE638A86827BFFDD7C60A692D4A34F97B8FD8BF167A2EFDD9A70D9C1BFEF`; fuente `F45ContactCalibration2.validator.cs.txt`: `DD6EAB1081811A72BC44694036C951C61E71805C56E60DE8A2E711ACEA1A847C`.
- `Evidencias/EnemyAI/F45ContactRetest.evidence.txt`: `EE5B6965C29DA3A4C301CCBF9EA86C4A67BD51B61BE8D415151CAF084F28EDF5`.
- `Evidencias/EnemyAI/F45ContactIndependent.evidence.txt`: `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`.
- `Assets/Editor/F45Contact.cs`: `3A18F818E0EAA3DD5B5A8ED8D441DD708F1377BCC9831F288898B96E4FF3DE2C`.
- `Assets/Editor/F45ContactAudit.cs`: `4762E3251EF00D73741C337FE3DE37B9D752801AA3D09E81914F77B247CC44DA`.

## F4.5-B.1.5 — interacción de locomoción, objetivo y combate

**PARTIAL_LOCOMOTION_GROUP1_STATE_INTERACTIONS_CHARACTERIZATION.** Se registra `GO_LOCOMOTION_GROUP1_SLOPES_CONDITIONAL_CLOSEOUT`, preservando el REVIEW histórico: decisiones geométricas KEEP_IN_CONTROLLER; contacto fino caja–polígono INCONCLUSIVE; mínimo API −0,373970; desfase de cajas 0,02 de causa desconocida; ascenso adherido no demostrado. El solapamiento continúa como hallazgo dependiente del montaje pendiente de revisión, no defecto confirmado.

### Montaje y evidencias reutilizadas

Se instanciaron los tres prefabs reales sobre suelo temporal, con un objetivo temporal activo etiquetado Player. `Awake` encontró ese objetivo sin establecer por reflexión los estados de percepción, alerta o combate. El objetivo carecía de comportamiento de jugador y permaneció estático; por tanto la prueba caracteriza adquisición perceptiva y locomoción frente a ese objetivo válido, no una partida integrada. Sin alterar física ni temporizadores, la sonda de validador observó por reflexión campos de estado y aplicó `DamageableDummy.TakeDamage` solo tras alerta visual y movimiento; después creó y retiró un oclusor temporal. Escala local 1 y `Time.timeScale` sin cambios. Resolución de eventos físicos 0,02 s; registros de estado general cada cinco pasos, y de recuperación cada paso. `vx/vy` son desplazamientos divididos por paso, no velocidad del Rigidbody2D. La sonda usa tiempo no escalado global para intervalos: el tiempo local acumulado no se registró de forma independiente, aunque la escala local fue 1.

Se reutilizan B.1/B.1.3.1 para patrulla sin objetivo y recuperación sin objetivo; F4.4-B.2.1 para movimiento y memoria Basic; F4.4-B.3 para aproximación, retirada, distancia preferida y memoria Ranged. Las mediciones de aproximación/retirada de F4.4 usaron estados preparados y no acreditan adquisición natural. No se repiten ni se cuentan como nueva cobertura. Se preservan las limitaciones de ataques y ráfagas temporalmente alterados NOT_RUN de F4.4.

### Daño con objetivo activo

| Prefab | Daño aceptado, distancia | Fin knockback desde daño | Primer desplazamiento posterior | Velocidad efectiva X/Y | Recuperación |
|---|---:|---:|---:|---:|---|
| BasicEnemy | sí; 3,995 | 0,12 s | 0,26 s | +2,75 / 0 | temporizador ya expirado |
| RangedEnemy | sí; 5,000 | 0,12 s | 0,26 s | +1,75 / 0 | temporizador ya expirado |
| RangedEnemy_Triple | sí; 4,510 | 0,12 s | 0,26 s | +1,75 / 0 | temporizador ya expirado |

**PASS en este montaje:** objetivo asignado, activo y visible durante daño y recuperación; `hitRecoveryPending` activado, knockback finalizado y primer desplazamiento observado con `hitRecoveryEndsAt=-Infinity`. A diferencia de la patrulla sin objetivo de B.1.3.1, donde Ranged reanudó antes de expirar el temporizador, aquí ambas variantes esperaron a su expiración. La diferencia es contextual, no implica defecto ni cobertura de todos los estados de combate. Duración configurada de recuperación 0,12 s; diferencias de hasta un paso físico deben atribuirse al muestreo.

### Adquisición, combate y pérdida

Los tres prefabs alcanzaron naturalmente `AlertedWithLineOfSight` y se desplazaron con objetivo activo. Ranged estándar y Triple mostraron telegraph con movimiento detenido; Triple también mostró ráfaga activa con velocidad efectiva 0 en muestras. La finalización de la ráfaga y movimiento posterior son observados en la secuencia, sin auditoría de cadencia ni proyectiles. El objetivo no se movió durante ataque: **NOT_RUN**. En Basic no se observó ataque completo en esta ventana: **NOT_RUN** para interacción de ataque Basic. Retirada y mantenimiento de distancia se sustentan en F4.4-B.3 con estados preparados; Basic no implementa esas políticas tácticas Ranged, **N/A** como políticas de Basic.

Tras el oclusor, los tres registraron `AlertedLastKnownPosition`, visión falsa y memoria retenida, con movimiento hacia la posición recordada. Antes de retirar el oclusor, la memoria se limpió y el estado perceptivo llegó a None; hubo movimiento posterior: Basic vx −2,125, Ranged/Triple vx +1,375 en muestras. Tras retirar el oclusor, los tres volvieron a `AlertedWithLineOfSight`. Esto demuestra limpieza y readquisición en este montaje; no demuestra llegada completa al punto inicial de patrulla ni todos los estados de retorno, que permanecen **INCONCLUSIVE**. La memoria y percepción toman decisiones propias; no se atribuye al módulo TargetMemory un temporizador.

La primera ejecución de Triple fue **INCONCLUSIVE**: el desmontaje diferido del objetivo anterior coincidió con el montaje siguiente y el controlador no adquirió el objetivo nuevo. Se conservó esa ejecución; la repetición aislada de Triple obtuvo las mediciones de la tabla. La repetición no constituye cobertura independiente adicional. No se observaron transiciones visuales Hurt ni se ejecutaron pendientes, giro o batería temporal de fuerzas.

Clasificación: decisiones de objetivo, persecución, mantenimiento de distancia, combate, pérdida y retorno **KEEP_IN_CONTROLLER**; bloqueo y recuperación con/sin objetivo **DISTINCT_CONTRACT**; equivalencia de una primitiva horizontal sin alterar estados o efectos laterales **INCONCLUSIVE**. No se aprueba extracción. EA-01/02/03/09/13 y el hallazgo de configuración visual Ranged siguen pendientes.

### Compilación, limpieza e integridad

Unity 6000.5.10f1 compiló las sondas sin errores; cada evidencia identifica SHA256 de fuente y hora del assembly cargado. Los validadores notificaron cero raíces y nuevos persistentes y restauración de escenas/activa. Auditoría independiente posterior de activos e inactivos: Boot activa, tres raíces, cero objetos/colliders F45Combat, proyectiles y persistentes; timeScale 1. La auditoría independiente no vuelve a comparar la lista completa de escenas.

Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; producción y módulos sin nuevos diffs. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 evidencias originales excluidas verificadas.

Evidencias y fuentes SHA256:

- `Evidencias/EnemyAI/F45CombatInitial.evidence.txt`: `BDC746C22F551ED7F94F6A83BD1E1F35B4136893563463509568BE61F35F80BB`; fuente inicial `F45CombatInitial.validator.cs.txt`: `B963FD3F5B6CF7D348A9FD3305FE3C55449324E3C7E87DF3BEE88E8A9BB29D0E`.
- `Evidencias/EnemyAI/F45CombatTripleRetest.evidence.txt`: `5450D0D6C40BB57495480B75D267B27C4423C06199273879F7A4CB166B263B0C`.
- `Evidencias/EnemyAI/F45CombatBasic.evidence.txt`: `40467419020A96C3167FBFFE599354C05CED40BF3DB42A9F4E2EAA76996C0684`.
- `Evidencias/EnemyAI/F45CombatIndependent.evidence.txt`: `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`.
- `Assets/Editor/F45Combat.cs`: `C09FBF590A7CC2F610494F2D0BAD51ED547D2415EC2B3ABA8695F46A0BFA17C7`.
- `Assets/Editor/F45CombatBasic.cs`: `B821E981AE1288BF5924B6675FCF215765D1AD17818B44A5E6EC8E11FC532F53`.
- `Assets/Editor/F45CombatAudit.cs`: `AF297C07E47C5DA67D8D46F02F09552226EA278040393BE503B62996CF667FAA`.

## F4.5-B.1.5.1 — ataque con objetivo móvil y retorno

**REVIEW_LOCOMOTION_GROUP1_STATE_INTERACTIONS_CONDITIONAL_CLOSEOUT.** Se preservan las mediciones de B.1.5: recuperación Ranged con objetivo a 0,26 s, distinta de patrulla sin objetivo; adquisición, retención y readquisición; Triple detenido durante muestras de ráfaga; primer Triple inconcluso y repetición. La recuperación dependiente del objetivo es **KEEP_IN_CONTROLLER**. No se repitió la prueba de daño.

### Montaje y medición

Instancias de los tres prefabs reales, física original y escala local 1. Objetivo temporal etiquetado Player, inicialmente a x=20; a los 0,6 s se desplaza a x=4,5 (Basic) o 5 (Ranged) para permitir patrulla y adquisición natural mediante la referencia encontrada en Awake. No se prepararon estados internos por reflexión ni se forzaron eventos: reflexión solo lee campos. El objetivo es un collider de prueba, no un jugador integrado con PlayerHealth. Se captura posición y velocidad efectiva por desplazamiento, flags, dirección, memoria y estados; resolución física 0,02 s. Los tiempos `fijo` son globales dentro de cada ejecución, no duraciones relativas entre ejecuciones distintas. Se conserva el montaje y la ejecución inicial íntegros, incluso timeouts e inconclusos.

### Ataque

| Prefab | Secuencia y resultado |
|---|---|
| BasicEnemy | Patrulla, adquisición y Chase naturales; ataque activo en `Stop` a fijo 2,240, fin 2,360, recuperación observada y `Chase` a 3,280 con vx +2,75. La reanudación sigue un desplazamiento controlado adicional del objetivo a 3,2 unidades para sacarlo de alcance; no se atribuye a un objetivo inmóvil. **PASS secuencia del controlador** en este montaje, sin acreditar daño al jugador. |
| BasicEnemy, móvil | Durante ataque activo, objetivo a 1, 2 y −1 unidades relativas; dirección observada +1 y posición del enemigo ≈3,26 sin traslación. Ataque finaliza y entra recuperación. En repetición, objetivo movido después de recuperación para provocar persecución: vx +2,75. La primera ejecución terminó a 9 s sin reanudación, pues el objetivo permaneció en alcance; se conserva como INCONCLUSIVE para ese criterio, no como fallo. |
| RangedEnemy, móvil | Primera ejecución INCONCLUSIVE: el burst de un proyectil no quedó visible entre muestras. En repetición se observaron aviso desde fijo 9,020 hasta 9,420 y tres posiciones relativas 1, 2 y −1 durante aviso, sin desplazamiento del enemigo; dirección +1. El primer desplazamiento posterior fue vx +1,75 a 9,460. La sonda revisada agrupa aviso o burst en el indicador `ataque`; **no acredita captura directa de la fase de proyectil único ni su final causal**. Objetivo móvil durante esa fase exacta: INCONCLUSIVE. |
| RangedEnemy_Triple, móvil | En ejecución inicial, burst activo fijo 47,300–49,300; objetivo a 1, 2 y −1 relativos, dirección registrada +1 y posición ≈1,17 constante. Reanudó vx +1,75 a 49,340. **PASS observación del burst y locomoción**; no se auditaron proyectiles ni daño. En el caso de objetivo inmóvil el primer intento terminó sin reanudación dentro de 9 s por mantenimiento de distancia; se preserva. |

Los desplazamientos son cambios controlados de posición, no simulación de un jugador completo. Los indicadores describen muestras, no garantizan seguimiento continuo ni orientación de cada proyectil. Escalas distintas de 1 y validación de daño del objetivo son NOT_RUN.

### Retorno y patrulla

La política original usa `DisengageDuration=0,6 s`; únicamente si el enemigo está fuera de su intervalo de patrulla se orienta hacia el centro. Dentro, usa su dirección de patrulla; después del temporizador vuelve a su política de patrulla. No existe contrato universal de llegada exacta al punto de aparición ni tolerancia de llegada al centro.

| Prefab | Centro / radio | Inicio disengage, memoria limpia | Primera patrulla con desplazamiento observado |
|---|---|---|---|
| BasicEnemy | 0 / 2,5 | x=2,40 | x=2,37; vx −1,5; estado Patrol |
| RangedEnemy | 0 / 2 | x=1,50 | x=1,86; vx −1,375; estado perceptivo None |
| RangedEnemy_Triple | 0,49 / 2 | x=1,80 | x=2,49; vx −1,0; estado perceptivo None |

Se provocó pérdida de visión con oclusor temporal, se observó memoria limpia y fase de disengage, y se confirmó movimiento posterior de patrulla en el intervalo correspondiente. **PASS para la política observada de retorno dentro del intervalo**, no para llegada al centro. En la primera ejecución Basic el marcador `PATRULLA_REANUDA` apareció con vx=0: es **INCONCLUSIVE**, porque `movedThisFixedStep` puede preceder al desplazamiento. La repetición exigió dx distinto de cero. Triple inicial no alcanzó el umbral artificial de 0,8 unidades antes de detenerse en distancia preferida; repetición con umbral 0,4 generó oclusión sin alterar política de producción. No se caracterizó retorno desde fuera del intervalo ni se infiere que el temporizador garantice llegar a él: NOT_RUN.

Políticas de combate, recuperación, objetivo y retorno **KEEP_IN_CONTROLLER**; Basic y Ranged **DISTINCT_CONTRACT**; equivalencia de primitiva horizontal sin alterar efectos ni estados **INCONCLUSIVE**. No se aprueba extracción. EA-01/02/03/09/13 y hallazgo visual Ranged siguen pendientes; Hurt visual fuera de alcance.

### Integridad y evidencias

Unity 6000.5.10f1 compiló sin errores; evidencias vinculan fuente y assembly cargado. Ambas ejecuciones notificaron limpieza y restauración completa de escenas; auditoría independiente posterior de activos e inactivos: Boot activa, tres raíces, cero objetos/colliders F45Final, proyectiles y persistentes; timeScale 1. La auditoría independiente no vuelve a comparar toda la lista de escenas. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; producción y módulos sin nuevos diffs. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 originales excluidos verificados.

- `Evidencias/EnemyAI/F45FinalInitial.evidence.txt`: `59DC87D10188043C8C1CEDF78267846CC06387ADADFF029B79D9674A7CF6325A`; fuente inicial `F45FinalInitial.validator.cs.txt`: `BD6F99027D49CCE865C079EEE47206C960FF48FAB18084C0060C5692E54637D3`.
- `Evidencias/EnemyAI/F45FinalRetest.evidence.txt`: `7EA706FCE54BDED18B07F5FD5506D183104E496F497AF02000E0EC02EED5D210`.
- `Evidencias/EnemyAI/F45FinalIndependent.evidence.txt`: `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928`.
- `Assets/Editor/F45Final.cs`: `09303DE34CA17C996B1F78DCBBEB403A682DCB019AE19A7B0C67A52F1EB8FDEE`.
- `Assets/Editor/F45FinalAudit.cs`: `23B5BD48217F507ED9F00D4E7427A36F09CCBBB17D280B1B88FD7B98CAAA51BC`.

## F4.5-B.1.6 — consolidación contractual definitiva del Grupo 1

**GO_LOCOMOTION_GROUP1_CONSOLIDATED_NO_EXTRACTION. Recomendación: NO_EXTRACTION_RECOMMENDED.** Se acepta `GO_LOCOMOTION_GROUP1_STATE_INTERACTIONS_CONDITIONAL_CLOSEOUT`, manteniendo el REVIEW histórico y sus INCONCLUSIVE. Esta decisión no autoriza implementación ni convierte una limitación en PASS.

### Cobertura consolidada y límites

- **B.1:** suelo continuo, borde, pared y trigger observados con desplazamiento físico en los tres prefabs; distancias y esperas preparadas en instancias temporales. No acredita integración del jugador.
- **B.1.1:** capas, filtros, objetivo/hijos y capacidades de cuatro entradas caracterizados parcialmente; en saturación no se conoce el conjunto devuelto ni se garantiza orden. Los montajes estáticos y repeticiones no son cobertura funcional independiente adicional.
- **B.1.2/B.1.2.1:** giro natural por pared/borde y reanudación; dirección de casts apoyada por geometría y lectura estática, **argumentos internos no capturados**. Cierre `GO_LOCOMOTION_GROUP1_TURN_CONDITIONAL_CLOSEOUT`; se conserva REVIEW. Ranged estándar tiene referencias visuales sin asignar: EA-14 P2 provisional / UNKNOWN_ORIGIN; Triple sí enlaza componentes.
- **B.1.3/B.1.3.1:** fuerzas y knockback con cuerpos originales; velocidad asignada, AddForce y knockback real son mecanismos distintos. El mínimo independiente de DamageableDummy es 0,01 aunque EnemyLocalClock acepte cero. Recuperación Ranged con objetivo se reanudó tras expiración y sin objetivo antes; coordinación y recuperación **KEEP_IN_CONTROLLER**. Cierre `GO_LOCOMOTION_GROUP1_EXTERNAL_FORCES_CONDITIONAL_CLOSEOUT`, REVIEW histórico conservado. Hurt visual fuera de alcance.
- **B.1.4/B.1.4.1:** geometrías ±20/±55 y ambos sentidos; contacto fino caja–polígono **INCONCLUSIVE**, calibración de cajas con desfase 0,02 de causa desconocida, distancia mínima API −0,373970 en montaje temporal. Ascenso adherido no demostrado; posible solapamiento dependiente del montaje, sin defecto de producción confirmado. Cierre `GO_LOCOMOTION_GROUP1_SLOPES_CONDITIONAL_CLOSEOUT`, REVIEW histórico conservado.
- **B.1.5/B.1.5.1:** adquisición, memoria, pérdida, retirada temporal y patrulla posterior; Basic completó ataque/recuperación y reanudó persecución tras alejar objetivo; Triple permaneció detenido durante ráfaga observada y reanudó tras cambios de posición. Retorno está regido por 0,6 s y límites, sin exigir centro exacto. Fase del proyectil único de Ranged estándar **INCONCLUSIVE**; ataque con objetivo móvil durante esa fase no demostrado. El cierre condicionado de estados no altera ese resultado.

Las limitaciones de filtros, saturación, contacto y casts impedirían afirmar equivalencia integral de una extracción que incluyera esas consultas; la configuración visual y el muestreo impiden asumir equivalencia de orientación y combate. No bloquean esta decisión de conservarlas. F4.4 mantiene ataques/ráfagas Ranged bajo alteración temporal y activación integrada de habilidades **NOT_RUN**. No se repiten pruebas para cerrar administrativamente operaciones que permanecerán en controladores.

### Matriz contractual definitiva

`B` = BasicEnemyAI; `R` = RangedEnemyAI (ambos prefabs). Prefijos B.1.x remiten a las secciones históricas y sus hashes, no a conteos nuevos. Los métodos y campos son de `Assets/Scripts/Gameplay/`.

| Controlador y método original | Responsabilidad; entradas → salidas y efectos/estado | Tiempo, dependencias, evidencia y límite | Clasificación |
|---|---|---|---|
| B `MoveHorizontally` 871; R 1538 | dirección y distancia → distancia limitada, `body.MovePosition` y `movedThisFixedStep`; cero permitido no mueve | FixedUpdate, distancia calculada con fijo local, collider/cast y rigidbody; B.1, F4.4-B.2.1/B.3; saturación y fuerzas externas limitan equivalencia integral | KEEP_IN_CONTROLLER |
| B `GetAllowedHorizontalDistance` 1448; R 1634 | dirección/distancia, `bodyCollider.Cast`, buffer, máscara, separación y objetivo → distancia; normal opuesta y filtros condicionan salida | mismo cuerpo textual, no prueba todos los filtros/escenas; B.1.1; objetivo/hijos, geometría y saturación parcial | INCONCLUSIVE |
| B/R `HasGroundAhead`, `IsWallAhead`, `CreateWorldFilter` | dirección, bounds, distancia, máscara y buffers → booleanos/filtro; ignoran collider raíz y triggers según código | consultas dentro de FixedUpdate; B.1/B.1.1/B.1.4; contacto y saturación parciales | KEEP_IN_CONTROLLER |
| B `ShouldTurnAround`, `FinishPatrolWait`; R `CanMove`, `StartPatrolWait` y `FinishPatrolWait` | dirección, límite, suelo/pared/espera → dirección, facing y estados de pausa | FixedUpdate/reloj local; B.1.2/B.1.2.1; argumentos internos no capturados | KEEP_IN_CONTROLLER |
| B `UpdateVisuals`; R `UpdateVisualPresentation` | facing y movimiento → flip y parámetros Animator cuando existan referencias | estados visuales y referencias difieren entre prefabs; EA-14, B.1.2.1; sincronía de frame limitada | DISTINCT_CONTRACT |
| B `UpdateMovement`/`UpdateState`; R `UpdatePatrol`, `GetMoveDirection` | percepción/memoria, distancia, facing y límites → patrulla, persecución, aproximación, retirada o reposo | FixedUpdate y reloj local; F4.4 y B.1.5; R tiene pausa/aceleración; Basic no implementa política de distancias Ranged | KEEP_IN_CONTROLLER |
| B `UpdateAttack`/`UpdateRecovery`; R `FixedUpdate`, `StartTelegraph`/`UpdateBurst` | objetivo, ataque, cooldown y recuperación → bloqueos, estado y movimiento posterior | distintas fuentes ya documentadas en F4.4; B.1.5.1; fase de proyectil único INCONCLUSIVE | KEEP_IN_CONTROLLER |
| B/R `HandleDamage`, `UpdateHitRecovery`; `DamageableDummy.TakeDamage`/knockback | daño/stagger, temporizador, objetivo y flags → interrupción, desplazamiento y recuperación | reloj local de controlador y mínimo propio DamageableDummy; B.1.3.1/B.1.5; escalas y objetivo no generalizados | KEEP_IN_CONTROLLER |
| B/R `ExitCombat`/`UpdateDisengage` | memoria, centro, radio, facing y temporizador → dirección y retorno temporal a patrulla | 0,6 s según reloj no escalado local; B.1.5.1 solo muestra dentro del radio; fuera del radio NOT_RUN | KEEP_IN_CONTROLLER |
| B/R `Perception`, `TargetMemory`, `EnemyLocalClock` | visión/última posición/reloj → datos consumidos por decisiones | responsabilidades ya separadas; memoria sin temporizadores; F4.4 y módulos consolidados | ALREADY_ABSTRACTED |
| `SpatialQueries` | envoltorios compartidos de consultas espaciales existentes | no cubre automáticamente política de cast propia B/R; no duplicar ni sustituir por nombre | ALREADY_ABSTRACTED |

### Candidatos restantes y decisión

1. **Desplazamiento horizontal:** los cuerpos de `MoveHorizontally` son textualmente iguales y el cálculo de dirección × distancia es aritmética elemental. La llamada incluye `MovePosition`, cast y flag por paso; trasladarla exigiría pasar rigidbody, distancia permitida, estado y orden. Beneficio de deduplicación pequeño; coste de API, acoplamiento y regresión física mayor. **KEEP_IN_CONTROLLER**, no se propone wrapper de una multiplicación.
2. **Dirección:** `Mathf.Sign`, facing y elección de sentido aparecen en políticas diferentes; Ranged se retira/mantiene distancia y Basic persigue. Coincidencia sintáctica no demuestra misma decisión; una función de signo añadiría indirección sin reducir política. **KEEP_IN_CONTROLLER**.
3. **Giro/orientación:** diferencias de espera, efectos Animator y referencias del Ranged estándar; sin captura directa de casts. Beneficio insuficiente y riesgo de cambiar comportamiento visual. **DISTINCT_CONTRACT / KEEP_IN_CONTROLLER**.
4. **Casts y suelo:** bloques B/R textualmente iguales, pero encapsulan collider, máscara, buffer de cuatro, objetivo/hijos, separación y orden. La equivalencia de todos los contextos es **INCONCLUSIVE**; una extracción útil debe conservar todos esos parámetros y semánticas. El ahorro no justifica complejidad ni pruebas adicionales ahora; decisiones geométricas **KEEP_IN_CONTROLLER**. `SpatialQueries` ya cubre primitivas de consulta en otros consumidores, sin acreditar equivalencia de estas políticas. Perception, TargetMemory y EnemyLocalClock resuelven otras responsabilidades y no son módulos de locomoción.

No se identifica un candidato con beneficio arquitectónico suficiente para B o C. La duplicación textual se reconoce sin afirmar equivalencia universal. No se solicita una batería adicional para forzar extracción; si aparece una necesidad técnica nueva, reevaluar contractualmente el candidato concreto.

### Preparación reducida de B.2 — no iniciada

1. Comparar estáticamente `BasicEnemyMeleeAI.GetAllowedHorizontalDistance`/`HasGroundAhead`/`MoveHorizontally` (512–565) con `ForestAssassinAI` (447–476), llamadas y estados. Consumidores: `Melee/BasicEnemy_Melee.prefab` (Deku), `Melee/BasicEnemy_Melee_Champes.prefab`, `Melee/BasicEnemy_Plant.prefab`, `Melee/BasicEnemy_ForestAssassin.prefab`. Verificar overrides pertinentes sin suponer equivalencia.
2. Priorizar máscaras y triggers, exclusión de hijos/objetivo, capacidad de buffer, separación/normal y `allowed > 0` frente a `> Mathf.Epsilon`. Melee usa `Physics2D.RaycastNonAlloc` y máscara propia; Assassin usa `SpatialQueries.Raycast`/filtro y `IsSolidWorldCollider`. Decisiones Update, desplazamiento FixedUpdate con fijo local, daño, estados, Animator y blink quedan en sus controladores.
3. Reutilizar F4.1/F4.2 y F4.4 temporal/espacial; preservar Assassin PARTIAL histórico, cierre condicionado e incertidumbre Recovery/EA-03, incluidas entradas por reflexión. Si el análisis estático concluye que no hay beneficio, recomendar KEEP_AS_IS sin pruebas nuevas. Solo ante un candidato concreto con beneficio demostrado diseñar pruebas diferenciales mínimas por cada prefab afectado y cada diferencia contractual que cambie la decisión; definir tolerancias ligadas a paso, separación y precisión antes de ejecutarlas. No repetir la batería Grupo 1 ni resolver EA-02/09/13.

### Trazabilidad e integridad

Los 39 archivos locales `Evidencias/EnemyAI/F45*` existentes fueron hasheados y cada nombre y SHA256 coincide en una misma línea de este informe con su registro histórico. Las evidencias de B.1–B.1.5.1 y fuentes/repeticiones mantienen sus hashes en las secciones precedentes; esta comprobación no valida por sí sola la semántica ni añade ejecuciones. Las 11 evidencias originales F4.4 excluidas coinciden con `ENEMY_AI_F4_4_COMMIT_MANIFEST.md`. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; diferencias rastreadas respecto a HEAD limitadas a documentación preexistente y Prologue excluida. No se modificaron producción, módulos consolidados, prefabs, Animator, clips ni escenas. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. No se ejecutó Unity ni pruebas.

## F4.5-B.2 — evaluación selectiva del Grupo 2

**GO_LOCOMOTION_GROUP2_CONSOLIDATED_NO_EXTRACTION. Recomendación: NO_EXTRACTION_RECOMMENDED.** La puerta de decisión se resuelve por análisis estático y evidencias existentes: ningún candidato aporta beneficio suficiente frente a parámetros, acoplamiento y riesgo. No se ejecutó Unity, no se crearon validadores ni se solicitan pruebas adicionales para una extracción que no se recomienda. No se modifica la decisión `GO_LOCOMOTION_GROUP1_CONSOLIDATED_NO_EXTRACTION`.

### Inventario de prefabs y evidencia reutilizada

Rutas bajo `Assets/Prefabs/Enemies/Melee/`; velocidades en unidades/s. Los tres prefabs Melee usan `BasicEnemyMeleeAI`, y Assassin usa `ForestAssassinAI`. Los valores comparados son serializados, no garantía de igualdad de todos los overrides o comportamientos:

| Prefab | Patrulla / radio / persecución / retorno | Ejemplos de diferencias |
|---|---|---|
| `BasicEnemy_Melee.prefab` (Deku) | 1,5 / 2,5 / 3,5 / 1,5 | alcance ataque 1,1; windup 0,25; activo 0,0833; duración 0,4167 |
| `BasicEnemy_Melee_Champes.prefab` | 1,5 / 2,5 / 3,5 / 1,5 | alcance 1,15; windup 0,3333; activo 0,0833; duración 0,5 |
| `BasicEnemy_Plant.prefab` | 1,5 / 2,5 / 3,5 / 1,5 | alcance 1,1; windup 0,25; activo 0,3333; duración 0,6667; Idle2/ataque circular especializados |
| `BasicEnemy_ForestAssassin.prefab` | 1,5 / 3 / 9 / N/A como estado `Return` Melee | alcance 1,15; windup 0,15; activo 0,35; duración 0,6; blink propio |

Melee registra `edgeLookAhead=0,12`, `groundCheckDistance=0,2`; Assassin 0,12 y 0,3. Los cuerpos son cinemáticos de gravedad 0 en el inventario previo. Las variantes comparten controlador, pero no se infiere igualdad de colliders, hitboxes, animaciones, políticas de ataque ni resto de campos solo por compartir velocidades.

`VALIDACION_ENEMY_AI.md` y `ESTABILIZACION_ENEMY_AI.md` registran validadores especializados de Champes y Plant, daño Deku 30→29, y cobertura Assassin de patrulla/persecución/blink/ataque y daño; algunas secciones antiguas describen pruebas propuestas y NOT_RUN, que no se convierten en ejecuciones. La prueba aislada `Evidencias/EnemyAI/F43DAssassinPatrol.evidence.txt` observó patrulla y desplazamiento 0,090 en 1,483 s, sin daño; no demuestra límites, colisiones o movimiento temporal completo. `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md` registra Recovery Melee por reflexión (1,501 s locales tras restauración; 0 congelado) y Animator 0,5/0/1; no equivale a entrada natural completa ni a activación integrada de habilidad. Assassin conserva `PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION`, `GO_F4_4_B_CONDITIONAL_CLOSEOUT`, Recovery causal exacto INCONCLUSIVE y ataques preparados por reflexión. `ENEMY_AI_F4_CHARACTERIZATION.md` y el informe de SpatialQueries conservan saturación y limitaciones de colocación: pruebas de geometría artificial no demuestran teletransporte inseguro en juego. Ningún resultado se suma nuevamente por repetición o se extiende a los cuatro prefabs.

### Matriz contractual dirigida

Rutas de métodos en `Assets/Scripts/Gameplay/`. `M` = BasicEnemyMeleeAI, `A` = ForestAssassinAI. Actualización de decisiones en Update, avance horizontal en FixedUpdate con `localClock.fixedDeltaTime`; estados y duraciones usan `localClock.unscaledTime` cuando indica el código.

| Controlador / método | Entradas → salida, estado y efectos | Dependencias y diferencias | Clasificación |
|---|---|---|---|
| M `UpdatePatrolMovement` 432; A 420 | facing, centro/radio y `IsBlocked` → giro o desplazamiento con `MoveHorizontally`; altera facing | M registra `blockedSince` cuando ambos lados están bloqueados; A retorna; timers de Idle/Patrol en Update | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| M `MoveTowardTarget` 457; A 434 | posición del objetivo y velocidad → dirección, `SetFacing`, cast y desplazamiento | M usa `abandonIfBlocked`, `blockedSince` y `blockedReturnDelay` para entrar en Return; A no hace ese retorno | KEEP_IN_CONTROLLER |
| M `MoveTowardPatrolCenter` y `UpdateReturnDecision`; A `UpdateChaseDecision` | M calcula centro, retorna y entra Idle a ≤0,05; ante bloqueo prolongado puede redefinir centro; A decide persecución/blink y no tiene ese estado Return | Update/FixedUpdate, estado, tiempo y geometría diferentes | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| M `MoveHorizontally` 559; A 447 | dirección entera y distancia → cast y `body.MovePosition` | M exige `allowed > 0`; A `allowed > Mathf.Epsilon`; no escribe velocidad, usa fijo local suministrado; rigidbody/colisión propios | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| M/A `GetAllowedHorizontalDistance` 512/453 | dirección/distancia, collider, filtro, buffer y jerarquías → distancia mínima tras normal opuesta y descuento 0,01 | M `obstacleMask`, buffer 12, excluye hijos propios/objetivo; A `worldLayerMask`/filtro, buffer 16, además compara collider raíz; orden/capacidad/escenas no equivalen por semejanza textual | INCONCLUSIVE para equivalencia general; KEEP_IN_CONTROLLER para política |
| M/A `HasGroundAhead` 539/470 e `IsBlocked` 506/442 | bounds + dirección → detección de suelo y bloqueo junto a cast de pared | M `RaycastNonAlloc`, descarta triggers e hijos tras consulta y usa `obstacleMask`; A `SpatialQueries.Raycast` con filtro y `IsSolidWorldCollider`; buffers 12/16 y tratamiento de hits distintos | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| M/A `SetFacing` 698/618 | signo → facing, flip condicional y posición local de hitbox | depende de orientación visual serializada y offset del arma; efectos laterales de hitbox y variantes importan | KEEP_IN_CONTROLLER |
| M/A `FixedUpdate`, `UpdateAttack`/`UpdateRecovery`, `HandleDamage` | estado Attack/Recovery/Hurt/muerte, daño y knockback → detención/interrupción y posterior decisión | A además bloquea explícitamente movimiento durante pull y tiene Blink; M solo avanza en Patrol/Chase/Return; eventos y fallback propios; `DamageableDummy` maneja knockback | KEEP_IN_CONTROLLER |
| A `TryFindBlinkDestination`, `TryFindGroundedPlacement`, `UpdateBlink` | posición/facing/consultas y soporte → destino, selección o rechazo; blink coloca `body.position` y limpia velocidad | `SpatialQueries`, buffers 16, ocupación/apoyo; EA-09; no equivale a desplazamiento horizontal ni debe cambiar política | KEEP_IN_CONTROLLER |
| M/A `SetTimePulseScale`, `localClock`, Animator | escala → reloj, animator.speed y escala delegada a daño | EnemyLocalClock admite 0; DamageableDummy mínimo 0,01. Melee muerte usa `WaitForSeconds`; Assassin `WaitForSecondsRealtime` | ALREADY_ABSTRACTED para reloj; coordinación KEEP_IN_CONTROLLER |
| `SpatialQueries` / `Perception` / `TargetMemory` | consultas espaciales / percepción / memoria ya abstraídas en sus consumidores actuales | Assassin usa SpatialQueries para suelo y colocación; M y A no consumen directamente Perception ni TargetMemory en estos controladores. TargetMemory no tiene temporizadores. No forzar adopción para declarar equivalencia | ALREADY_ABSTRACTED donde corresponda |

### Decisión de candidatos

- **Distancia horizontal limitada:** hay duplicación real de bucle, normal y descuento, pero no equivalencia de máscara, filtro, jerarquía, buffer ni saturación. Una extracción exigiría pasar collider, filtro, buffer y política de exclusión y preservar orden/límites; duplicación eliminada pequeña frente a parámetros, pruebas y mantenimiento. Riesgo de bloquear objetivo/suelo o cambiar selección bajo saturación: **INCONCLUSIVE / KEEP_IN_CONTROLLER**.
- **Desplazamiento horizontal:** fórmula `MovePosition` similar; condición de cero/epsilon y decisión previa diferentes. Extraer la multiplicación o un wrapper con estado físico introduce indirección y coste sin simplificación demostrada: **DISTINCT_CONTRACT / KEEP_IN_CONTROLLER**.
- **Suelo y obstáculo:** consulta de sobrecarga y filtro diferentes; SpatialQueries ya cubre la primitiva usada por Assassin. Uniformar implicaría cambiar tratamiento de triggers, buffer o colisionadores aceptados: **DISTINCT_CONTRACT / KEEP_IN_CONTROLLER**.
- **Orientación:** ambos mueven offset de hitbox y actualizan flip, pero dependen de referencias y offsets serializados; compartir dos asignaciones exige parámetros y conserva los efectos de estado. Beneficio insuficiente: **KEEP_IN_CONTROLLER**, equivalencia completa INCONCLUSIVE.
- **Tiempo y blink:** EnemyLocalClock y SpatialQueries son abstracciones existentes; ni TargetMemory ni Perception sustituyen política táctica/teletransporte de estos controladores. **ALREADY_ABSTRACTED** donde se usan; blink, daño, recuperación y estados **KEEP_IN_CONTROLLER**.

La comparación transversal con Basic/Ranged añade similitud superficial de cast y `MovePosition`, pero suma diferencias de buffers, separación de objetivo y `movedThisFixedStep`; no aporta beneficio nuevo que reabra Grupo 1. No se propone SELECTIVE_PRIMITIVES ni módulo común. El coste estimado es cualitativo: implementar, revisar y mantener una API parametrizada y su validación por cuatro prefabs supera el pequeño bloque deduplicado; no se ha medido esfuerzo ni rendimiento.

### Limitaciones y propuesta para F4.5-B.3 — no iniciada

Persisten compatibilidad temporal/magnética integrada sin caracterizar universalmente (EA-01), EA-02, saturación (EA-09/EA-13), dependencia de eventos e incertidumbre Recovery Assassin (EA-03), EA-14 visual Ranged y contacto fino/solapamiento de pendientes del Grupo 1. No se corrigen ni reclasifican. La ausencia de pruebas de cada combinación de capas/pendientes no bloquea la decisión de conservar las políticas. F4.5-B.3 puede revisar **estáticamente** los controladores aún no consolidados y el valor real de composición caso por caso, preservando vuelo, superficies, BackJump y teletransporte; definir alcance exacto y riesgos antes de pruebas. No se inicia B.3 ni se presupone que deba existir una extracción. Si en el futuro surge un consumidor o necesidad concreta que cambie el balance, solicitar autorización independiente para una comparación mínima de su contrato.

### Trazabilidad e integridad

Evidencias especializadas reutilizadas, SHA256 calculado en esta intervención:

- `Evidencias/EnemyAI/F43DAssassinPatrol.evidence.txt`: `0CE5A5166A71C5186015A24A0F974D6E4DD956E4F85E81894A4E900064783096`.
- `Evidencias/EnemyAI/F43AssassinSpatialCombat.evidence.txt`: `9E52EB041CB504853ED9F98852E9007C44F30AE49222F42A4FB8D23FAB77400C`.
- `Evidencias/EnemyAI/F43AssassinSpatialSaturation.evidence.txt`: `6AC5292C81C07E7EBC84EE4004208D100D6D5D300F8B522156EF0CD0F2EC305C`.
- `Evidencias/EnemyAI/F4EnemyLocalClockPending.evidence.txt`: `3DB0F383A2B6A5F0003E234EC6574CBC0AFA4C2651D0D7D7B4C887D8AA147186`.
- `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt`: `C90964C20E7174D2A6ADFBCC15B51A8697B2A93681705903E351F4B1207B13EB`.

Los 39 archivos locales `Evidencias/EnemyAI/F45*` coinciden con nombre y SHA256 en sus registros históricos; 11 originales excluidos coinciden con manifiesto F4.4. Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; producción y módulos rastreados sin nuevos diffs frente al inicio. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Diferencias preexistentes de documentación y escena excluida se preservan; no se ejecutó Unity ni pruebas.

## F4.5-B.3 — decisión arquitectónica definitiva de Locomotion

**GO_F4_5_LOCOMOTION_NO_EXTRACTION_APPROVED / F4.5_LOCOMOTION_NO_EXTRACTION_APPROVED.** Se formaliza `NO_EXTRACTION_RECOMMENDED`, preservando `GO_LOCOMOTION_GROUP1_CONSOLIDATED_NO_EXTRACTION` y `GO_LOCOMOTION_GROUP2_CONSOLIDATED_NO_EXTRACTION`. El cierre es arquitectónico y documental; no demuestra equivalencia universal ni autoriza modificar producción.

### Alcance global: nueve controladores, 14 prefabs

| Cobertura | Controladores y prefabs | Decisión y límite |
|---|---|---|
| Grupo 1, caracterización funcional dirigida F4.5-B.1 | BasicEnemyAI: BasicEnemy; RangedEnemyAI: RangedEnemy y RangedEnemy_Triple (3 prefabs) | Mediciones por escenario y cierres condicionados en B.1–B.1.6; mantener políticas, coordinación y consultas en sus controladores. |
| Grupo 2, evaluación selectiva estática F4.5-B.2 con evidencias anteriores | BasicEnemyMeleeAI: Deku, Champes, Plant; ForestAssassinAI: Forest Assassin (4 prefabs) | No hubo nuevas pruebas funcionales en B.2; evidencia previa con límites y preparación por reflexión cuando corresponde. Mantener locomoción y blink en cada controlador. |
| Inventario estático y evidencia histórica | BugCrawlerAI: BugCrawler; FlyingEnemyAI: FlyingEnemy, FlyingEnemy02 y FlyingEnemy03 (4 prefabs) | Adhesión, tangentes y rotación de Crawler; vuelo vectorial y retorno/snap de Flying: contratos específicos, no equivalencia de locomoción terrestre demostrada. |
| Inventario estático y evidencia histórica | ForestArcherAI: BasicEnemy_ForestArcher; BlinkMeleeAI: BlinkMelee (2 prefabs) | BackJump balístico y seguridad geométrica; selección y ejecución de blink respectivamente son políticas propias. SpatialQueries ya encapsula consultas aplicables sin reemplazar selección. EA-02/09 intactas. |
| Inventario estático | BurstTurretAI: BurstTurret (1 prefab) | Locomoción N/A; controlador estacionario KEEP_AS_IS. |

No se afirma que los 14 prefabs recibieran nuevas pruebas funcionales en F4.5. La cobertura de cada ensayo histórico, sus variantes, timeouts, FAIL si los hubiera, INCONCLUSIVE, NOT_RUN y N/A permanece en las secciones previas y fuentes originales. No se duplica cobertura por repetición. No se identifica otro candidato cuya exclusión de una extracción en esta fase carezca de justificación: vuelo, adherencia, BackJump, blink y torreta responden a contratos específicos o N/A; una necesidad futura distinta requiere decisión independiente, no reabrir pruebas automáticamente.

### Justificación y contratos preservados

Los grupos 1 y 2 presentan duplicación textual parcial de `MovePosition`, cálculos de dirección y casts, no un contrato transversal completo. Difieren máscaras, tipo de consulta, buffers y saturación, exclusiones de collider propio/jerarquías/objetivo, separación y umbrales de cero/epsilon. También difieren estado, reloj, recuperación, giro y orientación, movimiento de hitbox, distancia táctica y orden de bloqueo. Parametrizar filtros, buffers, rigidbody, estado y efectos agregaría acoplamiento e indirección; su coste de implementación y mantenimiento, junto con el riesgo de regresión física, supera la pequeña deduplicación demostrada. No se recomienda Locomotion.cs, EnemyLocomotion, clase base universal, adaptador físico redundante ni otra abstracción de estados/recuperación.

Se conservan las políticas en sus controladores y los módulos `TargetMemory`, `Perception`, `SpatialQueries` y `EnemyLocalClock` con sus contratos originales. `TargetMemory` no contiene temporizadores; el reloj local admite 0, mientras DamageableDummy y proyectil preservan mínimos independientes 0,01. No se cambia la semántica temporal o magnética.

Limitaciones aceptadas sin convertirlas en PASS ni defectos confirmados: filtros y saturación parcialmente cubiertos; argumentos internos de casts durante giros no capturados directamente; referencias visuales Ranged estándar EA-14 P2 provisional / UNKNOWN_ORIGIN; contacto fino caja–polígono INCONCLUSIVE; desfase de calibración 0,02 de causa desconocida; solapamiento reportado −0,373970 en montaje temporal, ascenso adherido no demostrado; fase del proyectil único de Ranged estándar INCONCLUSIVE; Hurt visual fuera de alcance. Se conservan cierres condicionados de giro, fuerzas, pendientes, estados y Assassin, y EA-01/02/03/09/13 y demás incidencias. No se han demostrado efectos de todas las habilidades integradas ni de todas las geometrías de juego.

### Roadmap y preparación proporcional de F4.5-E

| Etapa | Estado |
|---|---|
| F4.5-A | CLOSED |
| F4.5-B.1 | CLOSED_WITH_ACCEPTED_LIMITATIONS |
| F4.5-B.2 | CLOSED_NO_EXTRACTION |
| F4.5-B.3 | ARCHITECTURE_DECISION_APPROVED |
| F4.5-C | N/A_NO_EXTRACTION |
| F4.5-D | N/A_NO_INTEGRATION |
| F4.5-E | PENDING_CONSOLIDATION |
| F4.5-F | PENDING_COMMIT_AND_SYNC |

C y D son N/A, no PASS ni implementaciones ejecutadas. **F4.5-E no se inicia en esta intervención.** Propuesta: comparar HEAD e índice y todos los cambios de producción, prefabs, Animator, clips, escenas y módulos; verificar hashes y trazabilidad de originales y derivadas; inventariar explícitamente validadores y `.meta`, documentos y evidencias; revisar rutas personales, secretos, archivos temporales y whitespace también en no rastreados; preparar manifiesto INCLUDE / EXCLUDE / REVIEW y mantener Prologue y originales protegidos EXCLUDE. Inspeccionar que los validadores Editor con activación por archivo de solicitud no produzcan efectos inesperados al cargar y comprobar la correspondencia fuente/assembly y última compilación registrada. Si hay cambios posteriores a la última compilación o una discrepancia real, valorar una compilación o prueba dirigida de esa infraestructura; sin esa condición no hay justificación para repetir regresión funcional completa. La evidencia existente no convierte ese examen futuro en ya realizado.

### Integridad

Al inicio y cierre: rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío; diferencias rastreadas respecto a HEAD limitadas a documentos preexistentes y Prologue excluida. Producción y módulos rastreados, prefabs, Animator, clips y demás escenas sin nuevos diffs; archivos no rastreados previos de validadores/evidencias no se clasifican aún para commit. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Las 39 evidencias F4.5 coinciden con nombre y SHA256 en los registros históricos de este informe y las 11 originales excluidas con el manifiesto F4.4. No se ejecutó Unity ni pruebas, ni se preparó el índice.

## F4.5-E — consolidación y manifiesto

**REVIEW_F4_5_LOCOMOTION_COMMIT_MANIFEST.** Se mantiene `F4.5_LOCOMOTION_NO_EXTRACTION_APPROVED`, los cierres condicionados y resultados históricos; F4.5-C/D continúan N/A, no PASS. Se auditaron 22 validadores Editor y 22 `.meta`, 39 evidencias F4.5 y 11 originales F4.4 excluidos. Los validadores finales tienen hashes registrados, `.meta` y tiempos de modificación anteriores al assembly Editor disponible; los registros históricos documentan compilaciones y limpieza, con las limitaciones de cada ejecución. La comprobación de fecha no es por sí sola prueba criptográfica del assembly ni sustituye las trazas de compilación/ejecución. No se detectó una modificación posterior que justifique nueva compilación o regresión funcional; no se ejecutó Unity.

La evidencia original `Evidencias/EnemyAI/F45B1Initial.evidence.txt` contiene una ruta personal absoluta y no existe derivada portable identificada: **REVIEW**, no se incluye automáticamente. `F45B11Slope.evidence.txt` también contiene ruta personal y queda EXCLUDE; la derivada `.normalized.evidence.txt` existente coincide con la sustitución exclusiva del prefijo de repositorio, y conserva contenido técnico. No se alteró ningún original. Se propone, para decisión independiente, copia derivada portable de F45B1Initial con comparación y hashes, o decisión explícita de exclusión; no se creó durante F4.5-E.

El detalle de rutas, estados, SHA256, revisión de seguridad y whitespace y clasificaciones se registra en `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md`. El mensaje propuesto es `test: characterize enemy locomotion and document no-extraction decision`. No se preparó el índice ni se autoriza commit con REVIEW pendiente. EA-01/02/03/09/13/14 y limitaciones geométricas y temporales se preservan.

La auditoría de correspondencia encontró ocho fuentes de auditoría independiente cuyo SHA256 está registrado en este informe pero no incrustado en sus salidas: `F45B11Audit`, `F45BlockAudit`, `F45CombatAudit`, `F45ContactAudit`, `F45FinalAudit`, `F45ForceAudit`, `F45SlopeAudit` y `F45TurnAudit`. Su asociación con la ejecución se apoya en documentación, activación y tiempos; no constituye prueba criptográfica directa del assembly ejecutado. Se conserva como limitación de trazabilidad y no se reetiqueta como fallo ni justifica repetir automáticamente las pruebas.

## F4.5-E.1 — resolución de privacidad y aceptación de trazabilidad

`Evidencias/EnemyAI/F45B1Initial.evidence.txt` permanece íntegra y EXCLUDE, SHA256 `AA8472D53490EBD51686418D18249927AA3B6AAAFF331CB575D0E1B0835FEFF8`. Su copia derivada portable `Evidencias/EnemyAI/F45B1Initial.normalized.evidence.txt` es INCLUDE, SHA256 `47B67444DBD2AF1A1F79CE1610B8611B4AEDCB8CD7F2C15A7992FC17B9037A3E`; no es el registro original. Se sustituyó exclusivamente una aparición del prefijo de ruta del repositorio por `./`, preservando bytes restantes, BOM, codificación, estructura y finales de línea. La comparación reversible en memoria reconstruyó exactamente los bytes originales y su SHA256 `AA8472D53490EBD51686418D18249927AA3B6AAAFF331CB575D0E1B0835FEFF8`. El original de F45B11Slope y su derivada anterior mantienen su clasificación y hashes.

Se acepta arquitectónicamente la limitación histórica de las ocho salidas de auditoría que no incorporan el hash de su fuente. La relación documental y temporal no se convierte en PASS criptográfico, no se inventan hashes de assembly anteriores y no se atribuyen hashes actuales a ejecuciones pasadas. Se conservan resultados, cierres condicionados e incidencias. Recuento final: 88 INCLUDE, 14 EXCLUDE, 0 REVIEW; ver `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md`. No se ejecutó Unity ni se preparó el índice.
