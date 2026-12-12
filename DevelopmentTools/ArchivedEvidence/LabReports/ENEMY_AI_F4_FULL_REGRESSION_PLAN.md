# F4.8-A — Preparación estática de regresión integral

## F4.8-A.1.3.6 — validación real pendiente

La repetición llegó a ejecutar BugCrawler: primer movimiento PASS y frontera `NextBugCase` bloqueada por propiedad ambigua antes de `ResumeBugCase`. No se fuerza la recuperación; las pruebas negativas y auditoría final quedan pendientes. La identidad concreta del objeto no quedó registrada; consultar evidencia y análisis estático en el informe de infraestructura.

Se persistieron acumuladores escalares y se compiló la infraestructura. El primer intento con BugCrawler quedó bloqueado por escena sin ruta o sucia; sin Play Mode ni pruebas negativas nuevas. Preservar el informe y reanudar únicamente tras restaurar una configuración de escenas verificable, sin descartar trabajo. Detalles y hashes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`; barrera general cerrada.

## F4.8-A.1.3.5 — checkpoint parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Se conectaron las cinco fronteras al checkpoint compartido; cuatro recorridos sintéticos pasaron y el quinto conservó un INCONCLUSIVE inicial y un timeout en la repetición, cuyo informe posterior registró restauración y auditoría. Los sintéticos no ejecutan las rutas reales de reconstrucción de enemigos. Permanecen pendientes interrupción, fallo de auditoría y duplicado de notificación en esta ruta; los acumuladores dependen de la continuidad del dominio. La barrera general sigue cerrada. Véase `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md` para evidencias y hashes.

## F4.8-A.1.3.4 — frontera Play Mode parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** A/B/C/E sintéticos y repetición de interrupción real pasaron en rutas delimitadas; el D inicial permaneció INCONCLUSIVE y requirió recuperación manual auditada. `RequestScene` sigue bloqueando scripts y los reinicios generales no tienen checkpoint/reentrada de Play Mode. Barrera general cerrada. Evidencias y límites en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.3 — reinicios: parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Descarga de escenas sintéticas sin scripts verificada en uno, dos y tres ciclos, y bloqueo ambiguo verificado. Interrupción real observada, con restauración automática INCONCLUSIVE y recuperación manual auditada. Los reinicios con scripts y eliminaciones puntuales siguen bloqueados; detalles y evidencias en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`. Barrera general cerrada.

## F4.8-A.1.3.2 — integración parcial del coordinador

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Cinco casos sintéticos pasaron por rutas del coordinador con restauración y auditoría independiente; uno simula interrupción. Los casos se repitieron únicamente tras dos cambios de seguridad. La limpieza de objetos vivos en el flujo general sigue bloqueada; no se ha integrado la batería funcional. Evidencias y hashes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.1 — piloto sintético validado

**GO_F4_8_HYBRID_ISOLATION_PILOT_VALIDATED**, exclusivamente para el piloto sintético: compilación, limpieza real, A/B/C y repetición dirigida D/E con auditoría independiente. Se preservan las primeras D/E inconclusas y la interrupción por límite de uso; evidencias y hashes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`. El coordinador general continúa bloqueado y la implementación híbrida general sigue parcial.

## F4.8-A.1.3 — implementación híbrida parcial

**PARTIAL_F4_8_HYBRID_ISOLATION.** Se añadió inventario independiente y comprobación de frontera/final, sin ejecución ni compilación. No hay todavía limpieza operativa de objetos vivos: quedan bloqueadas la descarga sin propiedad verificable y la continuación ante identidad incierta. La barrera general permanece cerrada; detalles en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.2.2 — estrategia operativa propuesta

**GO_F4_8_OPERATIONAL_CLEANUP_STRATEGY_READY.** Se recomienda una frontera híbrida por escena temporal y salida controlada de Play Mode, junto con auditoría independiente; condiciones, riesgos y pruebas en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`. El bloqueo universal actual no es operativo; ninguna barrera se ha abierto y no se ha demostrado aún la estrategia en Unity.

## F4.8-A.1.2.1 — cierre conservador de limpieza

**GO_F4_8_SELECTIVE_CLEANUP_READY_WITH_CONSERVATIVE_LIMITATIONS.** No se solicita Destroy sobre objetos vivos; las solicitudes inseguras se bloquean y requieren revisión. No existe todavía limpieza efectiva de objetos vivos ni auditoría independiente. Barrera general cerrada; sin compilación ni ejecución. Detalles en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.2 — limpieza selectiva

**PARTIAL_F4_8_SELECTIVE_CLEANUP.** Implementadas verificaciones de propiedad/jerarquía y confirmación diferida, con las limitaciones de carrera y recuperación documentadas en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`. Coordinador y especializados siguen bloqueados; auditoría independiente A.1.3 no iniciada. No se compiló ni ejecutó.

## F4.8-A.1.1.1 — contrato conservador de propiedad

**GO_F4_8_OBJECT_OWNERSHIP_REGISTRY_READY_WITH_CONSERVATIVE_LIMITATIONS**: descubrimiento periódico de objetos indirectos como ambiguos y bloqueo de continuidad tras recarga de dominio implementados estáticamente. La barrera general continúa cerrada. Alcance, limitaciones y pruebas pendientes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`; no se han ejecutado Unity ni pruebas.

## F4.8-A.1.1 — registro de propiedad

Se incorpora el registro Editor descrito en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`: propiedad explícita, inventario inicial y observaciones ambiguas. La barrera sigue cerrada; continuidad tras recarga de dominio, limpieza selectiva, auditoría independiente y validadores especializados permanecen pendientes. No se ha compilado ni ejecutado.

## F4.8-A.1 — adaptación parcial de seguridad

**PARTIAL_F4_8_ISOLATION_ADAPTATION.** `EnemyAIValidationCoordinator.Run` verifica estáticamente mediante código nuevo el SHA256 del manifiesto protegido, las 16 exclusiones y la referencia de Prologue; rechaza escenas sucias, sin ruta o Prologue cargada y detecta concurrencia del propio coordinador. Estas rutas no se han compilado ni ejecutado. Se ha añadido una barrera cerrada deliberadamente: `IsolationOwnershipReady()` devuelve false, por lo que Run detiene toda ejecución antes de cambiar escenas o entrar en Play Mode. También afecta al self-test que invoca Run. No levantarla hasta implementar y verificar la propiedad de objetos, limpieza segura, auditoría independiente, protección antes/después de la restauración y coordinación de validadores especializados. No atribuir PASS a estas comprobaciones estáticas. Detalles y matriz de A.2 en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

**REVIEW_F4_8_VALIDATOR_ADAPTATION_REQUIRED.** La ejecución queda bloqueada hasta adaptar y verificar independientemente el aislamiento descrito abajo. Esta auditoría no ejecutó Unity ni pruebas y no certifica el funcionamiento de los validadores. F4.8-B y C no se han iniciado. Base: main `35c42b67ccf52539c048f564c0df768c7db77b21`, Unity previsto 6000.5.10f1.

## Inventario y compatibilidad

`Assets/Editor/EnemyAIValidationCoordinator.cs`: `EnemyAIValidationWindow`, menú **Tools/Echo Afterlight/Enemy AI/Validation Coordinator**, y `EnemyAIValidationCoordinator.Run(bool[] selected)`. La ventana permite selección por prefab, todos o ninguno; no hay selector independiente por controlador. Los 14 seleccionados constituyen la batería. Las ramas especializadas se ejecutan después de la batería común: ForestArcher, ForestAssassin, Champes y Plant, en ese orden, cuando están seleccionados. Sus clases son `ForestArcherPlayModeValidator`, `ForestAssassinPlayModeValidator`, `ChampesPlayModeValidator` y `PlantPlayModeValidator`. Las ramas tipadas cubren Basic, Melee, Bug, Ranged, Turret, Flying y Blink; Assassin y Archer necesitan el especializado para sus contratos propios. El registro no demuestra ejecución ni equivalencia de cobertura.

El coordinador usa reflexión sobre campos privados, por ejemplo estado y ataque de Basic, locomoción de Melee, `shotDirection`, `lostSightStartedAt` y memoria de Ranged, estados y temporizadores de Blink, movimiento de Bug y Flying, y disparos de Turret. `RangedField` intercepta los nombres históricos de memoria y usa `TargetMemoryValidationAccess.Read` de `TargetMemoryModuleValidation.cs`; no se identifica ese nombre antiguo como campo ausente sin adaptación. Deben revisarse todas las demás referencias, tipos y ramas de los validadores centrales y especializados contra las fuentes finales de F4.1–F4.3 antes de ejecutar; la existencia del adaptador no acredita ejecución. No se ha compilado ni comprobado exhaustivamente la reflexión en esta intervención.

El coordinador captura errores y genera `Logs/EnemyAIValidationCoordinator.partial.log` y `Logs/EnemyAIValidationCoordinator.log`; al reutilizar rutas se pueden sobrescribir y deben archivarse con identificador de ejecución, fecha, fuente y hash de assembly. Guarda progreso en SessionState, aplica 180 s por caso, 120 s por especializado y 5 s de limpieza; registra interrupciones, resultados pendientes y paradas conservadoras. La autoprueba histórica de infraestructura cubrió continuidad ante fallos sintéticos, no garantiza las ramas funcionales actuales. Un fallo independiente puede continuar solo si se verifica aislamiento; contaminación, restauración insegura, escenas inesperadas o fallo de escritura exigen parada. Nunca eliminar persistentes legítimos.

## Prefabs, selección y alcance

Rutas bajo `Assets/Prefabs/Enemies/`; IDs estables para comparar contratos, no recuentos de PASS. A = adaptación de infraestructura; R = validador existente sujeto a verificación; D = prueba dirigida pendiente; H = limitación histórica; N = N/A. La columna muestra cobertura propuesta y no asegura que cada contrato ya esté implementado por la rama central.

| ID | Prefab | Controlador | Validador y alcance a contrastar |
|---|---|---|---|
| P01 | Melee/BasicEnemy.prefab | BasicEnemyAI | R `TickBasic`: patrulla, percepción, Chase, ataque, pérdida y retorno; D daño y contratos de módulos. |
| P02 | Melee/BasicEnemy_Melee.prefab | BasicEnemyMeleeAI | R `TickMelee`; D daño independiente; cadencia/daño al jugador no demostrados por secuencia común. |
| P03 | Melee/BasicEnemy_Melee_Champes.prefab | BasicEnemyMeleeAI | R común + `ChampesPlayModeValidator`, ataque y daño en alcance propio. |
| P04 | Melee/BasicEnemy_Plant.prefab | BasicEnemyMeleeAI | R común + `PlantPlayModeValidator`, Idle2 y ataque circular en alcance propio. |
| P05 | Melee/BugCrawler.prefab | BugCrawlerAI | R `TickBug`: adhesión, desplazamiento y daño según informe; contacto y muerte por contrato, no extrapolar. |
| P06 | Ranged/RangedEnemy.prefab | RangedEnemyAI | R `TickRanged`: alerta, memoria, distancia, disparo; N sincronización de ráfaga simple; H fase de proyectil único. |
| P07 | Ranged/RangedEnemy_Triple.prefab | RangedEnemyAI | R `TickRanged`: ráfaga y sincronización configuradas; D integración de memoria y reloj. |
| P08 | Ranged/BurstTurret.prefab | BurstTurretAI | R `TickTurret`: despliegue, cadencia y proyectil; N movimiento y daño/muerte genéricos. |
| P09 | Flying/FlyingEnemy.prefab | FlyingEnemyAI | R `TickFly`: vuelo, persecución, retorno y ciclo de vida. |
| P10 | Flying/FlyingEnemy02.prefab | FlyingEnemyAI | R `TickFly`, configuración y mediciones propias de variante. |
| P11 | Flying/FlyingEnemy03.prefab | FlyingEnemyAI | R `TickFly`, configuración y mediciones propias de variante. |
| P12 | Melee/BasicEnemy_ForestAssassin.prefab | ForestAssassinAI | R inicialización + `ForestAssassinPlayModeValidator`; D reloj e integración espacial; H causalidad Recovery. |
| P13 | Melee/BlinkMelee.prefab | BlinkMeleeAI | R `TickBlink`: selección espacial, telegraph, ataque; D daño y reloj. |
| P14 | Ranged/BasicEnemy_ForestArcher.prefab | ForestArcherAI | R inicialización + `ForestArcherPlayModeValidator`, contrato propio y limitaciones EA-02/07/08/12. |

Las configuraciones de cada prefab y sus parámetros serializados son la referencia; no uniformizar variantes. Selección de suelo, jugador simulado, Animator, capas y proyectiles exige comprobar dependencias de cada escenario. Turret carece de locomoción y daño genéricos aplicables; no introducir capacidades para satisfacer la matriz.

## Línea base F2 y comparación

`VALIDACION_ENEMY_AI.md` registra **124 PASS, 0 FAIL, 0 INCONCLUSIVE y 8 NOT_RUN históricos** después de sustituir, sin duplicar, el inconcluso de velocidad de Turret y tres omisiones de daño por cuatro pruebas aisladas PASS; los dos PASS de restauración se cuentan aparte. Inicialmente: 120 PASS, un INCONCLUSIVE y 11 NOT_RUN. La causa de la primera muestra de velocidad sigue indeterminada; la repetición midió 6 u/s, no demuestra retrospectivamente su causa. Preservar intentos que quedaron sin avance. Los cuatro NOT_RUN no aplicables son sincronización de ráfaga de Ranged simple, daño/muerte de Turret, movimiento de Turret y daño genérico duplicado de Turret. Los otros cuatro: daño genérico de Champes y Plant omitido y cubierto en el alcance propio de sus especializados; mecánicas genéricas de Assassin y Archer no implementadas y cubiertas parcialmente por especializados. No se ha demostrado equivalencia completa entre ramas. No sumar repeticiones ni exigir 124 PASS en F4.8.

## Matriz de contratos

Para cada fila aplicable y cada Pxx, guardar ID `<Pxx>-<contrato>`, resultado, fuente, parámetros, mediciones, tolerancia y vínculo a ejecución sin duplicar. Los montajes reales y aceptación se subordinan al contrato original de cada prefab; la ausencia de cobertura en la rama indicada es D, nunca PASS inferido.

| Contrato | Consumidores / evidencia | Validador y clasificación | Aceptación y tolerancia |
|---|---|---|---|
| INIT | P01–P14; F2 `VALIDACION_ENEMY_AI.md` | Coordinador R/A | Inicializa prefab y dependencias sin error; escenarios propios de Assassin/Archer en especializado. |
| PATROL-MOVE-ORIENT | P01–P07, P09–P14 según capacidad; F4.5 Locomotion | R, limitaciones H; P08 N | Patrulla, orientación y movimiento observados conforme a configuración, sin exigir adhesión en pendiente. `TickFly` usa tolerancias de velocidad 0,15/0,2 u/s y retorno configurado +0,12 u; otras tolerancias son las de cada validador, no generalizarlas. |
| DETECT-MEMORY-REACQUIRE | Controladores con percepción/memoria; F4.1/F4.2 y F4.4 | R + D módulos | Adquisición, pérdida/retención, limpieza y readquisición según política específica; medir posición, estado y fuente temporal. No tratar memoria como temporizador. |
| RETURN | P01–P07, P09–P14 cuando exista | R/H/D según rama | Retorno real definido por controlador; en Grupo 1 no exigir punto exacto de spawn. |
| ATTACK-HITBOX | Basic, Melee, Blink y Assassin según configuración; F2 y F4.4 | R + especializados; D si falta contrato | Inicio, ventana, cierre, daño e interrupciones observados; no invocar eventos para acreditar ejecución natural. Evitar confundir ventana con daño e invulnerabilidad. |
| SHOT-CADENCE | P06–P08, P14; F2 y Combat | R + Archer; H | Origen, dirección, velocidad, cadencia y recuperación configurados. Turret histórica 6 ± 1 u/s y muestreo físico; Ranged sincronizada 0,12 s y cadencia 0,05 s según coordinador. Escala alterada en ataque/ráfaga Ranged permanece NOT_RUN histórico. |
| DAMAGE-DEATH-RESPAWN | Prefabs con `DamageableDummy`, según componentes; F2 y validadores | R + D para omisiones; P08 N | Daño real, interrupción y respawn solo donde existan. Preservar evidencia aislada Basic/Deku/Blink y especializados Champes/Plant. |
| INDEPENDENCE | Módulos y enemigos; F4.1/F4.4 | D dirigido con validadores existentes | Dos instancias, estado y escala independientes; controlar objetos persistentes y restauración. |

Cobertura disponible se clasifica como REUSE_EXISTING_VALIDATOR (R), REQUIRES_VALIDATOR_ADAPTATION (A), REQUIRES_DIRECTED_TEST (D), NOT_APPLICABLE (N) o HISTORICAL_LIMITATION (H). Cada ejecución futura registrará los cinco estados PASS/FAIL/INCONCLUSIVE/NOT_RUN/N/A sin convertir H en PASS. Las tolerancias ausentes se obtendrán del validador y configuración antes de ejecutar; no se inventan aquí.

## Módulos: batería C diferenciada

| ID | Cobertura y validador reutilizable | Clasificación y aceptación |
|---|---|---|
| TM | `TargetMemoryModuleValidation.cs` menú `Tools/Echo Afterlight/Enemy AI/Validate Target Memory Module`; `EnemyAITargetMemoryDynamic.cs`; integración `F44B21Basic.cs`, `F44B3Ranged.cs` | D: almacenar/leer/actualizar/limpiar e independencia; Basic y ambas variantes Ranged. TargetMemory no tiene temporizadores; conservar fuentes de los controladores. |
| PE | `PerceptionModuleValidation.cs` solicitud `Logs/F42PerceptionModule.request`; `EnemyAIPerceptionClosure.cs` | D: rango horizontal, visión, oclusión acústica, filtros, triggers y máscaras; integración Basic/Ranged y políticas distintas. No presentar saturación histórica como resuelta. |
| SQ | `SpatialQueriesModuleValidation.cs` solicitud `Logs/F43SpatialQueries.request`; `BlinkSpatialIntegrationValidation.cs`, `AssassinSpatialIntegrationValidation.cs` | D: argumentos Raycast/OverlapBox, filtros, capacidad y saturación, integración Blink/Assassin. No corregir EA-09; evidencia anterior no garantiza orden bajo saturación. |
| CLOCK | `EnemyAILocalClockCharacterization.cs`, `EnemyAILocalClockPending.cs`, `F44B1Pending.cs`, `F44B21Basic.cs`, `F44B3Ranged.cs`, `F44B4Assassin.cs`, `F44B41.cs`, `F44B42.cs` | D: escalas 1/0,5/0,25/0, restauración e independencia, Blink telegraph, Melee Recovery y contratos de Basic/Ranged/Assassin. EnemyLocalClock admite 0; EnemyProjectile y DamageableDummy conservan mínimos independientes 0,01. No asumir congelación de políticas con otras fuentes. |

Elegir los casos mínimos de esos validadores que B no cubra y preservar sus informes originales y repeticiones; si solo se ofrece batería indivisible, documentar duplicación inevitable, no sumar cobertura. El informe `ENEMY_AI_F4_LOCAL_CLOCK_REPORT.md` conserva entradas establecidas por reflexión y las evidencias F44: no son adquisición natural ni activación integrada de habilidad. Ataque/ráfaga Ranged bajo alteración temporal y activación integrada de habilidades permanecen NOT_RUN; evaluar y justificar expresamente cualquier obligatoriedad pendiente antes del cierre. Recovery de Assassin: atribución causal exacta INCONCLUSIVE; cierre condicionado anterior no equivale a PASS causal y cualquier nuevo cierre condicionado requiere autorización expresa.

## Aislamiento: adaptación previa obligatoria

El coordinador rechaza escenas sucias o sin ruta y captura `EditorSceneManager.GetSceneManagerSetup()`, abre escena vacía en modo Single y al terminar compara rutas, carga y activa. Varios especializados restauran solo la escena activa; el coordinador intenta restaurar toda la configuración entre ellos. Sus limpiezas destruyen raíces de la escena activa y detectan raíces DontDestroyOnLoad nuevas respecto a una línea base, pero no verifican de forma independiente todos los componentes activos/inactivos, proyectiles, colliders o hashes. Comparar SceneSetup no prueba que una escena se haya preservado byte a byte; abrir Single o restaurar repetidamente con Prologue abierta crea un riesgo no cubierto. Su instrucción genérica de guardar escenas **no autoriza guardar Prologue**.

Antes de B/C se requiere intervención independiente de validadores, limitada a: (1) preflight que impida ejecutar si Prologue está cargada o si existen escenas sucias/sin ruta, sin guardar, revertir ni modificar ninguna; si está abierta, establecer fuera del validador una configuración segura de escenas con intervención apropiada del usuario, especialmente si tiene cambios no guardados; (2) garantizar que la destrucción de raíces solo afecta a una escena temporal identificada y que cada especializado conserva y restaura la configuración completa; (3) auditoría independiente antes/después, incluyendo activos e inactivos, enemigos, objetivos, colliders, hitboxes, proyectiles, DDOL, escenas/carga/activa y valores globales utilizados, comparando contra existentes legítimos; (4) registrar abortos, excepciones, timeout, fallos de archivo, identidad de fuente y DLL y conservar cada informe sin sobrescribir; (5) verificar externamente el SHA protegido de Prologue antes y después y parar ante cualquier desviación, sin restauración automática. Comprobar la limpieza incluso tras el último especializado y en interrupciones. Validar estos cambios con una comprobación dirigida de infraestructura por autorización posterior; no ejecutar B/C hasta demostrar seguridad. Los validadores que usan archivos `.request` y sus scripts de auditoría también requieren la misma revisión; algunos comprueban Boot y nombres prefijados, lo que no equivale a auditoría global.

## Fases y aceptación

**B propuesto:** Unity ya existente 6000.5.10f1, preflight seguro y compilación sin errores; verificar hash y fecha de fuentes y `Assembly-CSharp-Editor.dll` cargado. Seleccionar P01–P14 en menú del coordinador, conservar parciales/finales y resultados de las cuatro ramas, timeouts, errores y repeticiones. Orden del coordinador: P01–P14 y luego especializados Archer/Assassin/Champes/Plant. Ante FAIL independiente solo continuar si la limpieza y aislamiento están acreditados; ante contaminación, falta de fotogramas, excepción que impida restauración o hash alterado, detener. Guardar evidencia persistente portable con hashes y contexto, sin sobrescribir la histórica.

**C propuesto:** ejecutar únicamente brechas de TM/PE/SQ/CLOCK e independencia de la tabla anterior, con aislamiento equivalente; registrar escenarios no ejecutables y solicitar decisión separada si no puede obtenerse cobertura indispensable. No repetir caracterizaciones completas de Locomotion, Combat o States & Capabilities.

**Aceptación futura:** compilación sin errores y assembly correspondiente; 14 prefabs y nueve controladores efectivamente ejecutados; contratos obligatorios cubiertos por evidencia pertinente; ningún FAIL nuevo sin resolver, INCONCLUSIVE nuevo sin evaluar ni NOT_RUN obligatorio sin justificación; ninguna regresión nueva sin resolver; limpieza, aislamiento y restauración independientes; producción y exclusiones intactas. Separar incidencia conocida, comportamiento histórico, limitación del validador y N/A de una regresión nueva. No ocultar fallos iniciales ni convertir incertidumbre en PASS. Cualquier cierre condicionado requiere autorización explícita posterior.

**D posterior:** consolidar resultados por contrato, evidencias originales y derivadas con SHA, entorno, hashes de código/assembly, limitaciones y exclusiones; auditar integridad, privacidad y whitespace y producir manifiesto. **E posterior:** revisión del manifiesto y sincronización solo bajo autorización correspondiente. Ninguna fase se ejecuta en F4.8-A.

## Decisiones y límites preservados

TargetMemory, Perception, SpatialQueries y EnemyLocalClock conservan sus contratos; Locomotion, Combat y States & Capabilities mantienen NO_EXTRACTION_RECOMMENDED. EA-01 sigue DESIGN_DECISION_REQUIRED; EA-02, EA-03, EA-05, EA-07, EA-08, EA-09, EA-10, EA-12 y EA-13 pendientes, igual que referencias visuales Ranged y observaciones geométricas. No atribuir defecto nuevo a una limitación. No se han ejecutado nuevas pruebas ni modificado validadores.

## Integridad inicial

Repositorio `flong2395-cyber/Echo-Afterlight`, main y HEAD indicados; índice vacío. Frente a HEAD, la única modificación rastreada de producción es Prologue previamente excluida; los 15 originales excluidos son no rastreados. Manifiesto F4.7 SHA256 `91C28114EC284EDE56C428B20B5A1E2D6B40F123F89EFAA9B162DE04C8F721EA`; se verificaron sus 16 exclusiones. Prologue SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED; no usarla como entorno de prueba. Interfaces, validadores, módulos y demás producción sin cambios rastreados; verificación de integridad final al completar la intervención.

Verificación final: mismos main y HEAD, índice vacío y 16 hashes de exclusiones conformes. El árbol solo añade este plan y modifica el plan de migración además de las exclusiones preexistentes; no hay cambios detectados en producción, interfaces, validadores, módulos, prefabs, Animator, clips ni otras escenas. `git diff --check` terminó sin errores; Git advierte conversión futura LF a CRLF del plan de migración.

## Roadmap propuesto F4.8-A.4 — pendiente de aprobación

F4 modularización: propuesta de cierre condicionado; F4.8 permanece PENDING_FULL_REGRESSION. Se propone trasladar sus obligaciones a F7, con registro y criterios en ENEMY_AI_F4_DEFERRED_VALIDATION_REGISTER.md. F5: solo auditoría y planificación estáticas tras aprobación; no iniciado. Coordinador SUSPENDED_PENDING_VALIDATION; barrera general cerrada. Los resultados históricos no cambian.


## F4.9 — cierre condicionado

F4_CONDITIONALLY_CLOSED. F4.0–F4.7 quedan cerradas dentro de su alcance acreditado; F4.8 continúa PENDING_FULL_REGRESSION y se traslada a F7. La infraestructura híbrida experimental permanece SUSPENDED_PENDING_VALIDATION en el commit local 553e31fda652c8b7c3dd249d2c89e8920e656d0d; su recuperación requiere las dependencias protegidas, control de acceso, integridad y validación de aislamiento. La excepción WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION se limita al commit de archivo. El respaldo conserva 75/75 archivos con referencias históricas verificadas y un manifiesto histórico sin SHA256 externo retrospectivo; su referencia actual no acredita el pasado. Las incidencias EA y resultados INCONCLUSIVE/NOT_RUN permanecen abiertos; no se afirma cobertura funcional total. F5 puede autorizarse inicialmente como auditoría estática, sin iniciarse aquí; cualquier modificación futura de producción requiere validación dirigida. La regresión integral se realizará en F7.
