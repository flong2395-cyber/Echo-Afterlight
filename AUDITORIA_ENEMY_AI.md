# Auditoría técnica de Enemy AI — Echo: Afterlight

## Registro posterior — F4.0-C.2.2

### Actualización F4.0-C.3.1 — EA-09 y EA-13

- **EA-09 P2 provisional mantenida; limitación reproducida en prueba sintética.** Assassin/Blink: `OverlapBox` y raycasts de suelo usan arrays de 16 por instancia. Con 17 solapes y obstáculo omitido, `IsPlacementClear` aceptó caja ocupada; con 24/32 también se observó. Sin obstáculo, el suelo quedó fuera del raycast diagnóstico del controlador a partir del montaje de 16 solapes más suelo y el candidato se rechazó pese a que la consulta completa sí lo detectó. El teletransporte inseguro completo no se ha demostrado y el orden/las posiciones son artificiales. Ver `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt`; frecuencia e impacto en gameplay desconocidos. Corrección independiente, no ampliar buffers en F4.3 implícitamente.
- **EA-13 P2 provisional mantenida.** La inspección resuelta de escenas encontró un solo Archer en Prologue y ningún Basic/Ranged/Assassin/Blink en las escenas vistas individualmente; alrededor de Archer se hallaron tres candidatos sólidos por AABB de 8 u, incluido el propio, y dos triggers, no hits físicos. No se observó saturación de EA-13 en gameplay; cargas aditivas o generación dinámica no se descartan. Ver `Evidencias/EnemyAI/F4SpatialSceneInventory.evidence.txt` y la reproducción artificial previa. Reevaluar prioridad con medición real; cualquier corrección será independiente.

### Actualización F4.0-C.3 — riesgos espaciales

- **EA-13 P2 provisional mantenida:** prueba adicional en Unity con colliders de prefabs Basic/Ranged alineados artificialmente y objetivo a 4 u: con seis aliados, 8 hits y objetivo incluido; con siete, 9 hits y objetivo omitido del buffer visual de 8 en ambos. Es una reproducción con recursos reales, no evidencia de densidad de una escena real. El caso acústico sigue demostrado con hijos sintéticos, no con escena representativa. Ver `Evidencias/EnemyAI/F4SpatialRepresentative.evidence.txt` y `F4SpatialStaticInventory.evidence.md`. Orden/capas pueden cambiar el resultado; impacto real desconocido. Eventual corrección requiere intervención independiente.
- **EA-02 P2:** Archer efectivamente usa `BoxCastAll` por segmentos, `RaycastAll`, `OverlapBoxAll` y array de pies; se confirma potencial de asignación, no impacto de rendimiento. Mantener perfilado previo a optimización.
- **EA-04 P3:** Basic mantiene `OverlapBoxAll` para ataque con máscara de jugador; crea array de resultados. No se ha medido GC ni se justifica sustituirlo aquí.
- **EA-09 P2:** Assassin y Blink tienen `OverlapBox` con buffer de 16 resultados por instancia; Blink comparte el suyo entre destino y ataque. No se ha ejecutado prueba >16 ni demostrado saturación en juego. Conservar como riesgo potencial y añadir prueba específica antes de extraer o cambiar política.
- **EA-12 P2:** Archer omite triggers y propios y retorna según el primer collider válido de `RaycastAll`; si no encuentra ninguno devuelve true. El orden, máscara y mezcla de colliders son parte del contrato observado; sigue pendiente cubrir aliados/capas/combinaciones, sin afirmar defecto.

**EA-13 · P2 provisional · saturación de percepción en BasicEnemyAI y RangedEnemyAI.** `Physics2D.Raycast` usa `RaycastHit2D[8]` para línea de visión (`BasicEnemyAI.cs:888–925`, `RangedEnemyAI.cs:619–656`) y `[16]` para oclusión acústica (`BasicEnemyAI.cs:788–818`, `RangedEnemyAI.cs:1020–1050`); filtra los resultados después de la consulta. En Play Mode, con múltiples colliders hijos propios interpuestos y un muro válido, el buffer visual omitió hits de objetivo/muro y produjo ausencia de visibilidad incluso sin muro; el acústico omitió el muro y devolvió ausencia de oclusión. Evidencia por número de hits y controladores: `Evidencias/EnemyAI/F4PerceptionClosure.evidence.txt` y `F4PerceptionClosureFirst.evidence.txt`. La geometría es sintética: distribución, orden y capas condicionan el resultado, y alcanzar capacidad no prueba por sí solo pérdida. Impacto y frecuencia en escenas reales desconocidos; no se confirma defecto de producción real. Investigar representatividad y límites en **F4.0-C.3**; decidir y validar cualquier corrección en una intervención independiente, nunca como optimización implícita de F4.2. Prioridad P2 revisable según impacto.

Fecha: 27 de noviembre de 2026. Alcance: inspección estática del árbol de trabajo en `01b995f60043751ce30f4598a84036311565d8b4`. Las valoraciones son juicios provisionales de código, no resultados de juego. No se modificaron scripts, escenas ni prefabs. La validación funcional completa de Forest Archer sigue pendiente.

## 1. Resumen ejecutivo

Hay nueve controladores de IA identificados mediante los GUID de scripts presentes en los prefabs, no una plataforma común única. Hay patrones reutilizables para daño, hitboxes, reloj local y proyectiles, pero también controladores extensos con percepción, movimiento, combate y presentación mezclados. Se confirma que Forest Archer no implementa las interfaces de tiempo y atracción usadas por otros controladores; si se pretende que dichas habilidades afecten a todos los enemigos, existe una brecha de integración. No se ha probado en juego. El coste con muchos enemigos no está medido; no se puede certificar estabilidad ni rendimiento sólo mediante compilación.

## 2. Inventario de enemigos y prefabs

Rutas relativas a `Assets/Prefabs/Enemies/`. «Implementado» significa que existe código y referencia de prefab, no que su funcionamiento haya sido validado.

| Prefab | IA real | Dependencias directas observadas | Estado |
|---|---|---|---|
| Melee/BasicEnemy | BasicEnemyAI | DamageableDummy, EnemyContactDamage, EnemyAlertIndicator | Implementado |
| Melee/BasicEnemy_Melee, BasicEnemy_Melee_Champes, BasicEnemy_Plant | BasicEnemyMeleeAI | DamageableDummy, BasicEnemyMeleeAnimationRelay, MeleeWeaponHitbox, EnemyAlertIndicator | Tres variantes configuradas por prefab |
| Melee/BasicEnemy_ForestAssassin | ForestAssassinAI | DamageableDummy, ForestAssassinAnimationRelay, MeleeWeaponHitbox | Independiente |
| Melee/BlinkMelee | BlinkMeleeAI | DamageableDummy, EnemyContactDamage | Independiente |
| Melee/BugCrawler | BugCrawlerAI | DamageableDummy, EnemyContactDamage | Independiente, locomoción sobre superficies |
| Flying/FlyingEnemy, FlyingEnemy02, FlyingEnemy03 | FlyingEnemyAI | DamageableDummy, EnemyContactDamage, EnemyAlertIndicator | Tres variantes del mismo controlador |
| Ranged/RangedEnemy, RangedEnemy_Triple | RangedEnemyAI | DamageableDummy, EnemyContactDamage, EnemyAlertIndicator, EnemyProjectile | Dos configuraciones del mismo controlador |
| Ranged/BasicEnemy_ForestArcher | ForestArcherAI | DamageableDummy, ForestArcherAnimationRelay, EnemyProjectile | Independiente; validación funcional pendiente |
| Ranged/BurstTurret | BurstTurretAI | EnemyProjectile | Torreta independiente; el prefab no referencia DamageableDummy |

`EnemyProjectile`, `ForestProjectile` y `ForestArcherProjectile` son prefabs de proyectil con EnemyProjectile, no controladores de enemigos. No se identificó un controlador o prefab de boss/élite en este inventario; no se descarta contenido no representado por prefabs en `Assets/Prefabs/Enemies`.

## 3. Controladores y comportamiento

Rutas de código: `Assets/Scripts/Gameplay/`. Los números remiten a líneas de la versión auditada. Los estados de combate auxiliares pueden representarse mediante banderas y temporizadores, además de los enums.

| Controlador | Estados y movimiento | Percepción, ataque y presentación | Parámetros y observaciones |
|---|---|---|---|
| BasicEnemyAI:20 | Patrol, Chase, Stop, Disengage; desplazamiento horizontal y comprobaciones de pared/suelo | Detección direccional, visión y ruido, memoria/búsqueda; ataque por área con anticipación y recuperación; Animator y visual de ataque | Rangos, velocidades, tiempos y máscaras en Inspector; lógica compleja combinada en una clase |
| BasicEnemyMeleeAI:9 | Idle, Patrol, Chase, Attack, Recovery, Return, Hurt, Death; movimiento horizontal | Objetivo, persecución, hitbox por eventos de animación y temporizadores de respaldo; relay en visual | Velocidades, rangos, intervalos, ventanas y referencias serializadas; tres prefabs comparten código |
| ForestAssassinAI:10 | Idle, Patrol, Chase, Blink, Attack, Recovery, Hurt, Death; recorrido horizontal y destino de blink comprobado | Hitbox activada por evento, cierre por tiempo y recuperación; relay y Animator | Distancias, máscara, tiempos y blink configurables; buffers de colisión reutilizados |
| ForestArcherAI:8 | Idle, Attack, BackJump, Recovery, Hurt, Death; cinemático y salto dinámico balístico | Búsqueda por etiqueta, distancia horizontal y línea de tiro; evento de disparo, proyectil y Animator | Rangos, tiempo de disparo y salto, máscara, referencias configurables; sin patrulla ni navegación entre plataformas |
| RangedEnemyAI:15 | Estados visuales Idle1, Idle2, Walk, Attack; patrulla, alerta, combate y retirada mediante banderas | Visión, ruido y memoria; proyectiles simples o ráfagas, telegraph, cancelación y animación | Extenso conjunto de rangos, tiempos y configuraciones de ráfaga; enum es visual, no FSM completa |
| FlyingEnemyAI:14 | Patrol, Chase, ReturnToPatrol; vuelo | Adquiere objetivo y persigue; daño de contacto en componente separado | Velocidades y distancias serializadas; tres prefabs comparten implementación |
| BlinkMeleeAI:14 | Patrol, Combat, con teleport y ataque temporizados | Detecta objetivo; busca posiciones seguras y usa ataque con anticipación y área | Máscaras, rango, temporización, elección de destino configurables |
| BugCrawlerAI:12 | Moving, Stopped; adherencia y búsqueda de superficie | No requiere persecución como mecánica básica; daño por contacto | Velocidad, distancias de sondas y pausas; búsqueda de 16 direcciones definida en línea 18 |
| BurstTurretAI:14 | Retracted, Deploying, Burst, Waiting, Retracting; despliegue de montura | Visión a intervalos, rangos de activación/pérdida y proyectiles; presentación de despliegue | Cadencia, cantidad, detección, rango, posición configurables; no se infiere destructibilidad |

La ausencia de salto entre plataformas, memoria, evasión o persecución en una variante no es por sí sola un fallo: depende de su diseño. Las prioridades exactas y la accesibilidad de todas las transiciones deben comprobarse con escenarios de juego; no se han demostrado ciclos infinitos ni ataques duplicados. Las condiciones de borde de salto, detección y pérdida de objetivo merecen pruebas dirigidas.

## 4. Mapa de dependencias

`Prefab → AI → DamageableDummy → Damaged/Died`; según variante, `AI → relay de animación → AI → MeleeWeaponHitbox → PlayerHealth`, o `AI → EnemyProjectile → PlayerHealth`. `EnemyContactDamage` cubre contacto en prefabs que lo incorporan. `EssencePowerAbility.cs:421` consume `EssenceReward`; debe validarse en ejecución la concesión una vez por muerte y reaparición. `EnemyLocalClock` y las interfaces `IMagneticPullTarget`/`ITimePulseTarget` se utilizan en varios controladores, pero no en Archer ni torre­ta. Las dependencias se constataron por GUID y código, no mediante instancias de escena.

## 5. Arquitectura actual

Coexisten FSM explícitas y estados implícitos. `BasicEnemyAI` y `RangedEnemyAI` contienen percepción, ruido, búsqueda, locomoción, ataque y presentación; sus archivos superan ampliamente el tamaño de un componente de responsabilidad única. `ForestAssassinAI` combina movimiento, búsqueda de destino, blink, ataque y reacción. Existe inversión de dependencia parcial por interfaces de daño y habilidades, pero muchos componentes conocen tipos concretos de jugador, física, Animator y escena. Inspector facilita variantes, aunque dispersa parámetros y permite combinaciones no validadas. Las clases selladas y los flujos propios dificultan extender por herencia; composición e interfaces pequeñas serían más adecuadas.

No es prudente proyectar decenas de enemigos nuevos duplicando controladores completos: crecen el coste de cambios cruzados y las diferencias semánticas. No se requiere reescribirlos para estabilizar el proyecto. Configuraciones ScriptableObject pueden compartir ajustes inmutables por arquetipo, dejando estado mutable por instancia y manteniendo overrides existentes durante migración.

## 6. Evaluación individual

Escala 0–10, heurística estática; A arquitectura, E estabilidad estimada, I decisiones, P rendimiento estimado, S escalabilidad, M mantenimiento, C combate, R reutilización. Media aritmética de ocho criterios; no equivale a medición ni garantiza estabilidad. Todas las variantes del mismo controlador reciben la misma puntuación por falta de pruebas comparativas de configuración.

| IA / enemigos | A | E | I | P | S | M | C | R | Media | Evidencia principal |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| BasicEnemy | 4 | 5 | 7 | 5 | 4 | 3 | 6 | 4 | 4,75 | percepción y búsqueda completas, responsabilidades acumuladas y OverlapBoxAll :1473 |
| BasicEnemyMelee / Melee, Champes, Plant | 6 | 5 | 6 | 6 | 6 | 6 | 6 | 7 | 6,00 | estados explícitos :9 y hitbox reutilizada :237; integración sin probar |
| ForestAssassin | 5 | 5 | 7 | 6 | 5 | 5 | 6 | 4 | 5,38 | blink con colocación :484 y eventos :226; muchas responsabilidades |
| ForestArcher | 4 | 3 | 5 | 3 | 3 | 4 | 4 | 3 | 3,63 | salto/tiro específicos, All en bucles :230–284; habilidades sin interfaces y pruebas pendientes |
| Ranged / normal, Triple | 4 | 5 | 7 | 5 | 4 | 3 | 6 | 5 | 4,88 | percepción/ráfaga configurables :674–826, clase extensa |
| Flying / 01, 02, 03 | 6 | 5 | 4 | 6 | 6 | 6 | 4 | 7 | 5,50 | tres estados :14 y reutilización por variantes; combate de contacto |
| BlinkMelee | 5 | 5 | 6 | 6 | 5 | 5 | 5 | 4 | 5,13 | dos estados :14, teleport y ataque :645–747; buffer fijo :79 |
| BugCrawler | 6 | 5 | 3 | 5 | 5 | 6 | 4 | 6 | 5,00 | locomoción específica :12, sondas múltiples y contacto |
| BurstTurret | 6 | 5 | 4 | 6 | 6 | 6 | 5 | 6 | 5,50 | FSM :14 y detección espaciada :229; disparos por instanciación :276 |

## 7. Incidencias confirmadas por código

Confirmado significa que la estructura existe; su gravedad de juego depende del diseño y de pruebas.

| ID/prioridad | Ubicación y afectados | Evidencia, causa y consecuencia | Propuesta; riesgo/dependencias/esfuerzo |
|---|---|---|---|
| EA-01 P2 | ForestArcherAI.cs:6, 88, 309; Archer | No implementa `ITimePulseTarget` ni `IMagneticPullTarget`, usa `Time.time`; otros controladores sí implementan las interfaces. La integración de habilidades no es equivalente; no se ha probado si el diseño lo exige. | Acordar contrato y reproducir habilidades; adaptar gradualmente si procede. Riesgo medio, depende de DamageableDummy/Animator; 1–2 días. |
| EA-02 P2 | ForestArcherAI.cs:209–254; Archer | Cada candidato evalúa hasta 24 segmentos con `BoxCastAll`; además `RaycastAll`, `OverlapBoxAll` y `new[]` crean resultados/arreglos. Riesgo de asignaciones repetidas al intentar saltar, no coste medido. | Medir; luego buffers reutilizables y límite de reintentos. Riesgo medio por cambios en colisiones; depende de máscaras y física; 1–3 días. |
| EA-03 P2 | ForestAssassinAI.cs:226, 345; Assassin | La apertura depende del Animation Event; el temporizador sólo cierra o termina. Un clip sin evento puede completar un ataque sin hitbox. El clip actual contiene el evento; es fragilidad de configuración, no fallo reproducido. | Validar clips y relay al importar o añadir fallback acordado. Riesgo medio en sincronización; Animator/clip; 0,5–2 días. |
| EA-04 P3 | BasicEnemyAI.cs:1473; BasicEnemy | `OverlapBoxAll` devuelve arreglo en ataque; asignación potencial por consulta. | Medir y considerar buffer reutilizable con tratamiento de saturación; riesgo bajo, física; 0,5–1 día. |
| EA-05 P3 | EnemyProjectile.cs:79, 88, 148; Ranged, Archer, Turret | Destrucción por vida/impacto y creación en AI: gestión por instancia, sin pooling en estas rutas. Coste depende de cadencia y población. | Perfilar antes de pool; reiniciar estado, colisiones y reloj al reutilizar. Riesgo medio, proyectiles y respawn; 2–4 días. |
| EA-06 P2 | BasicEnemyAI.cs:20; RangedEnemyAI.cs:272; ambos | La lógica de percepción, alerta, movimiento y combate está repartida en clases grandes y estados/flags; cambios futuros requieren coordinar invariantes. Es deuda confirmada, no bug observado. | Extraer sensores y pruebas de contrato sin cambiar comportamiento; riesgo medio/alto, percepción y tiempos; 3–8 días por migración. |

No se identificó un P0 o P1 demostrado mediante reproducción. Esto no demuestra su ausencia.

## 8. Riesgos potenciales y pruebas propuestas

| ID/prioridad | Ubicación/afectados | Riesgo y evidencia | Mitigación, riesgo, dependencias y esfuerzo |
|---|---|---|---|
| EA-07 P2 | ForestArcherAI.cs:91–108, 259–263, 309; Archer | Si recibe daño en el aire, la salida de `airborneHurt` exige terminar knockback y detectar suelo; caída sin suelo compatible podría dejarlo en ese estado. Hipótesis, no reproducida. | Probar borde, máscara, plataformas y knockback; diseñar timeout seguro sólo si se confirma. Riesgo medio; física/daño; 1–2 días. |
| EA-08 P2 | ForestArcherAI.cs:165–175; Archer | El disparo sólo sucede con evento y condiciones de distancia/visión; cancelaciones cerca del umbral o evento ausente pueden producir ataques visuales sin disparo. Parte puede ser diseño. | Pruebas de cruce de rango, interrupción y evento; riesgo medio, animación; 1–2 días. |
| EA-09 P2 | ForestAssassinAI.cs:87, 578; BlinkMeleeAI.cs:79, 581 | Buffers de 16 solapes pueden saturarse en geometría densa y ocultar resultados; no se ha verificado si las consultas detectan saturación en todos los caminos. | Prueba con >16 colisionadores y política de saturación; riesgo medio, física; 1–2 días. |
| EA-10 P2 | RangedEnemyAI.cs:1379–1427; Ranged | Espera al estado y ciclo del Animator; controlador o transición mal configurados pueden prolongar idle. No se ha reproducido. | Prueba con estados ausentes, Animator desactivado y transiciones; timeout diagnóstico si procede. Riesgo bajo/medio; Animator; 1–2 días. |
| EA-11 P3 | ForestArcherAI.cs:302–304; FlyingEnemyAI.cs:442; BurstTurretAI.cs:343–355 | Búsquedas globales por etiqueta al perder objetivo; coste y comportamiento con varios jugadores dependen de escena. | Perfil y proveedor de objetivo compartido si escala lo justifica; riesgo medio en ciclos de vida; 1–3 días. |
| EA-12 P2 | ForestArcherAI.cs:284–287; Archer | Primera colisión válida determina línea de tiro; máscaras, objetos intermedios y geometría determinan bloqueo. No se evaluaron todas las capas. | Pruebas con aliados, suelo, triggers y múltiples colliders; riesgo bajo, configuración; 0,5–1 día. |

Escenarios prioritarios: muerte y daño durante windup, frame activo, recovery y salto; múltiples colliders de jugador; pérdida/reaparición de objetivo; paredes y bordes; contacto con inmunidad; pausas y habilidades de Echo; eventos duplicados o ausentes; reaparición y recompensa. `MeleeWeaponHitbox.cs:32–83` usa un HashSet por ventana y `TryTakeDamage`, lo que reduce duplicados dentro de una activación; no prueba todos los caminos de daño ni múltiples activaciones. Assassin y Archer hacen guardas de estado/evento. No hay evidencia para declarar ataques inevitables o injustos sin medir ventanas en juego.

## 9. Rendimiento

Basic, Blink, Flying, Bug y controladores melee/Assassin combinan Update y FixedUpdate; Ranged también LateUpdate; Archer usa FixedUpdate; torreta usa Update. No se ha medido Unity Profiler ni GC. Las consultas `All` de Archer y Basic asignan arreglos; otras rutas usan buffers (por ejemplo Assassin :87 y torreta :44). La torreta limita detección por intervalo (:229–236). Existen búsquedas globales cuando no hay objetivo y creación/destrucción de proyectiles. Las corrutinas de muerte/reaparición se encuentran, por ejemplo, en BasicEnemyAI:557 y Assassin:683. No se ha demostrado un sistema general de suspensión por distancia o cámara.

| Activos | Evaluación teórica, sin métricas |
|---:|---|
| 10 | Punto inicial de perfilado en una escena representativa; no se garantiza presupuesto. |
| 25 | Revisar concurrencia de raycasts y ráfagas, especialmente Archer. |
| 50 | La suma de decisiones, física, Animator y proyectiles puede ser significativa; medir CPU y asignaciones. |
| 100 | Riesgo alto de acumulación; no afirmar viabilidad sin profiler en hardware objetivo. |

Medir mediana y percentiles de tiempo de frame, marcadores de física/scripts, GC por frame, cantidad de consultas y objetos activos, con configuraciones y cámara reproducibles. No hay cifras reales en esta auditoría.

## 10. Código duplicado

Basic y Ranged repiten visión, sospecha, ruido, memoria, búsqueda y retirada (`BasicEnemyAI.cs:596–929`, `RangedEnemyAI.cs:619–660, 960–1098`). Blink y Assassin repiten búsqueda de colocación y exclusión de colisionadores (`BlinkMeleeAI.cs:544–628`, `ForestAssassinAI.cs:524–613`). Los controles de suelo y pared se repiten entre enemigos terrestres. Son candidatos de extracción después de pruebas de equivalencia, no prueba de que cada variante tenga la misma semántica.

## 11. Sistemas que conviene conservar

DamageableDummy y su contrato de eventos; EnemyProjectile y sus reglas de daño; MeleeWeaponHitbox y su deduplicación; relays de animación; EnemyLocalClock e interfaces de habilidades; geometría de Blink/Assassin y locomoción de BugCrawler. Conservar identidad y serialización de prefabs durante cualquier migración.

## 12. Mejoras recomendadas

Contratos de interrupción y reanudación; instrumentación de transiciones y causas; validación de referencias/eventos; pruebas de integración de habilidades y recompensas; sensores y filtros comunes con políticas configurables; límites y detección de saturación de buffers; métricas reales antes de optimizar. Evitar un comportamiento universal que elimine particularidades de la torreta, vuelo o adherencia.

## 13. Arquitectura Enemy AI 2.0 recomendada

`EnemyBrain` ligero coordina `EnemySensors`, `EnemyMemory`, `EnemyMotor` y `EnemyCombat` mediante interfaces; `EnemyStateMachine` representa fases y prioridades con entradas/salidas explícitas. `EnemyConfig` como ScriptableObject almacena valores compartidos, no estado vivo. La percepción puede compartir filtros y presupuesto, conservando reglas por arquetipo. `EnemyDecision` es opcional, no una capa obligatoria para una torreta. Una FSM plana es suficiente para la mayoría; HFSM sólo cuando estados anidados y transiciones de interrupción justifiquen complejidad. Utility AI y táctica de grupo quedan como opciones futuras, no requisitos actuales. AI LOD sólo tras perfilar, conservando semántica de daño, tiempo y reactivación fuera de cámara.

## 14. Plan incremental y retrocompatible

1. Registrar comportamiento actual con escenarios reproducibles y medir rendimiento; fijar contratos de daño, habilidades y eventos.
2. Extraer sensores y consulta de suelo con adaptadores para controladores existentes, manteniendo serialización y parámetros.
3. Incorporar configuración compartida opcional y validar overrides por prefab; migrar una variante a la vez.
4. Unificar interrupciones/combate detrás de interfaces, contrastar animaciones, cooldown y daño con pruebas de regresión.
5. Sólo con evidencia de coste, implementar LOD y pooling; comparar escenas y perfiles antes/después. Mantener ruta anterior hasta verificar equivalencia y permitir reversión.

## 15. Prioridades

Primero reproducir EA-01, EA-07 y EA-08 y validar la integración de habilidades de Archer; comprobar EA-03 y la saturación EA-09. Después perfilar EA-02/04/05 y controlar la espera EA-10. Extraer duplicación EA-06 sólo con pruebas que protejan comportamiento. Las prioridades son riesgo sugerido, no una afirmación de severidad observada en juego.

## 16. Pruebas ejecutadas y resultados

- Git al inicio: HEAD `01b995f60043751ce30f4598a84036311565d8b4`; seis archivos no rastreados de validadores Champes, ForestAssassin y Plant, incluidos sus `.meta`.
- Inventario mediante GUID reales de scripts en prefabs y lectura estática de código/eventos: resultados en secciones 2–4.
- Compilación: no ejecutada durante esta auditoría. En la sesión anterior Unity registró `Tundra build success`; no es una compilación nueva.
- Play Mode, pruebas funcionales y Unity Profiler: no ejecutados. Las puntuaciones, escenarios y riesgos no equivalen a resultados de estas pruebas.
- Git después: consultar `git status --short`; se espera el informe nuevo además de los seis archivos preexistentes. Ningún archivo preexistente se ha modificado intencionadamente.

## 17. Limitaciones

Auditoría estática parcial de dependencias directas, sin ejecutar Unity ni recorrer todas las instancias y overrides de escena; no se puede asegurar equivalencia de configuración de variantes, ausencia de estados inalcanzables, integridad de todos los clips ni efectos reales de habilidades. El inventario se limita a prefabs de enemigos encontrados y controladores referenciados: no descarta objetos generados dinámicamente ni contenido fuera de esas rutas. Puntuaciones de estabilidad y combate reflejan riesgo observable, no pruebas empíricas. Estimaciones de esfuerzo son orientativas.

## 18. Conclusión técnica

La base actual admite variantes configurables y dispone de piezas compartidas útiles. La principal limitación para escalar es la duplicación de percepción y la mezcla de responsabilidades, junto con contratos de habilidades no uniformes. La ruta de menor riesgo es instrumentar y probar primero, conservar comportamientos específicos y extraer capacidades incrementales; ninguna sustitución completa queda justificada sin evidencia funcional y perfiles.

## Seguimiento F4.0-C.4 — contrato temporal

EA-01 permanece pendiente de aprobación; la ausencia de interfaz en ForestArcherAI y BurstTurretAI no se clasifica por sí sola como defecto. Riesgo de regresión temporal: siete controladores tienen reloj local, pero hay esperas globales y Flying usa tiempo global no escalado para buscar objetivo. El proyectil limita escala a 0,01 y `DamageableDummy` aplica el mismo mínimo por separado; el reloj local permite 0. No se modifica ninguno. Evidencia y cobertura limitada en `ENEMY_AI_F4_CHARACTERIZATION.md` y `Evidencias/EnemyAI/F4EnemyLocalClock*.evidence.txt`. EA-09 y EA-13 conservan sus dictámenes anteriores.

## Vigencia F4.0-D.1

Las actualizaciones F4.0-C posteriores reemplazan las afirmaciones históricas de cobertura pendiente cuando expresamente las resuelven: EA-09 fue reproducido con geometría sintética y conserva P2 provisional; su incidencia en gameplay sigue sin demostrarse. Las observaciones y prioridades anteriores se mantienen como registro de su fecha. EA-01 sigue pendiente de decisión; EA-09 y EA-13 requieren correcciones independientes. Ver `ENEMY_AI_F4_READINESS_REPORT.md`.

### Seguimiento F4.4-C

EA-01: decisión de diseño pendiente. EA-02: optimización pendiente de perfilado. EA-03: dependencia del evento de apertura e incertidumbre causal residual de Recovery; aceptación arquitectónica condicionada GO_F4_4_B_CONDITIONAL_CLOSEOUT, sin resolver la incidencia. EA-09 y EA-13: P2 provisional, sin cambio. Detalle y límites: ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md.

### EA-14 — configuración visual de Ranged estándar · P2 provisional · pendiente

`RangedEnemy.prefab` contiene SpriteRenderer hijo, pero el controlador no tiene `visualRenderer` ni `visualAnimator` serializados y `Awake` no los asigna; Triple sí enlaza ambos. En F4.5-B.1.2 el sprite estándar permaneció sin flip al cambiar facing. Posible defecto de configuración, **UNKNOWN_ORIGIN**; intención y efecto en gameplay no demostrados. No se asignaron referencias ni se modificó producción. Evidencia y cierre condicionado del giro en `ENEMY_AI_F4_LOCOMOTION_REPORT.md`; investigar independientemente antes de decidir corrección.
