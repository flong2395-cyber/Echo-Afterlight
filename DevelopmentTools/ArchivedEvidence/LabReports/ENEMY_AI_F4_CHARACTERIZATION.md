# Enemy AI 2.0 — F4.0-C.1: Target Memory

## F4.0-C.3.1 — GO_SPATIAL_QUERIES_CHARACTERIZED, frontera limitada

GO para **caracterizar una futura extracción de envoltorios de consulta específicos**, no para ejecutarla, reparar saturaciones ni afirmar seguridad universal. Los envoltorios deberán delegar la misma llamada Physics2D, con los mismos argumentos y buffer propiedad del controlador; selección, políticas y comportamiento truncado permanecen intactos. EA-09 y EA-13 conservan P2 provisional y requieren intervenciones de corrección independientes. Esta sección actualiza el dictamen parcial histórico C.3.

### EA-09: capacidad y resultados

`EnemyAISpatialClosure.cs` comprobó en Unity 6000.5.10f1, en Play Mode aislado, `overlapHits.Length=16` para Assassin y Blink. Probó 15, 16, 17, 24 y 32 solapes efectivos; alternó creación del obstáculo antes/después, con y sin obstáculo, mezclando colliders propios y aliados `DamageableDummy`, y comparó con un buffer diagnóstico de 128. Se consultó `IsPlacementClear` por reflexión; no se modificaron campos de producción ni se ejecutó el teletransporte. Resultados completos: `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt`.

| Solapes | Observación en ambos controladores |
|---|---|
| 15 y 16 | Se recibieron todos los colliders. Sin obstáculo la caja fue aceptada; con obstáculo incluido fue rechazada. |
| 17 | Se omitió un collider. Con obstáculo creado primero fue omitido y la caja ocupada fue aceptada; creado al final quedó incluido y se rechazó. El orden de creación cambia el resultado en este montaje, sin establecer una regla general de orden de Unity. |
| 24 y 32 | Se omitieron 8 y 16 resultados respectivamente; en ambos órdenes el obstáculo quedó fuera y se aceptó la caja ocupada. Sin obstáculo se aceptaron los colliders propios y aliados, conforme al filtro actual. |

La aceptación de caja ocupada es una limitación reproducida de `IsPlacementClear` en geometría artificial, no prueba de que se complete un teletransporte inseguro. Para la **selección completa** se añadió un suelo y se llamó `TryFindGroundedPlacement`: sin obstáculo, 15 solapes seleccionaron suelo; con 16 o más, el raycast de 16 no incluyó el suelo que sí apareció en la consulta diagnóstica y el candidato fue rechazado. Con obstáculo, Blink seleccionó una posición superior `(5, 0,85)` y Assassin rechazó la candidata en este montaje; no se ha demostrado que ese destino superior de Blink sea inseguro. El buffer `castHits` es diferente de `overlapHits`; el último buffer puede corresponder a una sonda posterior si la selección avanza. Estos datos no establecen incidencia en gameplay ni exhaustividad de orden o geometría.

### Assassin: geometría

En candidatos sintéticos a `x=5`, `TryFindGroundedPlacement` aceptó suelo plano `(5,-0,04)`, una superficie más alta `(5,0,96)` y un aliado en destino según el filtro actual; rechazó pared, hueco estrecho, obstáculos superpuestos, borde con apoyo insuficiente y ausencia de suelo. `TryFindBlinkDestination` con objetivo válido encontró `(-0,85,-0,04)` con suelo y ningún destino sin suelo. Son observaciones de políticas existentes, no nuevas exigencias de evitar aliados. No se cubren todas las pendientes, plataformas móviles, capas ni cambios de posición durante el salto.

### Densidad y configuración de escenas

`EnemyAISpatialSceneInventory.cs` abrió cada escena en vista previa de Editor, resolvió instancias y cerró las vistas sin guardar; `Evidencias/EnemyAI/F4SpatialSceneInventory.evidence.txt` registra resultados. Boot y plantilla URP: 0 enemigos/colliders activos; GameplayPersistent: 0 enemigos, 1 collider activo; Zone01: 0 enemigos, 2 colliders activos; Prologue: 1 ForestArcher activo y 10 colliders activos, 4 triggers. En un radio **AABB de 8 u** alrededor de Archer aparecen 5 candidatos: su propio BoxCollider2D, dos suelos sólidos Default y dos triggers Default; 3 son sólidos incluyendo el propio, 0 son colliders de otros enemigos. Estos son candidatos espaciales, no hits de un rayo ni conteo por consulta; `obstructionMask` de su prefab y `worldLayerMask` de Assassin/Blink/Basic/Ranged incluyen todas las capas. Las escenas se examinaron individualmente en Edit Mode, no durante carga aditiva, movimiento o generación dinámica; no se identificó concentración de enemigos en la instantánea, pero no se excluye que exista en gameplay. El inventario textual de prefabs registra un collider sólido por Basic, Ranged, Blink y Archer; Assassin y las variantes BasicMelee tienen un sólido y un trigger. No se ha medido una consulta de EA-09/13 en una escena real porque esos controladores no aparecen en la instantánea inspeccionada.

### Frontera y verificaciones

Primitivas candidatas: invocación específica de raycast, cast de collider y overlap con origen, forma, distancia, `ContactFilter2D`, máscara y buffer entregados por el dueño; salida limitada al conteo y a los resultados que Unity escribió. No crear un filtro universal ni compartir buffers entre instancias; mantener capacidad 16/8/4 según consulta, propiedad, reutilización, orden de llamadas y selección posterior. Perception y Locomotion conservan candidatos, apoyo, normals, exclusión de jerarquías/aliados, selección de suelo, padding y temporización. No ampliar buffers ni alterar resultados bajo saturación como parte de la extracción.

Antes de F4.3: pruebas diferenciales antes/después de resultados y orden en ambas familias, las cinco densidades y ambos órdenes de obstáculo, autocolliders/aliados, triggers, máscaras, destino de jugador, raycast de suelo, geometrías y alternativas; validar independencia de instancia, estado y referencias, limpieza/restauración y ejecutar los validadores aplicables. No interpretar un buffer lleno como prueba automática de truncamiento. La batería completa sigue siendo una puerta al cierre de la etapa, no se ejecutó aquí.

Se compilaron los dos validadores de Editor (Tundra 13,40 y 12,58 s), se registraron cero raíces y persistentes nuevos por controlador y la restauración de escenas/activa/background fue PASS; la inspección de vistas previas también confirmó restauración de escenas. `F4SpatialClosureFirst.evidence.txt` conserva la primera ejecución y `F4SpatialClosure.evidence.txt` la ampliada. `git status` no muestra cambios rastreados en escenas, prefabs, Animator ni producción. No se inició F4.1 ni C.4.

## F4.0-C.3 — Spatial Queries: PARTIAL_SPATIAL_QUERIES_CHARACTERIZED

Se auditaron estáticamente los nueve controladores. La nueva prueba `Assets/Editor/EnemyAISpatialRepresentative.cs` y su `.meta` usan instancias temporales de los prefabs originales; Unity 6000.5.10f1 compiló la versión final (Tundra 10,18 s), y ambas variantes limpiaron raíces y persistentes y restauraron escenas y background. Evidencias: `Evidencias/EnemyAI/F4SpatialRepresentative.evidence.txt`, `F4SpatialRepresentativeFirst.evidence.txt` y `F4SpatialStaticInventory.evidence.md`. No se repitió la batería completa. El dictamen es parcial: EA-09 con >16 overlaps y geometrías de Assassin no están suficientemente caracterizados, y el impacto de EA-13 en una escena real no se ha observado.

### Inventario de consultas existentes

| Controlador | Consultas y buffers por instancia | Selección, filtros y función |
|---|---|---|
| BasicEnemyAI | `Collider2D.Cast` 4, `Physics2D.Raycast` 4 suelo, 8 visión, 16 ruido; `OverlapBoxAll` ataque | `worldLayerMask`, ContactFilter sin triggers; movimiento limita por normal y distancia, suelo acepta primer hit distinto del propio; visión toma hit válido más cercano excluyendo auto/hijos y otros DamageableDummy; ruido tiene exclusiones distintas. `OverlapBoxAll` usa máscara de jugador y devuelve array. |
| RangedEnemyAI | cast 4, raycast 4 suelo, 8 visión y 16 ruido | Mismos patrones básicos de filtro y selección, pero sus estados, disparos y destino no se unifican; no tiene `OverlapBoxAll` en este controlador. |
| BasicEnemyMeleeAI | `RaycastNonAlloc` y `Collider2D.Cast` comparten 12 | `obstacleMask`; cast ContactFilter sin triggers, raycasts descartan triggers después de consultar; excluye jerarquías propia y del objetivo; primer obstáculo válido o distancia mínima de movimiento; suelo por existencia. |
| ForestAssassinAI | `Collider2D.Cast` y `Raycast` comparten 16; `OverlapBox` 16 | `worldLayerMask`, filtro sin triggers; suelo más cercano con normal ≥0,6, apoyo en ambos extremos, rechazo de solapes y padding de jugador; excluye auto, PlayerHealth, DamageableDummy y cuerpos dinámicos como suelo sólido. |
| ForestArcherAI | `BoxCastAll` del arco, `RaycastAll` de suelo/tiro, `OverlapBoxAll` destino | `obstructionMask`; exclusión manual de triggers y propios; trayectoria hasta 24 segmentos, apoyo en dos pies y exclusión de soporte bajo caja; tiro acepta primer collider válido si objetivo/jugador y devuelve true si no hay hit válido. Los `All` devuelven arrays; `new[]` de los pies también asigna. |
| BlinkMeleeAI | `Raycast` y `Collider2D.Cast` 16; `OverlapBox` 16 compartido con consulta de ataque | `worldLayerMask` sin triggers para suelo y destino; objetivo/padding y suelo sólido propios; ataque usa `playerLayerMask` y **sí** incluye triggers. Candidatos de teletransporte crean array de offsets. |
| BugCrawlerAI | `Raycast` superficie 16 y cast movimiento 16; cast adicional con `List<RaycastHit2D>(16)` | filtro de mundo sin triggers; busca superficie válida más cercana y normal, excluye auto, jugadores, enemigos, dinámicos y obstáculo móvil; la lista de obstáculos tiene capacidad inicial 16, no límite fijo y puede crecer; su filtro no restringe por máscara de terreno. |
| FlyingEnemyAI | cast 8 y raycast visión 8 | filtro `worldLayerMask` sin triggers; cast limita distancia por normal; visión omite auto/objetivo/otros DamageableDummy y rechaza primer obstáculo válido. |
| BurstTurretAI | `Raycast` visión 8 | `worldLayerMask`, ContactFilter sin triggers; omite auto/objetivo/otros DamageableDummy y rechaza obstáculo válido. |

Los arrays preasignados evitan crear un array de resultados en esas llamadas, pero no prueban ausencia total de asignaciones. Assassin y Blink crean arrays de candidatos; Archer también usa `RaycastAll`/`BoxCastAll`/`OverlapBoxAll`. No se encontraron llamadas directas a `Physics2D.BoxCast` singular ni `OverlapCircle` en estos nueve archivos. No extrapolar este inventario a los componentes de daño, relays o scripts externos.

### EA-13: recursos reales y saturación

Ambos buffers visuales tienen 8 y acústicos 16; los filtros de auto/hijos/aliados se aplican **después** de llenar el buffer. En el montaje con colliders originales de prefabs, objetivo a 4 u y aliados artificialmente alineados, 6 aliados dieron 8 hits completos y objetivo incluido; con 7 aliados, 9 hits completos, objetivo omitido y `CanSeePlayer=False` en ambos, pese a estar en rango. Esto demuestra posibilidad con colliders de prefabs reales, no que esa alineación ocurra en juego. Se consultó el predicado por reflexión en un frame, no la adquisición completa.

En la prueba previa con hijos sintéticos, la saturación acústica omitió un muro a partir de 18 hits diagnósticos en la disposición observada; 16 y 17 todavía incluyeron el muro. En teoría más de 8/16 hits elegibles pueden truncarse; no existe un mínimo universal de colliders para omitir un resultado concreto, pues importan distancia, orden y filtros. EA-13 mantiene **P2 provisional**: la reproducción con prefabs reales refuerza la plausibilidad visual, pero no aporta frecuencia ni impacto de escena real. La consulta acústica representativa con geometría real y cargas reales queda NOT_RUN; no se corrige.

Los dos prefabs relevantes contienen cada uno un BoxCollider2D sólido en capa Default, y su máscara de mundo incluye todas las capas. La búsqueda de sus GUID no encontró referencias directas en escenas/prefabs serializados; puede haber generación dinámica. Prologue contiene dos colliders sólidos directos en WorldBoundary y dos triggers directos, además de prefabs; Boot y Zone01 no muestran colliders directos, aunque Zone01 instancia prefabs. Los prefabs StaticFloor/StaticWall inspeccionados son sólidos Default. No se han resuelto todas las instancias/overrides ni medido densidad, por lo que ningún conteo es límite real de escena.

### Seguridad y frontera F4.3

Assassin selecciona la superficie válida más cercana, exige soporte bilateral y espacio libre y busca cinco candidatos detrás; Blink busca candidatos y superficie más cercana, comprueba caja y separación de jugador, pero sus coordenadas y soporte no son idénticos. Archer evalúa segmentos balísticos, apoyo y destino, y su línea de tiro depende del primer hit válido. Basic/Ranged/Melee comprueban pared y suelo con reglas distintas; BugCrawler busca superficies y esquinas, Flying y torreta tienen filtros propios. Las evidencias previas de Blink comprueban destino, suelo, obstáculo y jugador; Archer pasó suelo, pared, precipicio, techo, arco y plataformas; Assassin pasó blink de persecución y ataque. No prueban exhaustivamente capas, pendientes, movimiento de plataformas, orden ni saturación de EA-09.

Primitivas candidatas **por contrato**, no una abstracción universal: cast de collider con dirección/distancia/filtro/buffer → hits contados; raycast de suelo con origen/dirección/distancia/filtro/buffer → hits; overlap de caja con centro/tamaño/filtro/buffer → colliders; selección parametrizada entre esos resultados solo si se preservan exactamente las reglas. Cada controlador posee y reutiliza sus buffers por instancia, no compartirlos entre enemigos ni consultas concurrentes/reentrantes; respetar capacidad, orden, sobrescritura, triggers, máscaras y saturación. Physics2D proporciona los resultados; Perception y Locomotion deciden origen, prioridad, filtrado y frecuencia. Selección de suelo, ángulos, candidatos, apoyo, orden de búsqueda, estado y separación de jugador permanecen en sus controladores.

F4.3 deberá comparar antes/después distancias y hits en ambos sentidos, umbrales de normal, triggers, auto/hijos, aliados y máscaras; suelo/precipicio, apoyo parcial, plataformas y cuerpos dinámicos; destinos ocupados y padding de jugador para Blink/Assassin, alternativas y cancelación; cada segmento y aterrizaje de Archer; resultados bajo/en/sobre capacidad y EA-13/EA-09, incluido orden; aislamiento por instancia y ausencia de cambios serializados. Añadir los escenarios pendientes y ejecutar regresiones específicas y la batería requerida al cerrar extracción. No iniciar extracción con solo este inventario.

## F4.0-C.2.2 — GO_PERCEPTION_CHARACTERIZED, frontera limitada

Dictamen para **caracterizar una futura extracción de primitivas**, no para ejecutarla ni para unificar Perception. Los controladores conservarán la decisión de cuándo llamar, los parámetros, la memoria, los temporizadores y las políticas; la futura implementación debe reproducir el truncamiento actual hasta una decisión independiente sobre EA-13. El GO no acredita frecuencia dinámica exacta, todas las configuraciones ni corrección funcional en escenas reales.

### Frecuencia: inventario completo de llamadas explícitas

| Controlador y ruta | Llamadas actuales a `CanSeePlayer` |
|---|---|
| Basic | `UpdateMovement` :273, invocado desde `FixedUpdate`; `HandleDamage` :479; `HandleNoise` :733; `StartTelegraph` :1022; `FinishDetectionReaction` :1095. |
| Ranged | `FixedUpdate` :281; `StartTelegraph` :676; `BeginBurst` :705; `UpdateBurst` :730; `FireNextBurstProjectile` :763; `FinishDetectionReaction` :882; `HandleNoise` :964; `HandleDamage` :1818. |

En ambos, `CanSeePlayer` llama a `HasLineOfSightToTarget` únicamente si `target != null`; este puede terminar sin raycast si el desplazamiento es cero. El predicado de rango se evalúa después de la línea de visión, por lo que estar fuera de rango no evita necesariamente la consulta física. `IsNoiseOccluded` solo se llama desde `HandleNoise` tras las guardas de muerte/daño, visión y radio. En el paso físico hay retorno previo por muerte; disengage, pérdida de visión, atracción, knockback, stagger y recuperación condicionan las rutas posteriores y pueden producir o evitar llamadas adicionales. `HandleDamage` y `HandleNoise` son callbacks; sus guardas y cortocircuitos también afectan el número de consultas. Las llamadas anidadas en ataques o reacciones dependen del estado y pueden añadir más de una consulta en un mismo paso. No hay un intervalo propio universal de raycast.

`Update` refresca el reloj local y `FixedUpdate` ejecuta la lógica física; el paso configurado observado fue 0,020 s, sujeto a programación de Unity. El reloj `EnemyLocalClock` conserva tiempo escalado y no escalado local, ambos afectados por su escala; sospecha y vencimientos usan sus propiedades locales. Las muestras dinámicas de C.2.1 observaron pasos, cambios de sospecha y avance del reloj, **no instrumentaron cada llamada**. Medir su frecuencia exacta por estado requeriría instrumentación adicional o un profiler capaz de aislar esas llamadas; sin modificar producción no se ha demostrado una medición directa fiable. Se cierra el contrato estático y se mantiene esa limitación experimental, no se transforma en PASS dinámico.

### Frontera propuesta y regresiones F4.2

| Operación candidata | Entradas explícitas | Salida y dependencia |
|---|---|---|
| Visión geométrica | origen/collider propio, Transform y collider del objetivo, máscara, buffer de 8 y filtro de jerarquía | booleano de línea de visión; Physics2D, orden/hits devueltos y selección del válido más cercano. No asigna objetivo ni decide alerta. |
| Oclusión acústica | origen/collider propio, posición de ruido, máscara, buffer de 16 y filtro propio | booleano de oclusión; Physics2D y los resultados truncados actuales. El filtro no debe confundirse con el visual. |
| Cálculo de rango horizontal | delta X, orientación, rango y multiplicadores suministrados por el dueño | booleano con los mismos límites inclusivos; el dueño decide cuándo aplicarlo. |

La dependencia temporal de estas primitivas es **ninguna nueva**: no consultan un reloj propio ni programan llamadas. El controlador suministra las observaciones en el mismo orden y momento y mantiene su `EnemyLocalClock`. No leen ni escriben Target Memory; el controlador conserva target, última posición y todas las actualizaciones. Permanecen en Basic/Ranged: adquisición en Awake, selección de rango y orientación, sospecha, alerta, pérdida/reenganche, memoria, prioridad/cooldown de ruido, daño, interrupciones y ataques. Preservar máscara, triggers, auto/hijos, exclusión de `DamageableDummy` en visión, reglas acústicas distintas, capacidad y reutilización por instancia, orden de raycast, selección y truncamiento, incluso el comportamiento EA-13 observado.

Antes de cerrar F4.2 serán obligatorias comparaciones antes/después, por controlador y variantes aplicables, de: límites delantero/trasero y orientación; objetivo nulo y raycast de distancia cero; máscaras, triggers, propios/hijos, aliados y objetivos con varios colliders; visión libre, oclusión y recuperación; ruido en radio, ocluido y ante visión; llamadas desde paso físico, daño y ruido, ataques/reacciones y sus cortocircuitos; sospecha y temporizadores con escalas locales 1/0,5/0,25/0/restauración; independencia por instancia, estados y memoria; casos bajo, en y sobre capacidad con resultados de EA-13 idénticos; serialización, limpieza y restauración. Registrar traza de orden y número de consultas con instrumentación de prueba adecuada o, si no es posible, documentar la limitación sin declarar equivalencia. Ejecutar validadores aplicables y batería completa exigida por el plan al cerrar la etapa.

Quedan sin ensayar igualdad de prioridad bajo cooldown, ruido durante knockback/stagger y escalado auditivo, daño durante alerta y otras combinaciones. No son bloqueos para **definir** esta frontera porque esas políticas no se extraerán; cualquier cambio que las atraviese requiere antes pruebas específicas. No se ejecutaron nuevas pruebas en C.2.2; compilación, aislamiento y restauración son los registrados en C.2/C.2.1, no resultados nuevos.

EA-13 P2 se incorpora al registro de riesgos en `AUDITORIA_ENEMY_AI.md`; investigación detallada se reserva a F4.0-C.3 y cualquier corrección a intervención independiente. No se ha modificado producción.

## F4.0-C.2.1 — PARTIAL_PERCEPTION_CHARACTERIZED

Unity 6000.5.10f1 compiló `Assets/Editor/EnemyAIPerceptionClosure.cs` y su `.meta` (Tundra 10,09 s). Las dos ejecuciones y sus valores individuales están en `Evidencias/EnemyAI/F4PerceptionClosure.evidence.txt` y `F4PerceptionClosureFirst.evidence.txt`. Se usaron prefabs reales instanciados en escena temporal, sin modificar producción; dos limpiezas sin raíces ni persistentes nuevos y restauración de escenas, activa y background PASS. No se repitió la batería general. El dictamen sigue parcial porque el muestreo no cuenta llamadas reales al sensor y no cubre todas las combinaciones de estados y prioridades.

### Frecuencia y escalado

Por código, ambos refrescan `EnemyLocalClock` en Update y en la ruta física; la percepción visual se consulta desde FixedUpdate y también desde daño, ruido y combate. La audición es un evento síncrono `NoiseEmitter.Emit`, no un sondeo periódico: varias emisiones secuenciales en un frame se procesaron en ese mismo frame. Estados de muerte, disengage, knockback, stagger y recuperación condicionan las rutas posteriores. No se ha instrumentado producción para contar invocaciones reales de visión: frecuencia exacta y distribución por estado **INCONCLUSIVE**, no igualar automáticamente cada muestra a una llamada.

Muestreo en Editor de pasos físicos y sospecha, 0,22–0,23 s de tiempo real por escala, `Time.fixedDeltaTime=0,020 s`, cuerpo temporal inmóvil. Se aplicó `ITimePulseTarget.SetTimePulseScale` al controlador existente en secuencia 1 → 0,5 → 0,25 → 0 → 1; la sospecha y el estado cambian durante la secuencia, por lo que las ventanas no son experimentos independientes. En la ejecución final, Basic registró Δ de reloj local 0,229 / 0,120 / 0,060 / 0,000 / 0,245 s; Ranged 0,231 / 0,113 / 0,055 / 0,000 / 0,225 s. A escala cero la sospecha permaneció constante y se observaron 10–11 muestras de tiempo físico; al restaurar 1 el reloj volvió a avanzar. Δfixed observado fue normalmente 0,020 s y llegó a 0,040 s entre muestras por el muestreo de Editor: no demuestra que se omitieran pasos ni mide todas las llamadas. La progresión local usa `EnemyLocalClock.unscaledTime` y `unscaledDeltaTime`, que sí se escalan localmente; tiempo real, `Time.fixedTime` y reloj local no son intercambiables. No se probó `UnityEngine.Time.timeScale` global ni todas las interrupciones.

### Saturación de consultas

Ambos tienen `RaycastHit2D[8]` para visión y `[16]` para oclusión de ruido; el raycast no asigna un array nuevo, devuelve hasta la capacidad y filtra después. El montaje colocó colliders hijos ignorados delante del objetivo y un muro válido; `RaycastAll` es una referencia diagnóstica separada, no reemplaza la consulta de producción. En ambos controladores:

| Hits diagnósticos con muro | Resultado relevante observado |
|---|---|
| 6, 8 y 9 | muro presente en ambos buffers; sin muro, objetivo visible en el montaje. |
| 11 | buffer visual lleno y muro omitido; al retirar muro, objetivo también quedó invisible. |
| 16 y 17 | buffer acústico lleno pero aún incluía el muro en este orden de hits. |
| 18, 19 y 21 | buffer acústico lleno, muro omitido y `IsNoiseOccluded=False` pese a existir muro; buffer visual también perdió hits relevantes. |

Esto demuestra una **limitación reproducida en geometría sintética**, no su frecuencia en escenas reales ni un defecto de producción confirmado. El orden, los colliders propios y capas afectan qué hit se omite; la ocupación igual a capacidad no demuestra por sí sola truncamiento. No se modificaron consultas ni buffers.

### Daño y prioridades

En ambos controladores, daño aceptado con objetivo visible provocó alerta y memoria; con muro o sin objetivo, daño aceptado sin alerta ni memoria en el instante medido. No se probaron todas las variantes de daño o un objetivo ya alertado. En el mismo frame, Dash en `(1,0)` estableció memoria, Attack posterior de menor prioridad la conservó y HardLanding posterior la cambió a `(3,0)`. Tras 0,657 s Basic aceptó Attack en `(2,0)` mientras seguía investigando; tras 0,664 s Ranged también lo aceptó, pero ya no investigaba, por lo que ese caso no aísla expiración de prioridad en Ranged. Las emisiones fueron secuenciales en el mismo frame, no concurrencia multihilo. La prueba anterior ya cubrió que visión libre suprime ruido; la política de prioridades usa ventana local serializada de 0,5 s y cooldown de retarget de 0,2 s. Quedan **NOT_RUN** daño durante alerta ya establecida, igualdad de prioridad bajo cooldown, escalado temporal de ruido y prioridades en más estados.

### Frontera arquitectónica

Solo son candidatas a futura extracción operaciones de observación y filtros parametrizados cuya semántica se preserve exactamente, incluida capacidad fija, orden, selección y truncamiento; la evidencia aún no basta para una extracción general de Perception. Mantener fuera las políticas de orientación y rango, arbitraje de ruido, reacción a daño, estados, adquisición y actualización de Target Memory. `EnemyLocalClock` debe seguir siendo la misma instancia y proveedor de tiempo; las consultas Physics2D, máscaras y sus buffers conservan sus resultados observados hasta una decisión separada. Riesgos: cambiar timing, prioridades, orden de hits o el resultado en saturación; no asumir que optimizar el buffer es una refactorización neutra. Antes de extraer, cubrir llamadas por estado, prioridad igual/cooldown y escenarios representativos de saturación, y establecer cómo preservar o tratar el comportamiento truncado.

## F4.0-C.2 — Perception: PARTIAL_PERCEPTION_CHARACTERIZED

Los escenarios caracterizan rangos, oclusión, filtros y audición en los dos prefabs, pero no miden la frecuencia real de evaluación ni cubren todas las condiciones de estado y saturación de buffers. No se justifica afirmar equivalencia completa ni iniciar extracción. `EnemyAIPerceptionCharacterization.cs` y su `.meta` son herramientas de Editor nuevas; `Evidencias/EnemyAI/F4Perception.evidence.txt` conserva la ejecución final y `F4PerceptionFirst.evidence.txt` la inicial. Unity 6000.5.10f1 compiló la versión final (Tundra 12,25 s). Se emplearon instancias temporales reales en Play Mode; los casos de visión invocan el predicado privado por reflexión en el mismo frame con Physics2D sincronizado, y los de audición emiten el evento real. Esto caracteriza el predicado, no la latencia de adquisición de extremo a extremo.

| Caso | Basic | Ranged |
|---|---|---|
| Rango serializado y multiplicadores | 5 u; frontal 1; trasero 0,55 | 7 u; frontal 1; trasero 0,55 |
| Límites frontal interior/exterior | 4,95 / 5,05 u: visible / no visible | 6,95 / 7,05 u: visible / no visible |
| Límites trasero interior/exterior | 2,70 / 2,80 u: visible / no visible | 3,80 / 3,90 u: visible / no visible |
| Línea libre / muro sólido / trigger / retirada | visible / bloqueada / visible / visible | igual |
| Máscara y aliado | obstáculo en capa 2 excluida: visible; incluida: bloqueada; collider de `DamageableDummy` interpuesto ignorado en visión | igual |
| Ruido frente a visión | con visión libre se ignoró, memoria sin cambio | igual |
| Ruido fuera / obstáculo / libre | radio 6: a 6,1 u ignorado; a 2 u detrás de muro ignorado; a 2 u libre aceptado y posición memorizada | igual |
| Aislamiento | cero raíces y sin nuevos persistentes | igual; restauración de escenas, activa y background PASS |

La orientación observada fue `facing=+1`: se cubrieron ambos lados, no se invirtió el sprite ni se probaron todos los cambios de orientación. El límite exacto no se midió; se probaron valores ±0,05 u. La máscara original de ambos prefabs era `0xFFFFFFFF`; para comprobar exclusión se cambió **solo la instancia temporal** y se restauró. Triggers excluidos por `ContactFilter2D`; la máscara también afecta al collider del objetivo. Se examinó un aliado en visión, no saturación ni todas las combinaciones de capas o colliders. La primera ejecución dejó esas dos comprobaciones NOT_RUN; la final las cubre.

Las evidencias previas de Target Memory muestran adquisición y pérdida de visión con recuperación, actualización visible, búsqueda tras ruido y limpieza, con salida de alerta tras oclusión en torno a 0,35–0,38 s en los montajes descritos; el coordinador también observó reacción visual y búsqueda auditiva de Ranged y Triple. No se suman esos PASS a los actuales. No se midieron aquí tiempos de sospecha, frecuencia efectiva, Time Pulse, emisión en knockback/stagger, prioridad de ruidos ni saturación de los buffers de 8 hits de visión y 16 de ruido: **NOT_RUN**. Un solo frame de pruebas del predicado no demuestra frecuencia de actualización en juego.

### Contrato y dependencias

Ambos duplican comprobaciones de rango horizontal, orientación, raycast desde el centro del collider hacia el collider del objetivo, selección del hit válido más cercano, filtro de capa y triggers, exclusión de sí mismos y de otros `DamageableDummy` en visión. La audición recibe `NoiseEmitter.NoiseEmitted` sin periodo de sondeo: descarta si muerto, knockback, stagger o visión actual, fuera del radio o con obstáculo; además aplica prioridad y cooldown, y escribe memoria. La oclusión acústica no emplea exactamente el mismo filtro de aliados que visión: no se deben unificar por similitud.

La vía visual se consulta desde `FixedUpdate` y también desde otras rutas como combate y manejo de ruido; el paso configurado observado fue 0,020 s, no una medición de frecuencia de llamadas. La sospecha usa `EnemyLocalClock.unscaledDeltaTime` y los vencimientos usan su `unscaledTime`, escalados por tiempo local. Valores de estos prefabs: sospecha 0,35 s, decaimiento 0,6 s, reacción auditiva 0,15 s, reacción visual Basic 0,18 s y Ranged 0,22 s; prioridad de ruido 0,5 s y cooldown de retarget 0,2 s. Son parámetros serializados, no garantías temporales universales. Alertas, pérdida de visión, daño y estados restringen o interrumpen la evaluación y sus consecuencias; Basic y Ranged conservan sus propios flujos, rangos, estados y acciones.

Son candidatas futuras las primitivas parametrizadas de geometría, filtro y observación, sujetas a preservar orden, máscara, capacidad y selección de hits. Permanecen como políticas propias la reacción, sospecha, orientación, prioridad y arbitraje de ruido, frecuencia, estados, memoria y búsqueda de objetivo. La extracción requiere pruebas adicionales de los casos NOT_RUN, especialmente saturación y tiempo local; no se ha creado Perception ni modificado producción.

## F4.0-C.1.2 — GO_TARGET_MEMORY_CHARACTERIZED

Dictamen limitado: hay cobertura suficiente para diseñar una extracción **exclusiva** de almacenamiento por instancia, copia explícita de posición, consulta de presencia y limpieza, conservando llamadas, orden y políticas de cada controlador. No autoriza ni inicia F4.1 ni asegura equivalencia de comportamientos no ensayados. Los límites de geometría, escalas temporales y configuraciones siguen vigentes.

En Unity 6000.5.10f1 se compiló `Assets/Editor/EnemyAITargetMemoryClosure.cs` (`Tundra build success`, 7,67 s) y se ejecutaron solo los casos pendientes con prefabs reales y escenas temporales. Evidencia: `Evidencias/EnemyAI/F4TargetMemoryClosure.evidence.txt`. Lectura por reflexión sin escribir campos internos; seis montajes limpiaron raíces y no añadieron persistentes; restauración de escenas, activa y ejecución en segundo plano PASS.

| Caso | Basic | Ranged |
|---|---|---|
| Player inexistente en Awake; aparece después | referencia siguió nula durante 4,00 s, sin alerta ni memoria | igual durante 4,01 s |
| Ruido aislado | memoria `(2,28; 0)`; última muestra en SearchPause con memoria activa; limpieza a los 0,977 s | `(2,02; 0)`; SearchPause y limpieza a los 1,332 s |
| Última muestra antes de salida visual | a `real=10,748`, alerta y memoria activas; siguiente muestra `10,760` ambas falsas y posición cero | `23,067` activas; `23,074` ambas falsas y posición cero |
| Mismo objetivo tras salida | con obstáculo retirado, referencia original y `AlertedWithLineOfSight` a los 0,018 s | mismo estado y referencia a los 0,021 s |
| Objetivo destruido y reemplazo | tras 4 s: reemplazo Player, capa 0 y collider activo; referencia nula, no adquirido | mismo resultado |

Las duraciones de ruido son observaciones de llegada, búsqueda y pausa en estos montajes, no TTL fijo: reacción y `searchPauseTime` predeterminados son 0,15 y 0,4 s, y el recorrido depende de movimiento y geometría. El límite de 10 s del validador produce INCONCLUSIVE si no observa limpieza; no define un fallo. Las cuatro segundos para aparición/reemplazo exceden los temporizadores cortos inspeccionados y documentan la observación; la ausencia de una búsqueda periódica se fundamenta además en código, no en ese plazo. Las muestras consecutivas tienen resolución de frame; tiempos de pared y `lostSightStartedAt` del reloj local son dominios distintos.

### Diagnóstico y frontera

En `BasicEnemyAI.cs:213–225` y `RangedEnemyAI.cs:231–238` la referencia serializada, si es nula, se busca por tag en `Awake`; la búsqueda de asignaciones y de búsqueda por tag en ambos archivos no encontró otra adquisición periódica. Una referencia Unity destruida compara igual a null, pero esa comprobación no dispara una nueva búsqueda. Basic también cachea `PlayerHealth` durante Awake. La percepción y sus rangos, capas, colliders, estados y cooldowns operan sobre la referencia existente; no explican por sí solos la falta de asignación. Los sustitutos usados tenían tag, collider y capa registrados. El primer validador tenía una ventana limitada y un montaje que confundía readquisición con reenganche; esta prueba distingue identidad y percepción. La ausencia de readquisición dinámica es una **limitación arquitectónica observada**; no hay evidencia de intención de diseño ni base para declararla defecto de producción sin contrato de juego.

Datos comunes: posición `Vector2` y bandera de presencia, por instancia. Operaciones comunes candidatas: copiar posición suministrada, leer y limpiar bandera/vector; mantener semántica de fallback y orden de llamadas de cada dueño. Fuera quedan búsqueda/tag, identidad y ciclo de vida de Transform, caché de salud, visión, ruido y prioridad, selección de posición, físicas, estados, interrupciones y reloj. Los temporizadores usan `EnemyLocalClock.unscaledTime`, actualizado por el controlador y escalado por su escala local; no crear otro reloj. Riesgos: borrar prematuramente, compartir estado, cambiar momento de copia, valor cero o fallback, alterar ruido/visión, interrupciones, objetivo destruido y serialización. Deben conservarse las regresiones aquí y ampliarse para otras configuraciones antes de migrar otros controladores.

## F4.0-C.1.1 — PARTIAL_TARGET_MEMORY_CHARACTERIZED

Se añadieron escenarios de Play Mode con prefabs BasicEnemy y RangedEnemy, suelo, Player y obstáculo temporales, ruido real y lectura de campos sin modificarlos: `Assets/Editor/EnemyAITargetMemoryDynamic.cs` y su `.meta`. Unity 6000.5.10f1 compiló la versión final (`Tundra build success`, 8,96 s). Evidencias completas: `Evidencias/EnemyAI/F4TargetMemoryDynamic.evidence.txt` y `F4TargetMemoryDynamicFirst.evidence.txt` (primer montaje). No se repitieron las pruebas aisladas ni la batería general.

| Escenario | Basic | Ranged |
|---|---|---|
| Player fuera de rango al iniciar | t=0,489 s: memoria y alerta falsas | t=5,536 s: memoria y alerta falsas |
| Ruido a 3 unidades | posición recordada `(3,72; 0)`, reacción observada | `(3,52; 0)`, reacción observada |
| Entrada y visión | alerta y posición observadas; movimiento visible actualizó `(0,05; 0)` a `(0,55; 0)` | alerta y posición observadas; `(0,82; 0)` a `(1,32; 0)` |
| Oclusión breve | tras 0,15 s conservó `(0,55; 0)` y alerta; al retirar muro, marcador de pérdida volvió a infinito negativo | conservó `(1,32; 0)` y alerta; marcador también se reinició |
| Oclusión prolongada | salida observada a 0,368 s desde colocar muro; bandera falsa y vector `(0,00; 0)` | salida a 0,377 s; bandera falsa y vector `(0,00; 0)` |
| Destrucción y reemplazo | 0,2 s tras destruir: referencia nula, memoria y alerta aún activas; tras crear reemplazo y 1 s, referencia no lo apunta y memoria/alerta falsas | igual en el montaje: referencia nula durante retención; reemplazo no adquirido tras 1 s y memoria/alerta falsas |
| Limpieza | PASS: cero raíces, sin nuevos persistentes | PASS: igual; restauración de escenas, activa y background PASS |

Los intervalos de oclusión son tiempo de pared desde colocar el obstáculo hasta observar la salida, con resolución de muestreo; no miden la fecha exacta de entrada en pérdida. `t` en evidencia es `UnityEngine.Time.time`, mientras `lostSightStartedAt` procede de `EnemyLocalClock.unscaledTime`: no restarlos entre sí. Las rutas examinadas usan gracia local de 0,35 s y limpian memoria al salir de combate; esa salida no demuestra una caducidad universal para memoria por ruido u otros estados.

**Límites:** el primer montaje dejó inconclusas la readquisición de Basic y la adquisición visual de Ranged; se conserva. El segundo colocó el objetivo delante según orientación y observó alerta tras retirar el muro tanto antes como después de la salida. Los PASS etiquetados «recuperación después» no prueban una adquisición nueva: el muestreo ocurrió a 0,025/0,017 s y puede observar reenganche inmediato, sin aislar la transición completa; se reclasifica como **INCONCLUSIVE**. «Objetivo destruido» y «reemplazo observado» son observaciones, no una exigencia de readquisición; `targetNuevo=False` es el resultado, no un fallo. El montaje inicia con Player existente fuera de rango, por lo que objetivo inicialmente inexistente es **NOT_RUN**. No se registró la muestra inmediatamente anterior al instante de salida, ni se aisló la expiración de memoria de ruido o la readquisición con reemplazo durante una ventana prolongada: **NOT_RUN**. No hay evidencia de defecto de producción.

Ambos controladores copiaron posiciones visuales y de ruido, conservaron la última durante la gracia y limpiaron al salir en estos casos. Sus transiciones y tratamiento del objetivo ausente siguen siendo políticas propias; las primitivas de almacenamiento son candidatas, pero percepción, temporizadores, adquisición y decisiones de invalidación requieren permanecer ligados a cada controlador hasta completar los casos pendientes.

## Dictamen: caracterización parcial

Las primitivas de copia y limpieza están observadas para Basic y Ranged, pero el contrato temporal y de ciclo de vida no está suficientemente caracterizado. No se concluye que las políticas sean intercambiables ni se aprueba una extracción. Línea base `9cb6c775c1f2f2e8154ee177dbff2258f533b06b`; resultados históricos 124 PASS y cuatro complementarios no se suman a esta ejecución.

## Contrato observado por lectura de código

| Aspecto | Basic y Ranged | Diferencias o límites |
|---|---|---|
| Adquisición | En Awake conservan `target` serializado o buscan Player por etiqueta si es nulo. | Basic captura además `PlayerHealth`; no se ha caracterizado readquisición posterior. |
| Última posición | `lastKnownPlayerPosition` y `hasLastKnownPlayerPosition`; visión actualiza desde `target.position`, ruido puede escribir otra posición. `ClearLastKnownPlayerPosition` borra bandera y vector. | No confundir última posición con objetivo vivo; políticas de ruido y prioridades necesitan pruebas. |
| Persistencia y pérdida | En alerta visual ambos registran inicio de pérdida con `Time.unscaledTime` del reloj local; si vuelve visión reinician el marcador. Gracia `0,35 s` antes de salida de combate. | Basic entra en disengage; Ranged cancela telegraph y sale de combate. Las consecuencias exactas requieren Play Mode. |
| Expiración | Basic inicia memoria de alerta con `alertMemoryTime` serializado, por defecto `0,75 s`, y su limpieza depende además de visión, bandera y alerta; no es una caducidad universal de posición. | Ranged declara temporizador y método `StartAlertMemory`, pero no se halló llamada a ese método; no asumir la misma expiración. |
| Recuperación e invalidación | Visión puede refrescar posición y resetear pérdida; las rutas de salida limpian estado. | Basic retorna de `UpdateState` si falta target; Ranged distingue alerta visual y otros estados. Destrucción, reaparición y prioridades no se han probado. |
| Tiempo | `Time` en estas clases es alias de instancia `EnemyLocalClock`, no directamente `UnityEngine.Time`; pérdida y alerta usan su `unscaledTime`. | No se ha medido el efecto de Time Pulse ni probado pausa o escalas. |

## Prueba dirigida y límites

`Assets/Editor/EnemyAITargetMemoryCharacterization.cs` y su `.meta` son nuevos. Desde `Tools > Echo Afterlight > Enemy AI > Characterize Target Memory` crea una escena de vista previa y objetos inactivos; invoca métodos privados por reflexión, por lo que prueba las primitivas, no su integración en física. Unity 6000.5.10f1 compiló y ejecutó la versión corregida. Evidencia: `Evidencias/EnemyAI/F4TargetMemory.evidence.txt`.

| Resultado | Observación |
|---|---|
| PASS Basic | Copia `(3,25; 1,50)`, la retiene al mover objetivo, actualiza a `(8,00; 2,00)` y limpia bandera y vector. |
| PASS Ranged | Mismas operaciones y valores en prueba aislada. |
| PASS limpieza ×2 | Cero raíces de prueba por escena tras destruir objetos. |
| PASS restauración | Rutas, carga y escena activa coinciden antes y después; se cerró la escena de vista previa. No se inspeccionaron objetos persistentes globales. |
| NOT_RUN | Adquisición real, visión, ruido, pérdida y expiración en física, objetivo destruido y respawn; sin estados ni tiempos de ejecución observados para ellos. |

La primera ejecución fue INCONCLUSIVE por falta de un Collider2D concreto en el montaje; se corrigió la prueba, no producción, y se repitió. No hay FAIL en la ejecución corregida. Los valores temporales anteriores proceden del código, no de medición. La batería completa no se ejecutó.

## Posible frontera futura

La copia de posición, bandera de presencia y limpieza por instancia son candidatas a encapsulación conservadora. La adquisición, políticas de visión y ruido, selección de posición, temporizadores, transiciones y tratamiento de objetivo ausente deben permanecer en el controlador hasta disponer de pruebas de integración y comparaciones por variante. No se ha creado módulo ni modificado producción.

# F4.0-C.4 — EnemyLocalClock (cierre)

**GO_ENEMY_LOCAL_CLOCK_CHARACTERIZED**, limitado a conservar y proteger el contrato existente; no autoriza crear otro reloj ni modificar políticas. Unity 6000.5.10f1 compiló las herramientas de Editor (Tundra 26,84 s). Punto de recuperación: `9cb6c775c1f2f2e8154ee177dbff2258f533b06b`. Las secciones anteriores conservan sus propios dictámenes y alcance.

## Contrato del reloj y consumidores

`EnemyLocalClock` es una clase interna en `Assets/Scripts/Gameplay/IDamageable.cs`, con `Initialize`, `Refresh`, `SetTimeScale` y propiedades `time`, `unscaledTime`, `fixedDeltaTime`, `unscaledDeltaTime`. Cada instancia mantiene acumuladores y factor propios: `Initialize` toma los tiempos globales y conserva la escala, `Refresh` acumula el avance global multiplicado por esa escala, y `SetTimeScale` admite cero (`Mathf.Max(0, escala)`). No altera `UnityEngine.Time.timeScale`; su avance requiere llamadas del consumidor. `fixedDeltaTime` deriva del fijo global y `unscaledDeltaTime` del delta global no escalado, ambos multiplicados por la escala local.

| Controlador | Tiempo y capacidades observadas por código |
|---|---|
| BasicEnemyAI, RangedEnemyAI | Reloj por instancia; alias `Time` local. Percepción y memoria usan `unscaledTime` local; ataque y cooldown `time` local; movimiento `fixedDeltaTime` local. Implementan Time Pulse y Magnetic Pull. |
| BasicEnemyMeleeAI | Reloj local para estados y recuperación, fijo local para movimiento; velocidad Animator ajustada con la escala. Ambas interfaces. Espera de muerte `WaitForSeconds` global escalada. |
| ForestAssassinAI | Reloj local para estados/ataque y movimiento; velocidad Animator ajustada. Ambas interfaces; espera de muerte `WaitForSecondsRealtime` global real. |
| BlinkMeleeAI | Alias `Time` local: teletransporte, patrulla y cooldown con `unscaledTime`; ataque con `time`, movimiento con fijo local. Ambas interfaces. |
| BugCrawlerAI | Campo `Time` es reloj local: temporizadores `time` y movimiento fijo local. Ambas interfaces. |
| FlyingEnemyAI | Alias `Time` local para pérdida de visión y movimiento fijo; búsqueda de objetivo usa expresamente `UnityEngine.Time.unscaledTime` global. Ambas interfaces. |
| ForestArcherAI | Sin esas interfaces en el controlador: usa tiempo global para ataques y movimiento; `Destroy` diferido usa tiempo global escalado. No extrapolar a todos los componentes del prefab. |
| BurstTurretAI | Sin esas interfaces en el controlador: detección/disparos/despliegue con `Time.time` global y reintento con `Time.unscaledTime` global. |

Basic, Ranged, Blink, Flying y Bug también usan esperas `WaitForSecondsRealtime` para muerte; son dependencias globales, no relojes locales. Los eventos y velocidades de Animator y los callbacks de hitbox tienen contratos propios: no asumir que todo efecto se congela con el reloj. Los proyectiles poseen escala propia y no heredan automáticamente el reloj de su emisor.

## Evidencia dinámica y ciclo de vida

`Evidencias/EnemyAI/F4EnemyLocalClockProjectile.evidence.txt` registra PASS de inicialización, independencia y escalas 1/0,5/0,25/0/1: por ejemplo, con 0,25 avanzaron 0,076 s locales en 0,303 s de simulación, y con 0 avanzaron 0,000 en 0,305 s; tolerancia 0,04 s. Cambios consecutivos y reinicialización PASS: esta última conserva escala 0,25, con fijo local 0,005 frente a 0,020 global. Animator de Melee y Assassin: velocidades 0,5/0/1 PASS. Basic desactivado 0,257 s reales: sin Refresh no avanzó el valor consultado; tras reactivar avanzó 0,334 s y la escala se había restaurado a 1. La primera evidencia de proyectil inactivo no demuestra movimiento y no sustituye la ejecución corregida.

`Evidencias/EnemyAI/F4EnemyLocalClockPending.evidence.txt` registra los casos pendientes con prefabs reales instanciados en escena temporal. Las entradas a los estados se provocaron mediante métodos existentes por reflexión, por lo que no se acredita su activación natural:

| Caso | Resultado |
|---|---|
| Blink, telégrafo 0,150 s locales | PASS: a escala 0 permaneció pendiente tras 0,303 s reales, avance local 0; a escala 0,5 avanzó 0,054 s locales en 0,107 s de simulación no escalada y seguía pendiente; a escala 1 terminó tras 0,098 s locales restantes, posición (2, 0). |
| Melee, recuperación 1,500 s | PASS: a escala 0 permaneció en Recovery tras 0,302 s reales, avance local 0; al volver a 1 pasó a Return tras 1,506 s locales. |
| Aislamiento/restauración | PASS: Boot tenía tres raíces y cero persistentes al inicio; escena temporal quedó con cero raíces y persistentes nuevos; escena activa y configuración restauradas, background False. |

Las cifras reales y de simulación pueden divergir durante las transiciones de Editor. No se repitió la batería completa. NOT_RUN: activación integrada por entrada real del jugador, todas las combinaciones de controladores, cambios de `UnityEngine.Time.timeScale`, y ejecución dinámica de las esperas de muerte. El alcance del GO no presupone esos resultados.

## Habilidades y mínimo de escala

El proyectil activo aplicó escala 0,25 (0,480 unidades en 0,301 s reales; vida consumida 0,080) y ante entrada 0 aplicó 0,01 (0,0144 unidades y vida 0,0024 en 0,251 s). El responsable es `EnemyProjectile.SetTimePulseScale`, que limita con `Mathf.Max(0.01f, ...)`. No es límite de `EnemyLocalClock`, que permite 0; `DamageableDummy.SetTimePulseScale` tiene independientemente el mismo mínimo, por lo que tampoco es exclusivo de todos los demás componentes. Es comportamiento observado, no corrección autorizada.

Por análisis estático, `PlayerCombat` busca receptores mediante consultas físicas y `ITimePulseTarget`, distingue escalas de enemigo y proyectil y restaura 1 al salir; la duración y cooldown del pulso usan `UnityEngine.Time.unscaledTime`. Magnetic Pull filtra por collider, dirección, `IDamageable` e `IMagneticPullTarget`, con cooldown global no escalado; las cancelaciones y aceptación dependen del receptor. Los valores serializados pueden variar por prefab. EA-01 sigue pendiente de decisión: la ausencia de interfaz no demuestra por sí sola defecto ni inmunidad de todo un prefab.

## Frontera F4.4 y regresión

Conservar el reloj existente sin refactorización salvo necesidad demostrada. No trasladar al reloj políticas de percepción, estados, ataques, Animator, esperas globales, habilidades o proyectiles. Proteger inicialización/reinicialización, Refresh, independencia, 1/0,5/0,25/0/restauración, cambios consecutivos y desactivación/reactivación; contrastar temporizadores de percepción/memoria, movimiento fijo, recuperación, teletransporte y Animator de consumidores representativos. Verificar por separado el mínimo de proyectil, interfaces existentes, esperas globales y ausencia de cambios en Archer/torreta. Mantener resultados y limitaciones por caso antes y después de cualquier migración.
