# Enemy AI 2.0 — F4.6-A: auditoría arquitectónica de Combat

**GO_COMBAT_ARCHITECTURE_NO_EXTRACTION_RECOMMENDED — NO_EXTRACTION_RECOMMENDED.** Auditoría estática sobre `a3c5adff8d1be5d179d9c6a947452ca38b7ca14f`. Daño recibido, hitboxes, proyectiles y relays ya disponen de componentes específicos; las políticas de inicio, alcance, fase, interrupción y recuperación conservan diferencias de estado, física, animación y tiempo. No se recomienda `Combat.cs`, clase base universal, pooling ni nueva extracción. No es una certificación funcional nueva ni autorización de producción.

## Inventario: nueve controladores y 14 prefabs

Rutas bajo `Assets/Prefabs/Enemies/`. Valores son ejemplos serializados o, cuando no hay override, valores por defecto del controlador; no equivalen a inventario completo de overrides.

| Controlador / prefabs | Contrato ofensivo y diferencias |
|---|---|
| BasicEnemyAI — `Melee/BasicEnemy.prefab` | Ataque propio con aviso 0,3 s, activo 0,12 s, alcance 1,25 y cooldown 1; además `EnemyContactDamage`. |
| BasicEnemyMeleeAI — `Melee/BasicEnemy_Melee.prefab` (Deku), `Melee/BasicEnemy_Melee_Champes.prefab`, `Melee/BasicEnemy_Plant.prefab` | Hitbox armada por relay y eventos, con respaldo temporal y estados propios. Rangos 1,1/1,15/1,1; windup 0,25/0,3333/0,25; duración activa 0,0833/0,0833/0,3333. Plant tiene Idle2/ataque circular; no se presume misma ventana visual. |
| ForestAssassinAI — `Melee/BasicEnemy_ForestAssassin.prefab` | Blink y hitbox por evento; windup 0,15, activo 0,35, duración 0,6 y cooldown 0,8. Apertura depende del evento; EA-03. |
| BlinkMeleeAI — `Melee/BlinkMelee.prefab` | Telegraph y consulta de área propios, alcance 1,1, activo 0,1 y cooldown 0,8; blink y daño por contacto separados. |
| BugCrawlerAI — `Melee/BugCrawler.prefab` | Sin secuencia ofensiva propia identificada; contacto mediante `EnemyContactDamage`, respuesta y respawn propios. |
| FlyingEnemyAI — `Flying/FlyingEnemy.prefab`, `Flying/FlyingEnemy02.prefab`, `Flying/FlyingEnemy03.prefab` | Persecución/vuelo y contacto; sin secuencia de proyectil o hitbox propia identificada. Variantes no se presumen idénticas en todos los campos. |
| RangedEnemyAI — `Ranged/RangedEnemy.prefab`, `Ranged/RangedEnemy_Triple.prefab` | Aviso 0,4; estándar usa un proyectil por defecto y cooldown 1,5; Triple serializa tres, intervalo 0,8 y sincronización de animación. Ambos tienen contacto; sus configuraciones visuales difieren (EA-14). |
| ForestArcherAI — `Ranged/BasicEnemy_ForestArcher.prefab` | Ataque dirigido por evento de disparo, rango mínimo 4, máximo 20 y cooldown 0,15; salto defensivo propio. No asimilar fuentes de tiempo o capacidades al Ranged. |
| BurstTurretAI — `Ranged/BurstTurret.prefab` | Torreta estacionaria con despliegue, ráfaga de tres, intervalo 0,18 y cooldown 2; sin locomoción ni respuesta defensiva del controlador identificada. |

## Componentes y contratos existentes

| Componente / API | Estado, consumidores y efectos | Tiempo/configuración y clasificación |
|---|---|---|
| `DamageableDummy.TakeDamage`, `Damaged`, `Died`, `Defeated`, `RestoreFullHealth` | Salud, stagger, knockback, pull y flash; notifica controladores, recompensa y puede desactivar al morir. `TryBeginMagneticPull` depende de colliders/estado; políticas de Hurt/interrupción permanecen en consumidor. | Stagger sobre `Time.time` ajustado a escala; desplazamiento en FixedUpdate por escala propia mínima 0,01; flash global no escalado. Salud, distancias, duración, desactivación y recompensa serializadas. **ALREADY_ABSTRACTED**. |
| `MeleeWeaponHitbox.Arm/Disarm`, `TryDamage` | BoxCollider trigger, daño/dirección, `HashSet<PlayerHealth>` por armado; `OnTriggerEnter2D/Stay2D` obtiene `PlayerHealth` padre y llama `TryTakeDamage`. Evita intentos duplicados por objetivo y ventana; no asegura aceptación de daño. Melee/Assassin deciden cuándo armar/desarmar. | Sin reloj propio; Animator/eventos y respaldo del dueño gobiernan ventana. `hitboxCollider` serializado. **ALREADY_ABSTRACTED**. |
| `EnemyProjectile.Initialize(float/Vector2)`, `SetTimePulseScale`, `OnTriggerEnter2D` | Instancia, dirección y vida; movimiento `MovePosition`; filtra triggers/otros DamageableDummy, daña `PlayerHealth`, deshabilita collider y reproduce impacto cuando procede, o destruye. Usado por Ranged, Archer y Turret. | FixedUpdate global × escala propia mínima 0,01; velocidad, daño, vida, Animator/collider y duración de impacto serializados. **ALREADY_ABSTRACTED**; creación/EA-05 se mantiene. |
| `EnemyContactDamage.OnCollisionStay2D` | Collider y DamageableDummy requeridos; si no está muerto, busca `PlayerHealth` en padre y llama `TakeDamage` con signo horizontal. Sin cooldown interno: frecuencia de llamadas de colisión, no daño garantizado. Basic, Ranged, Blink, Crawler y Flying según prefabs. | Física global; daño serializado; invulnerabilidad del jugador decide aceptación. **ALREADY_ABSTRACTED**. |
| `PlayerHealth.TakeDamage/TryTakeDamage` | Salud, intentos, inmunidad, mitigación, knockback, bloqueo de control, `Damaged/Died`; protege por `invulnerableUntil`, no se debe confundir con deduplicación del atacante. | `Time.time` global; invulnerabilidad por defecto 0,75 s y knockback configurables. **ALREADY_ABSTRACTED**. |
| `EnemyLocalClock`, `ITimePulseTarget`, `IMagneticPullTarget`, `IDamageable` | El reloj entrega `time`, `unscaledTime` y fijo locales; interfaces describen daño y capacidades, no suponen que todos los controladores las implementen. | El reloj admite 0; no armonizar mínimos de daño/proyectil. Archer y torreta conservan fuentes globales y capacidades originales. **ALREADY_ABSTRACTED**. |
| `BasicEnemyMeleeAnimationRelay`, `ForestAssassinAnimationRelay`, `ForestArcherAnimationRelay` | Reenvían callbacks al owner serializado; no poseen política de daño ni garantía de ejecución. Melee abre/cierra/completa; Assassin abre/cierra/completa; Archer dispara. | Temporización de Animator/clip y velocidad del dueño; EA-03/EA-08. **ALREADY_ABSTRACTED**, no equivalencia de eventos. |

Fuentes: `Assets/Scripts/Gameplay/DamageableDummy.cs`, `MeleeWeaponHitbox.cs`, `EnemyProjectile.cs`, `EnemyContactDamage.cs`, `PlayerHealth.cs`, `IDamageable.cs` y los tres relays. La ausencia de una política en una clase no demuestra ausencia de componentes adicionales en todas las escenas.

## Matriz contractual por responsabilidad

Las referencias son métodos de `Assets/Scripts/Gameplay/`. I/O describe observables relevantes, no garantiza ejecución de todas las ramas. `Time` en Basic/Blink/Ranged es su alias de `EnemyLocalClock`; no confundirlo con `UnityEngine.Time` global.

| Dueño y método | Entradas → salida/estado y efectos | Tiempo, dependencias, evidencia y límite | Clasificación |
|---|---|---|---|
| Basic `UpdateAttack`, `StartTelegraph`, `BeginActiveAttack`, `FinishAttack`, `UpdateRecovery` (898–980) | estado Stop/visión/rango → telegraph, dirección bloqueada, ventana, recuperación y próximo ataque; `IsTargetClearlyOutOfRange` cancela aviso | `Time.time` local; `F45FinalInitial.evidence.txt` observa secuencia natural con objetivo de prueba; no valida daño integrado | KEEP_IN_CONTROLLER |
| Basic `HitPlayerInRange`, `GetAttackCenter/Size` (1380–1413) | `OverlapBoxAll` en `playerLayerMask`, collider del objetivo y `hitPlayerThisAttack` → `PlayerHealth.TakeDamage`; marca intento tras llamar, sin comprobar aceptación | ventana local; consulta asigna array; contacto separado. No confundir con deduplicación de `MeleeWeaponHitbox` | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Blink `UpdateAttack`, `HitPlayerInRange`, `CancelAttack` (696–804) | estado Combat/rango → telegraph, ventana y cooldown; `SpatialQueries.OverlapBox` con buffer y triggers, target/hijos y flag por ataque → `TakeDamage` | `Time.time` local; `F43BlinkSpatialCombat.evidence.txt` alcance documentado; buffer compartido con consultas de blink. No equivalente a Basic por forma/filtro/orden | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Melee `AnimationEvent_OpenSwordHitbox`, Close, Complete; `UpdateAttack`, `EnterAttack`, `EnterRecovery` | estado/relay y tiempos → arm/desarm, final y Recovery; `MeleeWeaponHitbox` aplica intentos de daño | `localClock.unscaledTime`, Animator y eventos/fallback; Recovery F4.4 por reflexión, no adquisición natural completa bajo escala | KEEP_IN_CONTROLLER; hitbox ALREADY_ABSTRACTED |
| Assassin `AnimationEvent_OpenAttackHitbox`, Close, Complete; `UpdateAttack`, `EnterAttack`, `EnterRecovery` | estado/relay → apertura, cierre, fin y recuperación; guardas temporales pueden cerrar/finalizar, no sustituyen apertura natural | reloj local/Animator; F4.4-B.4.2, EA-03; inicio por reflexión en parte, origen exacto Recovery **INCONCLUSIVE** | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Ranged `StartTelegraph`, `BeginBurst`, `UpdateBurst`, `FireNextBurstProjectile`, `FinishBurst`, `CancelAttackSequence` | visión/estado/cooldown → aviso, ráfaga y proyectil desde bounds; recalcula signo horizontal al disparar y puede cancelar por pérdida de visión | `Time.time` local, sincronización opcional de Animator; Triple 3 disparos. B.1.5.1 observó inmovilidad Triple; fase de proyectil único **INCONCLUSIVE**, ráfagas alteradas NOT_RUN | KEEP_IN_CONTROLLER; proyectil ALREADY_ABSTRACTED |
| Archer `EvaluateIdle`, `StartAttack`, `AnimationEvent_FireProjectile`, `FinishAttack`, `HasShotLine` | rango mínimo/máximo y línea → ataque, evento revalida y dispara desde spawn hacia objetivo; cancelación y BackJump son propios | `UnityEngine.Time.time` global; evento puede faltar/cancelarse (EA-08); línea con primera colisión válida y máscara (EA-12). Sin equivalencia con disparo horizontal Ranged | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Turret `UpdatePlayerDetection`, `BeginBurst`, `UpdateBurst`, `FireProjectile`, `CanSeePlayer` | detección/línea/firePoint → despliegue, disparos vectoriales, espera o retirada; contador y validación de target propios | `UnityEngine.Time.time` global para estados/ráfaga; búsqueda usa no escalado según F4.4; contador no acredita por sí solo creación exitosa | KEEP_IN_CONTROLLER |
| `EnemyContactDamage.OnCollisionStay2D` + `PlayerHealth.TryTakeDamage` | colisión y daño → intento; salud/inmunidad/estado → aceptación y knockback de jugador | fijo de física vs `Time.time` global de invulnerabilidad; sin tasa de ataque interna del componente | ALREADY_ABSTRACTED / DISTINCT_CONTRACT respecto a ataque activo |
| B/R `HandleDamage`, `UpdateHitRecovery`, `HandleDeath`, `RespawnAfterDeath` | evento → cancelación/interrupción, recuperación y respawn; interacción de movimiento depende de objetivo/estado | reloj local para recovery; F45Block/F45Combat: Ranged con objetivo reanudó tras expiración y sin objetivo antes; no universalizar | KEEP_IN_CONTROLLER |
| Melee/Assassin `HandleDamage`, `CancelAttack`, `HandleDeath`, `DeathAndRespawnRoutine` | daño → Hurt/cancelación y desarmado; muerte → secuencia y recuperación de vida | Melee `WaitForSeconds` global escalado; Assassin `WaitForSecondsRealtime` global real; relays/eventos propios | DISTINCT_CONTRACT / KEEP_IN_CONTROLLER |
| Archer `OnDamaged`, `OnDied` | daño aéreo bloquea velocidad y exige suelo para recuperar; muerte destruye tras delay | tiempo global; EA-07 hipótesis no reproducida; no asumir respawn de este controlador | KEEP_IN_CONTROLLER |
| Blink/Crawler/Flying `HandleDeath`/`RespawnAfterDeath`; Flying `HandleDamage` | detención y restauración según controlador; contacto de componente separado | `WaitForSecondsRealtime` en las rutinas consultadas; daño, pull y estado propios | KEEP_IN_CONTROLLER |

No se ha establecido limpieza global automática de proyectiles ya instanciados al morir un lanzador: cada proyectil sigue su propio ciclo de vida; no declarar destrucción de proyectiles dependientes sin evidencia. `PlayerHealth` no incorpora el cooldown del atacante. La protección de hitbox, el flag de un ataque y la invulnerabilidad son niveles distintos.

## Comparación y decisión de candidatos

| Candidato | Duplicación, acoplamiento, coste y riesgo | Decisión |
|---|---|---|
| Fases aviso/activo/cooldown de Basic, Blink, Melee y Assassin | Semejanza de nombres; diferencias de eventos, fallback, cancelación, target, tiempo, hitbox, flag y recuperación. Una FSM común introduciría callbacks, parámetros y orden de Update adicionales; coste y riesgo superiores al ahorro observado. | **DISTINCT_CONTRACT / KEEP_IN_CONTROLLER** |
| Consultas de área y deduplicación Basic/Blink/Melee | `OverlapBoxAll`, buffer `SpatialQueries` y trigger `MeleeWeaponHitbox` tienen filtros y modo de aplicación distintos; factorizar cambiaría asignación, saturación, aceptación o timing. | **KEEP_IN_CONTROLLER**, hitbox y SpatialQueries **ALREADY_ABSTRACTED** |
| Creación/apuntado de proyectiles Ranged/Archer/Turret | Comparten `EnemyProjectile.Initialize`, pero origen, dirección horizontal/vectorial, revalidación, evento, ráfaga y cancelación difieren. Un factory wrapper eliminaría pocas líneas y agregaría configuración/lifecycle. | **KEEP_IN_CONTROLLER**, proyectil **ALREADY_ABSTRACTED** |
| Hurt/knockback, muerte y recuperación | `DamageableDummy` centraliza salud y movimiento de daño; interrupción, animator, respawn, relojes y orden siguen siendo específicos. Sustituirlos afectaría Locomotion y ataques. | **ALREADY_ABSTRACTED / KEEP_IN_CONTROLLER** |
| Pooling EA-05, buffers EA-09/13 y optimizaciones EA-02 | No hay perfilado/decisión suficiente para justificar cambio; pooling requiere reinicialización y lifecycle probados, no es primitiva compartida obligatoria. | **DESIGN_DECISION_REQUIRED** para iniciativas independientes, no extracción Combat |

Costes anteriores son cualitativos, no mediciones de rendimiento ni estimaciones de duración. No se identifica candidato con beneficio que justifique una API compartida y pruebas adicionales de equivalencia; por tanto F4.6-B no necesita una batería general. Mantener interfaces y componentes especializados, sin clase base universal ni duplicar `SpatialQueries`, `Perception`, `TargetMemory` o `EnemyLocalClock`.

## Evidencia reutilizada y limitaciones

- `VALIDACION_ENEMY_AI.md`, `ESTABILIZACION_ENEMY_AI.md` y `Evidencias/EnemyAI/EnemyAICloseout.evidence.txt` / `EnemyAIPhase3Coverage.evidence.txt`: observaciones especializadas de variantes y daño; conservar NOT_RUN de ramas genéricas y límites de aislamiento; no sumar como nueva cobertura.
- `F41BasicCombat.evidence.txt`, `F41RangedCombat.evidence.txt`, `F42BasicPerceptionCombat.evidence.txt`, `F42RangedPerceptionCombat.evidence.txt`, `F43BlinkSpatialCombat.evidence.txt`, `F43AssassinSpatialCombat.evidence.txt`: regresiones históricas en `Evidencias/EnemyAI/`, con alcance de sus informes respectivos, no prueba universal de combate.
- `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md`: Assassin **PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION**, aceptación `GO_F4_4_B_CONDITIONAL_CLOSEOUT`, Recovery causal exacto **INCONCLUSIVE**, eventos/respaldos y preparación por reflexión preservados. Ráfagas y ataques Ranged con escala alterada y activación integral de habilidades siguen **NOT_RUN**.
- `ENEMY_AI_F4_LOCOMOTION_REPORT.md` F4.5-B.1.5/B.1.5.1: interacción de movimiento y combate en prefabs ensayados; objetivo móvil y proyectil único Ranged estándar siguen con limitaciones, no se declara trayectoria/daño o combate integrado completo. Decisión de Locomotion **NO_EXTRACTION_RECOMMENDED** se mantiene.
- `AUDITORIA_ENEMY_AI.md` y `ENEMY_AI_F4_CHARACTERIZATION.md`: EA-01 compatibilidad temporal/magnética; EA-02 asignaciones Archer; EA-03 eventos; EA-05 creación/destrucción de proyectiles; EA-07 recuperación aérea; EA-08 ataque visual sin disparo; EA-09 saturación; EA-10 espera Animator; EA-12 línea de fuego; EA-13 percepción. EA-14 visual Ranged y contacto fino/solapamiento de pendientes siguen pendientes. Hipótesis y riesgos no se reclasifican como defectos confirmados.

## Preparación reducida de F4.6-B — no iniciada

Con decisión A no se propone caracterización nueva para justificar una extracción inexistente. Si se presenta una propuesta independiente con beneficio concreto, definir primero métodos, consumidores, contrato y cambio; solo entonces reutilizar las evidencias citadas y solicitar o planificar las pruebas diferenciales imprescindibles de alcance/target/hijos, cancelación, evento/temporizador, aceptación y deduplicación de daño, vida de proyectil, reloj/escala y limpieza que esa propuesta altere. No repetir batería completa de 14 prefabs por cierre administrativo. Las incidencias pueden requerir proyectos propios y no se resuelven aquí.

## Integridad

Al inicio y final: `main`, HEAD `a3c5adff8d1be5d179d9c6a947452ca38b7ca14f`, índice vacío; único diff de producción rastreada frente a HEAD: Prologue excluida. Las 16 exclusiones del manifiesto F4.5 —Prologue y 15 evidencias originales— coinciden con sus SHA256; manifiesto `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md` SHA256 `13FC42AD113EF764FD965D643FD00B1DAB85118ED3C59070D4CF503D3EE1B616`. Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED conserva `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Producción restante, módulos, prefabs, Animator, clips y demás escenas sin diff rastreado. No se ejecutó Unity ni pruebas, no se crearon validadores, no se preparó el índice y no se inició F4.6-B.

## F4.6-B — decisión contractual definitiva de Combat

**GO_F4_6_COMBAT_NO_EXTRACTION_APPROVED / F4.6_COMBAT_NO_EXTRACTION_APPROVED.** Se consolida `NO_EXTRACTION_RECOMMENDED` tras revisar la matriz y referencias de F4.6-A. La cobertura arquitectónica comprende nueve controladores y 14 prefabs; no implica que todos hayan sido probados funcionalmente en F4.6. No se ejecutó Unity ni pruebas nuevas.

### Contratos y candidatos

Se preservan como componentes especializados `DamageableDummy`, `MeleeWeaponHitbox`, `EnemyProjectile`, `EnemyContactDamage`, `PlayerHealth`, relays, `EnemyLocalClock` y las interfaces existentes. Salud/knockback, deduplicación de intentos por ventana, ciclo de vida de proyectil e invulnerabilidad de jugador son responsabilidades diferentes. El dueño mantiene tácticas, orientación, alcance, apertura/cierre, secuencia, cancelación, daño, recuperación y efectos de estado que ya le corresponden.

| Candidato revisado | Duplicación y dependencias | Decisión |
|---|---|---|
| Fases de ataque Basic/Blink/Melee/Assassin | Aviso, ventana y cooldown nominalmente similares; eventos, fallback, relojes, consultas, target y orden difieren. Parametrizar una FSM y callbacks aumentaría acoplamiento y riesgo por poco código común. | KEEP_IN_CONTROLLER; no equivalente globalmente. |
| Hitbox y consultas de área | Hitbox trigger con HashSet ya abstraída; Basic usa `OverlapBoxAll` y Blink buffer de `SpatialQueries`. Filtros, saturación, aceptación y deduplicación no son intercambiables. | ALREADY_ABSTRACTED donde existe; resto KEEP_IN_CONTROLLER. |
| Lanzamiento de proyectiles Ranged/Archer/Turret | Comparten `EnemyProjectile`, pero origen, dirección, evento, revalidación, ráfaga y cancelación son propios. Factory común ahorraría pocas líneas y agregaría configuración/lifecycle. | Proyectil ALREADY_ABSTRACTED; disparo KEEP_IN_CONTROLLER. |
| Daño, interrupción y respawn | DamageableDummy centraliza parte del daño; callbacks, Hurt, desarmado, reloj y respawn dependen del controlador. | ALREADY_ABSTRACTED / DISTINCT_CONTRACT / KEEP_IN_CONTROLLER. |
| Pooling y saturación | EA-05, EA-09/13 y EA-02 requieren decisiones propias o perfilado; no son abstracciones de combate justificadas por esta auditoría. | No extracción; incidencias pendientes. |

No se identifica candidato residual cuya exclusión carezca de justificación. No se crearán `Combat.cs`, `EnemyCombat`, una clase base universal, gestor redundante de daño ni nuevas abstracciones de hitbox o proyectil sin beneficio demostrado. Esta decisión no modifica cadencias, telegraphs, ventanas, orientación, cancelaciones, interrupciones ni fuentes temporales.

Se preservan EA-01/02/03/05/07/08/09/10/12/13 y las demás incidencias, EA-14 visual y limitaciones geométricas de Locomotion. Assassin conserva `PARTIAL_FOREST_ASSASSIN_TEMPORAL_VALIDATION`, la aceptación `GO_F4_4_B_CONDITIONAL_CLOSEOUT` y la atribución causal exacta de Recovery **INCONCLUSIVE**; eventos y respaldos no se reclasifican como PASS causal. Ráfagas Ranged bajo alteración temporal y activación integrada de habilidades permanecen NOT_RUN. `EnemyLocalClock` admite 0; mínimos independientes 0,01 de proyectil y DamageableDummy se conservan. Se mantienen los resultados y cierres condicionados F4.4/F4.5.

### Roadmap y preparación de F4.6-E

| Etapa | Estado |
|---|---|
| F4.6-A | CLOSED |
| F4.6-B | CLOSED_NO_EXTRACTION |
| F4.6-C | N/A_NO_EXTRACTION |
| F4.6-D | N/A_NO_INTEGRATION |
| F4.6-E | PENDING_CONSOLIDATION |
| F4.6-F | PENDING_COMMIT_AND_SYNC |

C y D son N/A, no PASS ni implementaciones ejecutadas. F4.6-E **no se inicia aquí**. Propuesta proporcional: comparar documentación y producción con HEAD; comprobar las 16 exclusiones protegidas; inventariar exclusivamente documentos modificados y referencias a evidencias existentes; revisar rutas personales, secretos y whitespace también en archivos nuevos; verificar hashes y preparar manifiesto INCLUDE / EXCLUDE / REVIEW. No se propone regresión funcional general mientras producción y validadores permanezcan intactos; una discrepancia concreta se trataría independientemente.

### Integridad y referencias

Se comprobaron las referencias de evidencia enumeradas en F4.6-A sin alterar sus contenidos. Al cierre: rama main, HEAD `a3c5adff8d1be5d179d9c6a947452ca38b7ca14f`, índice vacío; producción, validadores, módulos, prefabs, Animator, clips y demás escenas sin diff rastreado. Las 16 exclusiones del manifiesto F4.5, incluidas 15 evidencias originales y Prologue, coinciden con sus hashes. Manifiesto F4.5 SHA256 `13FC42AD113EF764FD965D643FD00B1DAB85118ED3C59070D4CF503D3EE1B616`; Prologue EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`.

## F4.6-E — consolidación documental en curso

F4.6-A CLOSED; F4.6-B CLOSED_NO_EXTRACTION; F4.6-C N/A_NO_EXTRACTION; F4.6-D N/A_NO_INTEGRATION; F4.6-E consolidación en curso; F4.6-F PENDING_COMMIT_AND_SYNC. C/D no son PASS ni implementaciones. Se preservan NO_EXTRACTION_RECOMMENDED, componentes especializados, políticas de los controladores, fuentes temporales y resultados históricos.

La auditoría compara el árbol con HEAD, las 16 exclusiones y las referencias históricas; no crea ni modifica producción, validadores o evidencias. No se requiere una nueva regresión funcional para este cierre documental mientras producción y validadores permanezcan intactos; la regresión integral continúa prevista en F4.8. Las incidencias, incluyendo EA-01/02/03/05/07/08/09/10/12/13 y EA-14, y la causalidad Recovery Assassin INCONCLUSIVE se conservan. El inventario, hashes y estado de privacidad/whitespace figuran en `ENEMY_AI_F4_COMBAT_COMMIT_MANIFEST.md`.
