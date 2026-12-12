# F5.1 — plan de profiling propuesto, NO EJECUTADO

## F5.0.4 — diseño operativo consolidado

Fuente: `ENEMY_AI_F5_PERFORMANCE_AUDIT.md` F5.0.3. Configuración serializada inspeccionada: Unity 6000.5.10f1; `ProjectSettings/TimeManager.asset:6–8`: Fixed Timestep 0,02 s (50 Hz nominal con escala global 1), Maximum Allowed Timestep 0,33333334 s y escala global 1. `Physics2DSettings.asset:9–10,41–45`: iteraciones velocidad 8/posición 3, SimulationMode 0, queriesHitTriggers 1, queriesStartInColliders 1, reutilización de callbacks 1. Registrar modo y pasos efectivos; no inferir mediciones. `QualitySettings.asset`: calidad serializada actual 0 y VSync 0 en ese nivel, otros niveles VSync 1; runtime/plataforma pueden diferir. No modificar configuración; si VSync, límite o plataforma impiden evaluar 120, consignar LIMITADO. FPS de render y frecuencia física son distintos.

**Antes del primer escenario:** autorización separada para crear infraestructura, escenarios, instrumentación, ejecutar y construir; F4.8 sigue pendiente para F7. La infraestructura independiente necesaria aún no está acreditada. Diseñarla con escena temporal aislada, identificador único y registro de propiedad por objeto, inventario de escenas/objetos y configuración previos, hashes de Prologue, exclusiones y assets. No abrir/guardar Prologue ni sobrescribir originales. Validar después con autorización futura aislamiento, limpieza normal, interrupción y excepción; restaurar configuración, cerrar solo escenarios propios y contrastar inventario/hashes. Objeto ambiguo, escena sucia ajena, cambios concurrentes, hash discrepante, limpieza o restauración fallida: BLOCKED, conservar evidencia y no borrar ni continuar. No usar ni reactivar infraestructura híbrida suspendida ni eludir validadores.

**Matriz de cargas:** cada prefab a N=0, 1, 10, 25, 50, 100; N=0 es control con escena y estímulos equivalentes. Hasta caracterizar gameplay, 25/50/100 son estrés sintético, no densidades representativas acreditadas. Registrar disposición, semilla, geometría, número de colliders, estados y estímulos. Separar cada prefab y mezclas con composición fija.

| Familia / prefabs | Escenarios aplicables |
|---|---|
| BasicEnemyAI / BasicEnemy | patrulla, visión/ruido, persecución, ataque/Recovery, pérdida, daño/respawn, escala 0; EA-04/13 |
| BasicEnemyMeleeAI / BasicEnemy_Melee, BasicEnemy_Melee_Champes, BasicEnemy_Plant | Idle/patrulla, Chase, ataque/hitbox/Recovery, daño/respawn, escala 0; Idle2 solo Plant |
| ForestAssassinAI / BasicEnemy_ForestAssassin | Idle con predicción, Chase, Blink libre/ocupado, ataque/Recovery, daño/respawn, escala 0 y saturación |
| BlinkMeleeAI / BlinkMelee | patrulla con búsqueda fallida, combate/teleport, ataque, daño/respawn, escala 0 y saturación |
| BugCrawlerAI / BugCrawler | adhesión/esquinas, obstáculo móvil, reenganche, contacto, daño/respawn, escala 0; crecimiento de lista |
| FlyingEnemyAI / FlyingEnemy, FlyingEnemy02, FlyingEnemy03 | patrulla, Chase, pérdida/retorno, contacto, daño/respawn, escala 0 |
| RangedEnemyAI / RangedEnemy, RangedEnemy_Triple | patrulla, visión y ruido simultáneos con Basic, ráfagas, pérdida, daño/respawn, escala 0, EA-13 |
| ForestArcherAI / BasicEnemy_ForestArcher | BackJump libre/bloqueado, aterrizaje, tiro, daño/muerte; sin imponer interfaz temporal inexistente |
| BurstTurretAI / BurstTurret | retraída, detección, despliegue, ráfagas aisladas/sincronizadas, espera/retirada; sin imponer muerte o escala local inexistentes |

Escenarios EA-09/13 bajo/en/sobre capacidad documentan resultados y colliders; buffer lleno no demuestra omisión. Proyectiles individuales y ráfagas registran activos, impactos y vida; contacto/hitbox separan intentos y daño aceptado. Mezcla de gameplay requiere evidencia futura; mezcla de estrés declara composición de los 14 prefabs.

| Métrica | Fuente prevista y restricciones |
|---|---|
| Frame Time, Main/Render Thread, Scripts, Animator, GC Alloc y GC | CPU Profiler Timeline/Hierarchy y marcadores disponibles; bytes/frame y por muestra, frecuencia y duración de colecciones. Verificar soporte de cada marcador por versión/plataforma. |
| GPU Frame Time | GPU Profiler o herramienta de plataforma si soportada; si no, NOT_AVAILABLE. |
| Physics2D, pasos y consultas | módulo Physics2D y CPU disponibles; conteos por tipo/consumidor, hits y ocupación por buffer requieren instrumentación adicional si no están expuestos. |
| Instantiate/Destroy y proyectiles activos | marcadores de coste cuando disponibles; conteo/atribución/vida mediante instrumentación adicional si falta. |
| Colisión, hitbox, daño aceptado y búsquedas globales | frecuencia por controlador requiere contadores adicionales; no inferirla del coste agregado. |

Instrumentación futura requiere autorización, propiedad aislada y validación de overhead encendida/apagada en escenario idéntico. Si invalida comparación, captura inválida. No implementar ahora. Deep Profile desactivado en baseline; call stacks y Deep Profile solo en captura diagnóstica separada. Registrar hardware, SO, Unity, backend, resolución, calidad, refresco, VSync, límites, fixed timestep, física, commit, profiler y carga externa. Editor y Development Build se informan por separado; GPU no disponible se marca explícitamente.

En cada repetición calcular P50/P95/P99, media y máximo observado de frame time, número de frames, GC Alloc/frame, frecuencia y duración de GC y pasos físicos; preservar crudos y dispersión entre repeticiones. Los 30 s de warm-up, 60 s de captura y mínimo 3 repeticiones propuestos abajo permiten estabilización, observar varios ciclos y variación, pero no garantizan significación. Si faltan eventos representativos o hay deriva, extender con criterio fijado antes o marcar INCONCLUSIVE. Fijar tolerancias de estabilidad antes de medición basándose en piloto autorizado; sin ellas no declarar estabilidad. Invalidar captura con pérdida de muestras, estado/configuración no previsto, warm-up insuficiente, contaminación, restauración fallida o estado objetivo no alcanzado. Registrar causa; comparar baseline/candidato en igual plataforma/configuración con repeticiones intercaladas. Sin mediciones no se asigna presupuesto definitivo de IA.

Objetivo provisional de evaluación: **120 FPS = 8,33 ms/frame**; registrar además referencia comparativa **60 FPS = 16,67 ms/frame**. Son referencias de frame completo, no presupuestos definitivos de subsistemas ni promesa de rendimiento. Mantener resolución, VSync, límite y plataforma controlados y explícitos; comparar distribuciones, pasos fijos y carga equivalente.

Matriz mínima: Archer BackJump libre, bloqueado y aterrizaje; Basic y Ranged simultáneos con visión y ruido; densidad bajo/en/sobre capacidad para EA-09/13; teleport Blink/Assassin con destino libre/ocupado y soporte; proyectiles individuales y ráfagas con número vivo conocido; Flying en patrulla y persecución; terrestres en suelo, bordes y obstáculos; mezcla fija de familias. Para cada caso registrar colocación, semilla, número de colliders, estados y frecuencia de eventos, capturar conteos si instrumentación independiente autorizada lo permite y comparar por repetición y por P50/P95/P99. Parámetros no reproducibles o caminos no observados se anotan como INCONCLUSIVE. Los resultados Editor y Development Build se mantienen separados.

Precondición: autorización independiente y aislamiento; F4.8 sigue pendiente para F7. No emplear el coordinador híbrido suspendido ni alterar validadores o sus barreras. Diseñar y revisar un escenario temporal independiente fuera de Prologue y de las exclusiones; registrar inventario y hashes antes/después, no sobrescribir assets existentes, cerrar y limpiar únicamente recursos cuya propiedad esté demostrada. Ante ambigüedad, detener y conservar evidencia. La creación del escenario, instrumentación y build requieren su propia autorización y revisión.

## Protocolo reproducible

1. Registrar commit, hardware, SO, Unity, backend, plataforma, resolución, VSync, límite FPS, fixed timestep, física, capas, proyecto y configuración; registrar si Deep Profile o call stacks están activados. Fijar objetivo, semillas cuando sea posible, geometría, cámara, IA activa, condiciones de daño, masks, número y posiciones de colliders y prefabs. Evitar otras cargas y registrar cualquier cambio.
2. Para cada uno de nueve controladores y variantes pertinentes, escenarios N=1, 10, 25, 50, 100: inactivo sin target, adquisición/pérdida, patrulla o estado equivalente, combate sostenido, obstáculos densos, muerte/respawn cuando aplique, escala temporal normal y pausas aplicables. Separar familias y luego mezcla representativa; registrar explícitamente estados y pasos físicos. Para Archer incluir salto aceptado/rechazado, trayectoria bloqueada y tiro; para Assassin/Blink destino y saturación; Basic/Ranged visión y ruido; Crawler superficies; Flying vuelo; Turret ráfagas.
3. Medir aparte ráfagas Ranged estándar/Triple, Archer y torreta con número de proyectiles activos registrado por muestra; definir carga y duración, impactos y vida. Contrastar aire libre frente a colisiones sin cambiar contratos. Para EA-09/13 registrar ocupación y frecuencia de saturación, pero no deducir ausencia de truncamiento de una muestra sin hit: instrumentación futura debe respetar límites y distinguir consulta diagnóstica de producción.
4. Por escenario: 30 s de warm-up, 60 s de captura, al menos 3 repeticiones independientes y orden alternado; fijar de antemano si estabilidad exige más. Guardar capturas crudas, marcador temporal, conteo de entidades y configuración. Reiniciar escenario entre repeticiones y comprobar restauración. Si no puede reproducirse o aislarse, registrar NOT_RUN/INCONCLUSIVE, no fabricar datos.

## Métricas y comparación

Profiler CPU Timeline/Hierarchy: tiempo de hilo principal y workers, scripts por controlador y callback, fixed steps por frame, física y creación/destrucción. GC Alloc bytes/frame y por muestra/call stack cuando disponible; memoria y frecuencia de colecciones. Physics2D: tiempo de simulación y consultas, cantidad y tipo de queries/hits cuando el contador o instrumentación autorizada lo permitan. Registrar `Instantiate`/`Destroy`, proyectiles vivos, frecuencia de disparo y estados, frame time y P50/P95/P99 calculados sobre muestras por frame; indicar número de frames, agregación por repetición y variación. No inferir recuentos de consultas de tiempos. Capturar trazas de asignación en pasada separada si su sobrecoste altera resultados.

Editor Play Mode aporta diagnóstico y call stacks, no se extrapola directamente a jugador. Development Build en dispositivo/plataforma representativa con Autoconnect Profiler o conexión controlada, mismas condiciones y capturas; documentar overhead del profiler y comparar además con profiler desconectado cuando sea posible. Deep Profile solo para localizar rutas en pasada separada y rotulada, nunca compararlo directamente con captura normal. P50/P95/P99 se calculan por ejecución, sin mezclar escenarios ni ocultar outliers; comparar baseline y candidato con configuración idéntica y repeticiones intercaladas. Sin muestras suficientes, no atribuir mejora. Diferencias en comportamiento invalidan la comparación, aunque el tiempo mejore.

Toda propuesta posterior debe conservar y comprobar eventos de animación, selección de hits, máscaras, orden, ruido y visión, escalas locales/globales, daño y ciclo de vida, así como seguridad de escenarios; pruebas dirigidas no sustituyen F7. Este plan no inicia Unity, build, profiling ni pruebas.

## F5.1.2-A — contrato de instrumentación

Consultar `ENEMY_AI_F5_PROFILING_INSTRUMENTATION_DESIGN.md`: diseño con recorder nativo de simulación Physics2D demostrado; ámbito y correspondencia de muestras pendientes de F5.1.3; no autoriza implementación ni ejecución.

