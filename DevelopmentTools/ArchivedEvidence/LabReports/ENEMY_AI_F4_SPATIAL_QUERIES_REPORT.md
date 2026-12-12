# F4.3-A — SpatialQueries aislado

Punto de recuperación `2092fd1c8428fc7a8ee85665985537731e85ec52`, rama `main`; árbol e índice inicialmente limpios. La propuesta no integra controladores ni inicia F4.3-B.

## Inventario y clasificación

| Controlador | Consultas y decisiones observadas |
|---|---|
| BlinkMeleeAI | `OverlapBox` con buffer de 16 para destino y ataque; `Raycast` con buffer de 16 para suelo; `Collider2D.Cast` para pared. El centro de destino es `placement` y el tamaño `bounds.size * 0,9`; las políticas de selección y filtros posteriores son propias. |
| ForestAssassinAI | `OverlapBox` de 16 para ocupación, centro `placement + (bounds.center - body.position)` y tamaño `bounds.size * 0,9`; raycasts de 16 para suelo y apoyo bilateral; `Collider2D.Cast` para pared. Políticas de selección, apoyo y centro no son idénticas a Blink. |
| BasicEnemyAI | `Collider2D.Cast`, raycast de suelo con buffer y `OverlapBoxAll` de ataque; percepción delegada a Perception. |
| RangedEnemyAI | `Collider2D.Cast` y raycast de suelo con buffer; percepción delegada a Perception. |
| BasicEnemyMeleeAI | `RaycastNonAlloc` para visión/suelo y `Collider2D.Cast`; no sustituir por otra sobrecarga. |
| ForestArcherAI | `BoxCastAll` por segmentos, `RaycastAll` y `OverlapBoxAll`; contratos y asignaciones propios. |
| BugCrawlerAI | `Collider2D.Cast` y raycast con buffers para superficies y esquinas. |
| FlyingEnemyAI | `Collider2D.Cast` y raycast para vuelo/obstáculos. |
| BurstTurretAI | raycast con buffer para línea de tiro; política propia de objetivos. |

**EXTRACT:** únicamente envoltorios literales de `Physics2D.OverlapBox(center,size,angle,filter,results)` y `Physics2D.Raycast(origin,direction,filter,results,distance)`, sin crear filtros ni procesar resultados. **KEEP_IN_CONTROLLER:** geometría, centros, offsets, soporte, candidatos, selección, filtros posteriores, orden, cortocircuitos y teletransporte. **REVIEW:** `Collider2D.Cast`, variantes `*All`/`NonAlloc`, geometrías de Archer y demás familias; no sustituir por estas dos sobrecargas sin evidencia específica.

## API y límites

`EchoAfterlight.Gameplay.SpatialQueries` es estática sin estado mutable ni `MonoBehaviour`: `OverlapBox(Vector2, Vector2, float, ContactFilter2D, Collider2D[])` y `Raycast(Vector2, Vector2, ContactFilter2D, RaycastHit2D[], float)` devuelven directamente el conteo de Unity. El consumidor conserva buffer, capacidad y reutilización, máscaras y triggers. No se asigna ni ordena, no se filtra ni se crea otro sistema de consultas. La semántica de salida, incluidos buffers llenos, es la de la sobrecarga invocada.

EA-09 permanece P2 provisional: la evidencia `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt` reproduce truncamiento sintético con 17 solapes y buffer 16, pero no demuestra un teletransporte inseguro completo en gameplay. El orden de Physics2D no se garantiza. EA-13 permanece sin cambios. `Evidencias/EnemyAI/F4SpatialSceneInventory.evidence.txt` registra una instantánea de escenas, no densidad efectiva durante juego.

## Archivos

`Assets/Scripts/Gameplay/SpatialQueries.cs` y su `.meta`; `Assets/Editor/SpatialQueriesModuleValidation.cs` y su `.meta`; este informe y la evidencia persistente cuando exista. Plan futuro para Blink: sustituir una llamada literal a la vez, conservar buffer de 16, filtro, centro y orden; ejecutar regresiones diferenciales y EA-09 antes de extender a Assassin. Posibles consumidores posteriores deben evaluarse por sobrecarga y contrato real. No se toca Perception.

## Compilación y resultados

**GO_SPATIAL_QUERIES_MODULE_READY**, limitado a estos dos envoltorios literales y los escenarios registrados; no autoriza integrar Blink. Unity 6000.5.10f1 compiló Gameplay después de crear el módulo: fuente 20:32:36, assembly 20:36:37; Tundra 16,39 s, sin errores CS. SHA-256 fuente `56A57A028F6B11A85D0BB457877601BC2F72E52DE644844F08398CEB4EBFBA39`, assembly `F11986E27ADA066C0AF0ABEC12E1E6CB87DC8FF79C67F87678FAB8575EF1483B`. El validador final se recompiló después de su edición; último Tundra 11,20 s. Se conservan los cuatro avisos CS0618 anteriores en el validador Triple; no se modificaron.

Play Mode aislado: **46 PASS, 0 FAIL, 0 INCONCLUSIVE**, incluidos limpieza y restauración. `Evidencias/EnemyAI/F43SpatialQueries.evidence.txt` coincide con el log SHA-256 `0300112E5BA08D67CE2BBD346C7924E1788CAA3D24A8AB8AD728EAD9CD17DAA7`. Las ejecuciones previas se preservan en `F43SpatialQueriesFirst.evidence.txt` y `F43SpatialQueriesSecond.evidence.txt`, sin sumarlas.

| Caso | Comparación con llamada Physics2D original |
|---|---|
| Espacio libre, pared, varios obstáculos y límite | PASS para ambas geometrías; Blink tamaño `(0,65;1,04)` centro `(5;0)`, Assassin `(0,36;0,78)` centro `(5;-0,01)`. |
| Suelo/plataforma, ausencia y obstáculo lateral | PASS en raycasts controlados; sin suelo 0 hits, con suelo 1. Son consultas crudas, no prueba de la política de apoyo o selección. |
| Máscara, trigger, propios y aliados | PASS: máscara y trigger excluyen hit; propios y aliados son devueltos sin filtrar por ambos. La exclusión posterior sigue siendo política del controlador. |
| Overlap y raycast 15/16/17/24/32 | PASS comparativo de conteos para ambas geometrías: 15/16/16/16/16 con buffer 16. Hasta 16 también se comparó orden e identidad en este montaje; por encima solo conteos, sin exigir orden físico estable ni afirmar identidad de hits truncados. |
| Buffers y restauración | PASS: buffers separados de 16 y reutilizados en la secuencia; escena temporal con cero raíces y persistentes nuevos, escenas/activa/background restaurados. No se ensayaron hilos concurrentes. |

**N/A:** exclusión de aliados/propios, validación de soporte y selección de destino dentro del módulo: permanecen fuera. **NOT_RUN:** plataformas móviles, todas las capas y pendientes, todas las combinaciones de geometría real y equivalencia de un teletransporte integrado; las evidencias F4.0 de Assassin/Blink no son pruebas nuevas del módulo. La coincidencia en saturación no demuestra orden idéntico ni ausencia de omisiones. La frecuencia e impacto de EA-09/EA-13 en gameplay siguen desconocidos.

## Integridad

Los nueve controladores, TargetMemory, Perception, EnemyLocalClock, prefabs, Animator, escenas y configuración funcional permanecen intactos según Git y hashes iniciales de componentes compartidos. No se creó commit ni push ni se inició F4.3-B. La equivalencia se limita a estas llamadas con iguales parámetros, no a las políticas que consumen sus resultados.

# F4.3-B — integración de SpatialQueries en Blink

**GO_SPATIAL_QUERIES_BLINK_INTEGRATED**, limitado a las condiciones observadas; no autoriza F4.3-C. `main`, HEAD `2092fd1c8428fc7a8ee85665985537731e85ec52`, índice inicialmente vacío; ocho archivos autorizados F4.3-A conservados.

## Diff y compilación

El único diff de producción en `BlinkMeleeAI.cs` sustituye cuatro nombres de llamada: `Physics2D.Raycast` → `SpatialQueries.Raycast` en `TryFindGroundedPlacement` y `HasGroundAhead`; `Physics2D.OverlapBox` → `SpatialQueries.OverlapBox` en `IsPlacementClear` y `HitPlayerInRange`. Los argumentos, filtro, geometría, secuencia y selección posterior permanecen literalmente iguales; buffers `castHits` y `overlapHits` siguen siendo de 16 por instancia. No se sustituyó `Collider2D.Cast`, ni se trasladaron políticas. Prefab real: `Assets/Prefabs/Enemies/Melee/BlinkMelee.prefab`.

Unity 6000.5.10f1 compiló Gameplay tras el cambio: fuente 20:43:55 y assembly 20:46:03, Tundra 13,87 s, sin errores CS. SHA-256 fuente `94B50A84A6D74269CF89A168EAB6B10142AAC05ED2980E3FAA06B69B3EEA6654`; assembly `1A90A054CBAAA60042E0B7907B5149AD9BBCDAD6FC47942A09C25A74872E7A6B`. Se recargaron assemblies antes de las pruebas; evidencia `Evidencias/EnemyAI/F43BlinkSpatialCompilation.evidence.txt`. El validador adicional de filtros se compiló posteriormente sin cambiar Gameplay. No se hizo comparación formal de IL.

## Resultados y comparación

| Caso | Resultado |
|---|---|
| Detección, candidatos y seguridad | PASS: fuera de rango y Combat; dos destinos con suelo y espacio, rechazo por ausencia de suelo, pared y jugador, alternativa y cancelación ante obstáculo tardío. Mismos estados PASS que F2 y caracterización espacial. |
| Telegraph y teletransporte | PASS: dos activaciones y llegada; cancelación y cooldown sin intento prematuro. |
| Área, daño y recuperación | PASS: telégrafo, fase activa, impacto, visual apagado y ataque posterior tras cooldown. No se introdujo hitbox. |
| Máscara, triggers, propios | PASS sobre instancias temporales reales: trigger y capa 8 excluidos, collider hijo propio excluido; dos instancias mantienen buffers distintos y una posición ocupada no contamina la libre. |
| Daño, muerte y reaparición | PASS separado del coordinador: daño aceptado, sin knockback ni stagger a 0,802 s, muerte y reaparición a 2,355 s con collider activo. El coordinador marca recepción de daño NOT_RUN y no se cambia ese resultado. |
| Escala local | PASS dirigido: telegraph 0,150 s locales permanece pendiente a escala 0 tras 0,302 s reales, avanza 0,050 s locales a 0,5 y termina al restaurar 1. Se inició mediante método existente por reflexión; no prueba su activación natural. |
| EA-09 | OBSERVED: 15/16 solapes devuelven 15/16; a 17 se devuelven 16 y a 32 se devuelven 16. En el montaje con obstáculo creado primero y 17 hits, se omitió el obstáculo y se aceptó la caja ocupada; con 32 se omitieron 16. Coincide con F4.0-C.3.1 en este montaje, no garantiza el mismo conjunto u orden en Physics2D ni demuestra teletransporte inseguro completo en gameplay. P2 provisional, sin corrección. |
| Aislamiento | PASS de cero raíces y persistentes nuevos, restauración de escenas/activa/background. |

Evidencias persistentes: `Evidencias/EnemyAI/F43BlinkSpatialCombat.evidence.txt`, `F43BlinkSpatialSaturation.evidence.txt`, `F43BlinkSpatialLifecycle.evidence.txt`, `F43BlinkSpatialFiltersLifecycle.evidence.txt`, `F43BlinkSpatialTime.evidence.txt` y `F43BlinkSpatialCompilation.evidence.txt`. Los 46 PASS aislados de F4.3-A se mantienen separados; `OBSERVED` no se convierte en PASS. Los validadores espaciales existentes ejecutan también Assassin sin modificarlo; el coordinador seleccionó solo Blink. No se repitió la batería de 14.

## Límites e integridad

FAIL e INCONCLUSIVE: ninguno en las evidencias nuevas. NOT_RUN: todas las capas, pendientes, plataformas móviles y escenarios reales; no se presume ausencia de saturación en gameplay. Los hashes iniciales de SpatialQueries, ForestAssassinAI, TargetMemory, Perception e `IDamageable.cs` no cambiaron; tampoco otros controladores, prefabs, Animator, escenas o configuración funcional. El log histórico del coordinador se restituyó desde su copia persistente. No se creó commit ni push. Para F4.3-C revisar la diferencia de centro y apoyo de Assassin y validar sus políticas y EA-09 por separado; no se inicia aquí.

# F4.3-C — integración en Forest Assassin

**GO_SPATIAL_QUERIES_ASSASSIN_INTEGRATED**, limitado a las condiciones comprobadas. Prefab: `Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab`. La integración sustituye exclusivamente tres Raycast (`HasGroundAhead`, `TryFindGroundedPlacement`, `HasFullGroundSupport`) y un OverlapBox (`IsPlacementClear`) por los envoltorios homólogos de SpatialQueries. Los argumentos, filtros, orden, buffers por instancia de 16 y selección posterior no cambian. `Collider2D.Cast` permanece en el controlador por usar otro contrato; selección de candidatos y políticas no se trasladaron.

Unity 6000.5.10f1 compiló Gameplay tras el cambio (fuente 20:55:05; assembly 20:55:19; Tundra success y sin errores CS observados). Hashes y prueba de compilación en `Evidencias/EnemyAI/F43AssassinSpatialCompilation.evidence.txt`. La correspondencia se apoya en compilación y recarga posteriores al cambio; no se realizó comparación de IL.

| Contrato | Resultado |
|---|---|
| Detección, aproximación, candidato detrás, orientación, teletransporte, ataque y cooldown | PASS en el validador especializado sobre el prefab real; conserva la evidencia separada del coordinador. |
| Ventana de daño y animación | PASS del validador: un impacto por ventana y cancelación al morir. Inspección del clip actual: 12 sprites a 20 FPS, eventos de apertura 0,15 s, cierre 0,50 s y fin 0,599 s. No se modificaron activos. |
| Ocupación, filtros, triggers y collider propio | PASS en instancias temporales: destino ocupado rechazado, trigger y capa excluidos, collider hijo ignorado; buffers de Assassin y Blink independientes. |
| Daño, recuperación, muerte y reaparición | PASS: daño aceptado, recuperación a 0,815 s y reaparición a 2,394 s con collider activo; también PASS especializado. |
| EA-09 | OBSERVED: 15/16 resultados sin omisiones; 17 devuelve 16 y 32 devuelve 16. En una disposición sintética de 17, el obstáculo quedó fuera del buffer y la comprobación aceptó la caja ocupada. El orden de Physics2D y la identidad de resultados no están garantizados. No demuestra un teletransporte inseguro completo en gameplay. P2 provisional, sin corregir. |
| Tiempo e integración cruzada | PASS: Animator de Assassin a 0,5/0/1; Blink conserva telegraph detenido, ralentizado y restaurado, y las consultas de ambos usan buffers distintos. La activación temporal dirigida usa reflexión. |
| Aislamiento y restauración | PASS: cero raíces y persistentes nuevos; escenas, activa y ejecución en segundo plano restauradas. |

El coordinador genérico registró INCONCLUSIVE para desplazamiento sin objetivo y NOT_RUN para sus mecánicas específicas; el validador especializado sí pasó, sin convertir esos resultados en PASS. Los 46 PASS aislados de F4.3-A y los resultados de Blink se mantienen separados. Las geometrías adicionales, soporte y saturación están en `F43AssassinSpatialSaturation.evidence.txt`; ataque y estados en `F43AssassinSpatialCombat.evidence.txt`; filtros y ciclo de vida en `F43AssassinSpatialLifecycle.evidence.txt`; escalado en `F43AssassinSpatialTime.evidence.txt` y `F43AssassinBlinkCrossTime.evidence.txt`. No se comprobaron todas las geometrías, capas ni condiciones reales de escena; los límites de EA-09 y EA-13 persisten. No se infiere igualdad de colliders por igualdad de conteos. Recomendación para F4.3-D: regresión conjunta dirigida y revisión de estas limitaciones.

Integridad: SpatialQueries y Blink conservaron sus hashes iniciales; TargetMemory, Perception, EnemyLocalClock, los demás controladores, prefabs, Animator y configuración funcional sin cambios de esta intervención. `Assets/Scenes/Prologue.unity` ya estaba modificada antes de iniciar (dos instancias añadidas); su SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB` se mantuvo, por lo que no se afirma que coincida con HEAD. El inventario de escena incluido en la prueba espacial refleja ese estado local y no sustituye la evidencia histórica. Sin commit ni push; F4.3-D no iniciado.

# F4.3-D — evaluación de alcance

**GO_SPATIAL_QUERIES_ADDITIONAL_CANDIDATES** para su evaluación en intervenciones independientes; no autoriza integraciones adicionales. Rama `main`, HEAD `2092fd1c8428fc7a8ee85665985537731e85ec52`, índice vacío. Se conservaron los cambios F4.3-A/B/C, sus validadores, .meta y evidencias. SpatialQueries SHA-256 `56A57A028F6B11A85D0BB457877601BC2F72E52DE644844F08398CEB4EBFBA39`; Blink `94B50A84A6D74269CF89A168EAB6B10142AAC05ED2980E3FAA06B69B3EEA6654`; Assassin `037A45A1372823C5E56F40AF61EC5DD296546C4C9ECB2D89F13C389817B88070`. El diff de cada controlador conserva únicamente las sustituciones documentadas en B/C.

## Prologue: REVIEW / UNKNOWN_ORIGIN

Respecto a HEAD hay dos instancias raíz añadidas: `BasicEnemy_ForestAssassin` en (-24,868853, -16,366) y `BasicEnemy_Melee` en (-25,575203, -16,07887), con referencias a sus prefabs y transformaciones. No se conoce autor ni motivo; no hay evidencia de que F4.3 las haya creado. SHA-256 antes y después de F4.3-C y ahora: `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`. Las pruebas de prefab usaron escenas temporales; el inventario de F4.3-C leyó Prologue en vista previa y refleja estos cambios locales. La escena no debe incluirse automáticamente en un commit F4.3; no se modificó ni restauró.

## Assassin: diagnóstico del movimiento

El código original en HEAD sí contiene Idle y Patrol y movimiento de patrulla sujeto a suelo y obstáculos; no se añadió ninguna mecánica. El prefab configura reposo aleatorio 1,25–2,5 s y patrulla 2,5–5 s. El coordinador genérico instancia Assassin antes de crear el jugador, toma 2,5 s reales y aplica daño a los 1,5 s; el resultado histórico fue INCONCLUSIVE con desplazamiento cero, no prueba ausencia de patrulla ni defecto. El especializado observó Idle/Patrol/Walk y persecución, pero esa observación no cuantifica por sí sola el desplazamiento de patrulla.

Prueba dirigida nueva sobre el prefab real, sin objetivo ni daño y con suelo ancho: **PASS**, Patrol observado y Δx=0,090 a 1,483 s reales; restauración de escenas PASS. Evidencia `Evidencias/EnemyAI/F43DAssassinPatrol.evidence.txt`, SHA-256 `0CE5A5166A71C5186015A24A0F974D6E4DD956E4F85E81894A4E900064783096`. Conserva el INCONCLUSIVE histórico: son escenarios distintos. Unity 6000.5.10f1 compiló `Assembly-CSharp-Editor.dll` a las 21:08:48, después de la fuente a las 21:07:49; Tundra success 11,23 s, sin errores CS observados y con los cuatro avisos previos. La prueba usó escena temporal y destruyó sus raíces al terminar; no instrumentó una comprobación independiente de objetos persistentes, por lo que su limpieza exhaustiva queda INCONCLUSIVE.

## Inventario de candidatos

Compatibilidad significa que la misma sobrecarga puede delegarse conservando exactamente parámetros y procesamiento local; no implica integración validada. La API solo contiene OverlapBox y Raycast con ContactFilter2D y buffer del consumidor; no impone capacidad ni orden.

| Controlador / método | Consulta, contrato e interpretación | Clasificación y riesgo |
|---|---|---|
| BasicEnemyAI `HasGroundAhead` | Raycast descendente desde borde AABB +0,05, `worldLayerMask`, triggers excluidos, `groundHits[4]` propio; primer collider distinto de cuerpo. | COMPATIBLE; riesgo medio: suelo/precipicio, saturación y política de propio. Requiere regresión de movimiento. |
| RangedEnemyAI `HasGroundAhead` | Misma sobrecarga y geometría expresada por sus campos, filtro de mundo, buffer propio `groundHits[4]`, descarta cuerpo. | COMPATIBLE; riesgo medio, validar ambas variantes sin unificar parámetros. |
| Basic y Ranged `HasLineOfSightToTarget`, `IsNoiseOccluded` | Ya delegadas en Perception; buffers visual 8 y acústico 16. | ALREADY_ABSTRACTED; mantener en Perception; EA-13 P2. |
| Basic `HitPlayerInRange` | OverlapBoxAll centro/tamaño ataque, ángulo 0, `playerLayerMask`, array asignado, filtrado posterior. | INCOMPATIBLE; no sustituir por buffer limitado. Ataque permanece en controlador. |
| Basic/Ranged `GetAllowedHorizontalDistance` | `bodyCollider.Cast` horizontal, filtro mundo sin triggers, `movementHits[4]`, selección de distancia permitida. | INCOMPATIBLE; conservar para Locomotion. |
| BasicEnemyMelee `HasLineOfSight`, `HasGroundAhead` | RaycastNonAlloc, origen y dirección al objetivo o borde inferior +0,03, distancia y `obstacleMask`, `castHits[12]` compartido por instancia; filtros posteriores de triggers y jerarquías. | INCOMPATIBLE con la sobrecarga actual; diferencias de filtros y saturación requieren caracterización propia. No trasladar percepción. |
| BasicEnemyMelee `GetAllowedHorizontalDistance` | Collider.Cast horizontal, máscara obstacle y triggers excluidos, `castHits[12]`. | INCOMPATIBLE; conservar en Locomotion/controlador. |
| BugCrawler `TryRaycastSurface` | Raycast origen/dirección normalizada/distancia, `worldLayerMask` sin triggers, `surfaceHits[16]` por instancia; selecciona válido más cercano, excluye propios, jugador, enemigos y cuerpos dinámicos. | COMPATIBLE con envoltorio; riesgo medio/alto por orientación de superficies, esquinas y selección. Beneficio escaso hasta caracterización de Locomotion. |
| BugCrawler `TryFindInternalCorner`, `IsBlockedByMovableObstacle` | Collider.Cast tangencial con `movementHits[16]` o desplazamiento con `List<RaycastHit2D>` reutilizada y filtro sin máscara explícita; selección y obstáculos móviles específicos. | INCOMPATIBLE; conservar en controlador. La lista tiene capacidad inicial 16, no límite fijo demostrado. |
| Flying `HasLineOfSightToTarget` y BurstTurret `CanSeePlayer` | Raycast centro-collider hacia objetivo, filtro `worldLayerMask` sin triggers, buffer propio 8; exclusión de jerarquías y DamageableDummy. | REVIEW: compatible con firma, pero percepción y políticas particulares permanecen fuera del alcance espacial. |
| Flying `MoveSafely` | Collider.Cast direccional, filtro mundo, `movementHits[8]`, distancia de separación. | INCOMPATIBLE; preservar para Locomotion. |
| ForestArcher `IsClearSegment`, `HasGroundAt`, `IsDestinationFree`, `IsGrounded`, `HasShotLine` | BoxCastAll, RaycastAll y OverlapBoxAll con `obstructionMask`, arrays asignados y filtrado posterior. | INCOMPATIBLE con API actual; conservar. `HasShotLine` es percepción. |

### Forest Archer / BackJump

`TryFindJumpDestination` reduce distancia de candidato en pasos de 0,5 y exige arco, apoyo y destino libre. `IsSafeArc` divide parábola en 24 segmentos; `IsClearSegment` usa BoxCastAll con cuerpo reducido por `jumpClearance`, descarta triggers/propios y comprueba normal opuesta al movimiento, cubriendo obstáculos laterales y superiores según geometría. `HasGroundAt` prueba ambos extremos con RaycastAll hacia abajo hasta `min(groundProbeDistance, 0,18)` y normal y>0,5, lo que protege bordes y soporte; `IsDestinationFree` usa OverlapBoxAll, excluye triggers y propios y permite soporte cuya AABB queda completamente debajo de la caja. `IsGrounded` usa RaycastAll y condiciones de velocidad y tiempo. Plataformas y techos dependen de geometría, máscara y normales reales: no se afirma cobertura exhaustiva. Las consultas All asignan arrays; no se sustituyeron por buffers, y EA-02 no se corrigió.

## Recomendación

Para F4.3-E consolidar Blink y Assassin como consumidores actuales y conservar esta lista de candidatos independientes. Basic/Ranged ofrecen dos puntos de reutilización directa y Bug uno, pero cada integración exige regresión de movimiento y filtros; posponer NonAlloc, Collider.Cast y BackJump a diseño específico de Locomotion u optimización. No ampliar SpatialQueries ni mover Perception ahora. EA-09 y EA-13 permanecen P2 provisionales, sin corrección; EA-01/02/03 permanecen fuera de alcance. No se inició F4.3-E ni hubo commit o push.

# F4.3-E — regresión conjunta y consolidación

**GO_F4_3_SPATIAL_QUERIES_READY_TO_COMMIT**, limitado a las condiciones observadas. Se cierra el alcance de SpatialQueries con BlinkMeleeAI y ForestAssassinAI; BasicEnemyAI, RangedEnemyAI y BugCrawlerAI son candidatos para intervenciones independientes.

## Arquitectura e integridad

En `main`, HEAD `2092fd1c8428fc7a8ee85665985537731e85ec52`, índice vacío. La API contiene solo `OverlapBox` y `Raycast`, sin campos estáticos mutables ni dependencias de controladores. El diff respecto a HEAD sustituye solo el nombre de ocho llamadas: Blink dos Raycast y dos OverlapBox; Assassin tres Raycast y un OverlapBox. Argumentos, buffers propios de 16, orden y políticas se conservan; no se introducen dependencias circulares. TargetMemory, Perception, EnemyLocalClock, los siete controladores restantes y activos originales no muestran cambios de F4.3. Prologue es modificación anterior y se excluye.

Unity 6000.5.10f1 compiló el validador Editor nuevo: Tundra success 9,25 s, sin errores CS; se mantienen cuatro advertencias CS0618 del validador Triple. Gameplay no necesitó recompilarse en E: assembly `EchoAfterlight.Gameplay.dll` SHA-256 `DA4C3C8F9E50F4600209C6A4133FB4D19F43585104DAC3152401D74DFC123B9A`, compilado 20:55:19 después de Assassin 20:55:05 y Blink; mismas fuentes y hashes que C. El ensamblado se recargó para la ejecución. No hay comparación formal de IL.

## Resultados separados

F2/F3 y F4.0 permanecen históricos; F4.1 y F4.2 permanecen documentados en sus informes respectivos. Los **46 PASS aislados** de F4.3-A y las integraciones F4.3-B/C/D no se suman a esta regresión.

| Cobertura F4.3-E | Resultado y límite |
|---|---|
| Blink: detección, candidatos, suelo, obstáculos, destinos, telegraph, ataque y recuperación | PASS en repetición dirigida `F43EBlinkCombatRetry`; primera ejecución `F43EBlinkCombat` dejó INCONCLUSIVE la cancelación por obstáculo tardío y cooldown. Ambas evidencias se conservan. |
| Assassin: detección, persecución, teletransporte detrás, orientación, ventana de hitbox, daño, cooldown, muerte y reaparición | PASS en `F43EAssassinCombatRetry` (validador especializado 10,84 s). La primera ejecución terminó INCONCLUSIVE por timeout del coordinador aunque el validador emitió PASS; se conserva `F43EAssassinCombat`. La comprobación genérica de mecánicas sigue NOT_RUN; la evidencia funcional proviene del especializado. |
| Geometría, soporte, máscaras, triggers, propios y ocupación | PASS en `F43ESpatialSaturation`, `F43EBlinkLifecycle` y `F43EAssassinLifecycle`; las geometrías y límites específicos corresponden a los escenarios ejecutados, no a todas las escenas. |
| Daño, recuperación, muerte y reaparición | PASS por separado en ambas pruebas lifecycle; no se modifica el NOT_RUN del coordinador Blink para recepción de daño. |
| Independencia | PASS de dos instancias Blink y de buffers Blink/Assassin. Dos instancias Assassin del mismo tipo: PASS en `F43EAssassinSame`; arrays distintos y ocupación aislada. |
| Escala local | PASS representativo en `F43ETime`: Animator Assassin 0,5/0/1 y telegraph Blink detenido, ralentizado y restaurado. Activación dirigida por reflexión; no prueba todas las habilidades. |
| EA-09 | OBSERVED con 15/16/17/32 solapes: 15/16/16/16 resultados y 0/0/1/16 omitidos, en ambos controladores; se observó omisión sintética de obstáculos. La identidad y el orden no están garantizados. No demuestra un teletransporte inseguro completo en gameplay. EA-09 y EA-13 permanecen P2 provisionales, sin corrección. |

Un primer `F43ESpatialInterrupted` quedó INCONCLUSIVE por solapamiento con el cierre del coordinador; la repetición secuencial `F43ESpatialSaturation` pasó aislamiento y restauración en ambos controladores. No se ocultaron estas ejecuciones.

## Movimiento sin objetivo y limpieza

El código original en HEAD tiene `EnterPatrol`, `UpdatePatrolMovement` y `MoveHorizontally`; no se añadió patrulla. En `F43EIndependentAudit` el prefab inició con velocidad cero, sin jugador, objetivo ni daño, sobre suelo fijo. En Idle permaneció en x=0; después durante Patrol pasó de x=0,63 a x=2,85 entre 2,508 y 4,001 s, con velocidad física muestreada cero debido al movimiento mediante MovePosition. Esto vincula el desplazamiento a la patrulla implementada, no demuestra que la observación histórica de 0,090 tenga por sí sola causa única. El INCONCLUSIVE histórico permanece intacto.

La auditoría independiente registró Boot como única escena activa y sus tres raíces legítimas antes y después; en la escena temporal registró cero raíces iniciales, creó solo enemigo y suelo, y comprobó cero raíces tras destrucción. Los conjuntos DontDestroyOnLoad fueron vacíos antes y después; no quedaron enemigos, proyectiles ni coordinadores temporales en esa escena. Se repitió después de la regresión (`F43EIndependentAuditAfter`) con el mismo resultado. Los validadores restantes informan limpieza y restauración propias; el chequeo independiente no observa objetos transitorios ya destruidos durante sus ejecuciones.

`Assets/Scenes/Prologue.unity`: REVIEW / UNKNOWN_ORIGIN, EXCLUDE del futuro commit; hash inicial y final `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`, estado Git modificado preexistente. No se guardó ni restauró. Evidencias y hashes individuales figuran en `ENEMY_AI_F4_SPATIAL_COMMIT_MANIFEST.md`. No se inició F4.3-F ni F4.4.


La prueba adicional `F43EAssassinSame` compiló en Unity con Tundra success 11,05 s y confirmó independencia entre dos instancias Assassin. `F43EIndependentAuditFinal` repitió después la inspección independiente de raíces, persistentes y restauración: PASS.
