# F4.1-A — TargetMemory aislado

Punto de recuperación: `f9c159fe2e217f17d0724fd3355a18ff126e93da`. Rama `main`, índice inicialmente vacío y árbol limpio.

## Diseño y API

`EchoAfterlight.Gameplay.TargetMemory` es una clase sellada por instancia, sin `MonoBehaviour`: `HasPosition` y `Position` son propiedades de lectura; `Remember(Vector2)` copia la posición y activa la bandera; `Clear()` desactiva la bandera y pone la posición a `Vector2.zero`. Estado inicial: bandera falsa y vector cero. Recordar `(0,0)` activa la bandera: cero no significa ausencia. No hay estado estático, reloj ni caducidad.

Corresponde a los dos campos privados existentes en Basic y Ranged y a su copia/limpieza; la lectura sin memoria devuelve el vector cero almacenado, mientras el fallback a `target.position` sigue siendo decisión del controlador. `ClearLastKnownPlayerPosition` también limpia ruido y, en Basic, alerta visual: esas acciones permanecen fuera del módulo y se deben preservar en cualquier integración. No se toca adquisición, percepción, física, estados, prioridades ni tiempo.

## Archivos

- `Assets/Scripts/Gameplay/TargetMemory.cs` y su `.meta`: módulo en el assembly Gameplay existente.
- `Assets/Editor/TargetMemoryModuleValidation.cs` y su `.meta`: prueba dirigida de Editor con escena de vista previa y comparación con controladores reales, sin modificar sus campos de memoria directamente.
- `Evidencias/EnemyAI/F41TargetMemory.evidence.txt`: resultado íntegro de la ejecución dirigida.
- Este informe.

## Integración futura en Basic

En una intervención independiente, conservar los campos serializados y ciclos de vida aplicables; sustituir exclusivamente bandera/vector privados por una instancia por enemigo, respetar exactamente cada punto y orden de escritura/lectura/limpieza y conservar fallback y efectos secundarios de limpieza. Compilar y comparar trazas y regresiones caracterizadas de visión, ruido, pérdida, recuperación, objetivo destruido y escalas, además de estado inicial y aislamiento; revisar serialización y restauración. No integrar Ranged ni alterar sus políticas por semejanza. Este plan no inicia F4.1-B.

## Límites

La comparación dirigida comprueba almacenamiento y operaciones con Basic y Ranged; no prueba integración del módulo, Play Mode, ni sustituye las evidencias de Target Memory previas. Ninguna validación global de enemigos se ejecuta en esta intervención.


## Compilación y resultados

**GO_TARGET_MEMORY_MODULE_READY** para el módulo aislado; no autoriza la integración. Unity 6000.5.10f1 compiló Gameplay y Editor: `Tundra build success`, 19,58 s, 15 elementos actualizados. La ejecución dirigida se hizo en Edit Mode mediante escena de vista previa; no se ejecutó Play Mode ni la batería completa. Resultado íntegro y casos individuales en `Evidencias/EnemyAI/F41TargetMemory.evidence.txt`.

- PASS: inicialización, escritura, lectura, retención, actualización, limpieza, escritura posterior a limpieza y aislamiento entre dos instancias; también se comprobó `(0,0)` como memoria válida.
- PASS para Basic y Ranged, individualmente: mismo estado inicial, primera escritura `(3,25; 1,50)`, retención mientras se mueve el objetivo, actualización `(8; 2)`, limpieza a cero/sin bandera y escritura posterior. Las llamadas a métodos existentes se hicieron por reflexión sobre objetos temporales inactivos; no se alteraron los campos de memoria directamente.
- PASS: cero raíces en la escena temporal y restauración de rutas, carga y escena activa. FAIL: 0; INCONCLUSIVE: 0. Play Mode e integración: NOT_RUN por alcance.

Las pruebas comprueban la representación y las operaciones comunes, no los efectos secundarios de limpieza, el fallback al objetivo ni las políticas de los controladores integrados; son riesgos que deberán cubrirse en la intervención posterior. No se modificaron controladores, `EnemyLocalClock`, prefabs, Animator ni escenas; no se creó commit ni se inició F4.1-B.

# F4.1-B — integración en BasicEnemyAI

**GO_TARGET_MEMORY_BASIC_INTEGRATED**, limitado a las regresiones registradas; no autoriza integrar Ranged ni iniciar F4.1-C. Punto de recuperación `f9c159fe2e217f17d0724fd3355a18ff126e93da`. Al inicio `main`, índice vacío y seis archivos F4.1-A sin seguimiento, coincidentes con el informe anterior.

## Diff y compatibilidad

En `Assets/Scripts/Gameplay/BasicEnemyAI.cs` se sustituyeron los campos privados no serializados `lastKnownPlayerPosition` y `hasLastKnownPlayerPosition` por `private readonly TargetMemory targetMemory = new TargetMemory()`. `Remember` sustituye las dos escrituras (visión y ruido), `Position` y `HasPosition` las lecturas, y `Clear` la limpieza; se conserva el fallback a `target.position` y, después de la limpieza, la desactivación de alerta visual y `ClearNoiseDebugData`. Los puntos de llamada, adquisición, prioridades, temporizadores, movimiento, combate y efectos posteriores no se cambiaron. El diff de producción completo es esa sustitución en Basic; `TargetMemory.cs` es el archivo nuevo de F4.1-A y no ha sido modificado en esta intervención.

Búsqueda en Assets: no hay referencias serializadas a los dos nombres; sí accesos privados por reflexión en herramientas de Editor. `TargetMemoryModuleValidation.cs` contiene el adaptador de lectura para Basic y conserva reflexión original para Ranged. Se adaptaron únicamente accesos en `EnemyAITargetMemoryCharacterization.cs`, `EnemyAITargetMemoryDynamic.cs`, `EnemyAITargetMemoryClosure.cs`, `EnemyAIPerceptionCharacterization.cs` y `EnemyAIPerceptionClosure.cs`, sin cambiar expectativas ni tolerancias. `BasicMemoryIntegrationValidation.cs` y su `.meta` son pruebas dirigidas nuevas. No se modificaron Ranged, otros controladores, EnemyLocalClock, prefabs, Animator, escenas ni configuración funcional.

## Resultados y comparación

Unity 6000.5.10f1 compiló correctamente: Tundra 10,76 s para el montaje y 8,89 s tras ampliar la prueba de daño; sin errores CS. Las evidencias nuevas son `Evidencias/EnemyAI/F41BasicMemoryUnit.evidence.txt`, `F41BasicMemoryDynamic.evidence.txt`, `F41BasicMemoryClosure.evidence.txt`, `F41BasicMemoryLifecycle.evidence.txt`, `F41BasicMemoryLifecycleDamage.evidence.txt` y `F41BasicCombat.evidence.txt`; el validador del módulo F4.1-A también se volvió a ejecutar con PASS. Los dos validadores históricos de memoria ejecutan Basic y Ranged; este último se ejecutó como control sin modificar su código. No se ejecutó toda la batería.

| Comprobación | Resultado observado |
|---|---|
| Inicial, escritura, lectura, retención y actualización | PASS: unidad Basic y dinámica visual; la posición se actualizó de `(0,09; 0)` a `(0,59; 0)` cuando se movió el objetivo. |
| Ruido y limpieza | PASS: ruido `(3,72; 0)`; escenario aislado: memoria `(2,25; 0)` y limpieza tras 0,961 s, frente a 0,977 s en la baseline. No son TTL fijos. |
| Oclusión y readquisición | PASS: memoria retenida antes de gracia; salida tras 0,380 s frente a 0,368 s en la baseline dinámica; vector cero tras limpieza; readquisición del mismo objetivo tras salida 0,015 s frente a 0,018 s en baseline de cierre. Diferencias sujetas a frames y desplazamiento, no equivalencia de tiempo exacto. |
| Objetivo ausente o reemplazado | PASS de comportamiento histórico: ausencia en Awake y sustituto válido no adquirido durante 4 s; no se introdujo búsqueda nueva. |
| Independencia y activación | PASS: dos instancias con `(1,50; 0)` y `(31,50; 0)`; desactivar/reactivar conservó memoria. |
| Detección, persecución y ataque | PASS: sospecha, reacción y Chase; desplazamiento 2,77 u; telégrafo, fase activa, impacto y recuperación; oclusión, Disengage y retorno a Patrol con desplazamiento. |
| Daño y ciclo de vida | PASS: daño aceptado y recuperación pendiente con stagger 0,2 s; a 0,802 s sin knockback ni stagger y temporizador de recuperación finalizado. Muerte limpió bandera/vector sin alterar la otra instancia; reaparición a 2,352 s mantuvo memoria limpia. |
| Aislamiento y restauración | PASS: raíces temporales y persistentes nuevos cero; escenas, escena activa y ejecución en segundo plano restauradas. |

La primera prueba de ciclo de vida usó daño sin stagger; la segunda añade una comprobación real de recuperación y se conserva junto a la primera. El coordinador indica `NOT_RUN` en su propio apartado de daño: ese escenario se cubre por separado en `F41BasicMemoryLifecycleDamage.evidence.txt`. La línea histórica `sin integración` de la prueba del módulo describe el alcance de aquella prueba de Editor, no la presente integración. Durante la primera solicitud dinámica se registró un `IOException` transitorio al abrir el archivo de solicitud simultáneamente; el siguiente ciclo la procesó y la ejecución completó PASS con limpieza y restauración. Los logs de baseline persistentes no se sobrescribieron; el log local del coordinador se restituyó desde su copia idéntica SHA-256 tras guardar la nueva evidencia.

## Riesgos y siguiente paso

La equivalencia se limita a los escenarios ejecutados: no cubre todas las geometrías, escalas, overrides o configuraciones. Las pruebas nuevas de muerte y daño carecen de medición Play Mode anterior idéntica; se comparan con el flujo de código original, no con cifras históricas inventadas. La siguiente integración de Ranged debe ser independiente, conservar sus propias políticas y efectos de limpieza, adaptar acceso de pruebas sin alterar criterios y ejecutar sus regresiones caracterizadas antes de declarar GO. No se ha iniciado F4.1-C ni realizado commit o push.

# F4.1-C — integración en RangedEnemyAI

**GO_TARGET_MEMORY_RANGED_INTEGRATED**, limitado a las regresiones registradas; no autoriza F4.1-D ni F4.2. Inicio: rama `main`, HEAD `f9c159fe2e217f17d0724fd3355a18ff126e93da`, índice vacío y cambios autorizados F4.1-A/B conservados.

## Diff y acceso

`RangedEnemyAI.cs`: los dos campos privados no serializados `lastKnownPlayerPosition` y `hasLastKnownPlayerPosition` se sustituyen por una instancia propia `readonly TargetMemory`. Se delegan copia mediante `Remember`, lectura mediante `Position`/`HasPosition` y limpieza mediante `Clear`, en los mismos puntos. El fallback a `target.position` y `ClearNoiseDebugData` posterior a la limpieza permanecen en Ranged. No se trasladan ni unifican políticas, adquisición, temporizadores, movimiento, disparos, animación o ciclo de vida. No se hallaron referencias serializadas a los campos en Assets.

Se adaptó el acceso de lectura por reflexión en `TargetMemoryModuleValidation.cs` y `EnemyAIValidationCoordinator.cs`; el lanzador de Editor `BasicMemoryIntegrationValidation.cs` selecciona solo las dos variantes y `RangedMemoryIsolationValidation.cs` con su `.meta` comprueba tres instancias y ciclo de vida. Sin cambios de expectativas o tolerancias de los validadores existentes. `TargetMemory.cs` y `BasicEnemyAI.cs` conservan exactamente los SHA-256 observados al inicio de esta intervención, respectivamente `37AA37D18746465410F603F79AF7EAC7B6ED64C7DE7040E37447AF7F8668CC88` y `5098EB4793987CA910DA53B26369AA368706AB0243D2FE38DA13AD5CD3F0D570`.

## Compilación y pruebas

Unity 6000.5.10f1: compilación PASS, Tundra 9,11 s; sin errores CS. Prefabs reales: `Assets/Prefabs/Enemies/Ranged/RangedEnemy.prefab` y `Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab`. Evidencias: `Evidencias/EnemyAI/F41RangedMemoryUnit.evidence.txt`, `F41RangedMemoryDynamic.evidence.txt`, `F41RangedMemoryClosure.evidence.txt`, `F41RangedIsolation.evidence.txt` y `F41RangedCombat.evidence.txt`. Los validadores históricos de memoria ejecutan también Basic como control; el coordinador seleccionó únicamente las dos variantes Ranged.

| Contrato | Resultado |
|---|---|
| Estado inicial, escritura, lectura, actualización y limpieza | PASS en pruebas de Editor para Ranged y Basic; cero como posición válida, dos instancias y limpieza posterior. La regresión breve de Basic incluye escritura, lectura y limpieza. |
| Visión, ruido y oclusión | PASS: ruido `(3,52; 0)` igual a baseline dinámica; actualización visual `(1,32; 0)`; retención durante oclusión y limpieza al salir. |
| Tiempos y recuperación | PASS: salida de alerta 0,360 s frente a 0,377 s en baseline dinámica; fin de memoria por ruido 1,333 s frente a 1,332 s; contacto original tras salida 0,023 s frente a 0,021 s. Son muestras sujetas a frames, no igualdad exacta ni TTL universal. |
| Objetivo ausente o reemplazado | PASS de comportamiento previo: aparición o sustituto no adquirido durante 4 s; sin búsqueda periódica nueva. |
| Independencia | PASS en Play Mode: Ranged normal `(1,50; 0)`, Triple `(31,50; 0)` y Basic `(61,50; 0)` mantienen memorias propias; desactivar/reactivar conservó memoria. |
| Daño, muerte y reaparición | PASS en Ranged normal: daño aceptado, sin knockback ni stagger a los 0,801 s, muerte limpió memoria y reaparición a los 2,365 s mantuvo cero; las otras dos memorias permanecían presentes al morir. Coordinador: daño y muerte PASS en ambas variantes; reaparición Triple NOT_RUN. |
| Aislamiento y restauración | PASS: raíces y persistentes nuevos cero en pruebas dedicadas; coordinador restauró escenas y escena activa. |

### Resultado por prefab

- **RangedEnemy:** PASS patrulla, audición, visión, distancia de combate, cancelación por oclusión, memoria y vuelta a patrulla, daño y muerte. Dos proyectiles observados: origen, dirección, velocidad, número y cadencia PASS. Sincronización de animación de ráfaga **NOT_RUN**, pues el prefab no la utiliza.
- **RangedEnemy_Triple:** PASS en los mismos casos; seis proyectiles observados en dos ráfagas de tres, con origen, dirección, velocidad, intervalos y cooldown correctos; sincronización de animación PASS. Reaparición tras muerte **NOT_RUN** en esta variante.

Los resultados funcionales coinciden en estado con los de `Evidencias/EnemyAI/EnemyAIValidationCoordinator.evidence.txt`: la baseline registra dos y seis proyectiles y los mismos PASS/NOT_RUN. FAIL e INCONCLUSIVE: ninguno en las evidencias nuevas. Otros doce prefabs y pruebas funcionales completas de Basic **NOT_RUN** por alcance; N/A: no se asigna a un escenario adicional. La comprobación de recuperación de daño aislada observa fin de knockback y stagger, no todos los mecanismos posibles del Animator. Se preservó el log histórico del coordinador mediante copia SHA-256 idéntica tras guardar la evidencia nueva.

## Límites y recomendación

La cobertura no abarca todas las geometrías, overrides, escalas ni reaparición de la variante Triple; la integración no asegura equivalencia universal. No se modificaron adicionalmente Basic, los otros siete controladores, EnemyLocalClock, prefabs, Animator, escenas o configuración funcional. No se hizo commit ni push. Para F4.1-D: revisar diff acumulado, contratos de serialización y herramientas, preservar evidencias y completar las regresiones pendientes que su alcance requiera; cualquier consolidación o fase posterior necesita autorización separada.

# F4.1-D — regresión conjunta y consolidación

**GO_F4_1_TARGET_MEMORY_READY_TO_COMMIT**, limitado a los escenarios ejecutados y a la preparación del commit; no autoriza crear el commit ni iniciar F4.2. Punto de recuperación `f9c159fe2e217f17d0724fd3355a18ff126e93da`. Los 124 PASS de F2 y los cuatro de F3 son históricos y no se suman a F4.1.

## Arquitectura y revisión

API definitiva: `HasPosition`, `Position`, `Remember(Vector2)` y `Clear()`. Inicialmente bandera falsa y vector cero; recordar cero activa la bandera; limpiar restablece ambos. Cada controlador posee su propia instancia no serializada. El módulo no contiene adquisición, percepción, temporizadores, caducidad, estados, física, combate ni datos estáticos mutables. Basic y Ranged conservan sus propios puntos de llamada, fallback, tiempos, estados y efectos de limpieza; no quedan los dos campos duplicados en esos dos controladores. No se ha auditado ni alterado memoria equivalente en los demás controladores.

El diff de producción acumulado es el módulo nuevo y sustitución localizada de los dos campos privados, lecturas, escrituras y limpieza en Basic y Ranged. Las diferencias de política siguen en cada controlador; no se ha modificado EnemyLocalClock ni otros siete controladores, prefabs, Animator, clips, escenas o configuración funcional. La lista individual y motivos de cada archivo figuran en `ENEMY_AI_F4_1_COMMIT_MANIFEST.md`.

## Regresión y comparación

Unity 6000.5.10f1 compiló sin errores CS; última compilación Tundra 21,50 s. El coordinador ejecutó únicamente BasicEnemy, RangedEnemy y RangedEnemy_Triple. Sus resultados coinciden en estado con los de `Evidencias/EnemyAI/EnemyAIValidationCoordinator.evidence.txt`: Basic percepción, persecución, ataque y retorno PASS; ambas variantes Ranged patrulla, audición, visión, distancia, cancelación, memoria, daño y muerte PASS. Normal: dos proyectiles, origen/dirección/velocidad y cadencia PASS; Triple: seis proyectiles en dos ráfagas de tres y animación PASS. Animación de ráfaga normal permanece NOT_RUN en el coordinador; daño Basic NOT_RUN en coordinador y cubierto por separado en F4.1-B. Once prefabs restantes NOT_RUN. No se ha ejecutado la batería completa.

Las pruebas repetidas de memoria de Basic/Ranged registraron PASS para adquisición, visión, ruido, actualización, retención ante oclusión, limpieza, readquisición del objetivo original y ausencia de búsqueda del reemplazo. Prueba de Editor PASS de fallback sin memoria, lectura con memoria y fallback tras limpieza en ambos; independencia entre dos Ranged y Basic, daño, muerte y reaparición de Ranged normal PASS en F4.1-C; Basic y sus ciclos de daño y muerte PASS en F4.1-B. Se conservan las políticas originales y no se exige readquisición dinámica de un sustituto.

**Triple, cierre dirigido nuevo:** PASS: fallback al objetivo con memoria ausente; disparo antes de muerte con memoria presente; daño letal aceptado y limpieza a bandera falsa/vector cero; reaparición a 2,350 s con collider habilitado y memoria vacía; tras 2,031 s adquirió memoria y se observó un proyectil activo. La prueba posterior a reaparición observa al menos un disparo, no una ráfaga completa de tres tras reaparecer; la cadencia y ráfaga completa se comprobaron por separado en el coordinador. La ruta de muerte/reaparición no se modificó; no hay ejecución previa idéntica para comparar su tiempo, por lo que no se inventa una baseline numérica.

Sin FAIL ni INCONCLUSIVE en estas ejecuciones. Escenarios temporales limpiaron raíces y no añadieron persistentes; restauración de escenas, escena activa y background PASS. La comparación queda limitada a prefabs y geometrías probados; no demuestra equivalencia universal de overrides, escenas, escalas o sincronización exacta. EA-01 sigue pendiente, EA-09/EA-13 son independientes y mantienen su clasificación previa. La línea `sin integración` de la salida de la prueba de módulo describe la prueba aislada de Editor, no la presente integración.

## Evidencias e integridad

Los ficheros F4.1 con sus SHA-256 se enumeran en el manifiesto. Las pruebas nuevas de esta fase son `F41TripleRespawn.evidence.txt`, `F41JointRegression.evidence.txt`, `F41JointMemoryDynamic.evidence.txt`, `F41JointMemoryClosure.evidence.txt` y `F41JointMemoryUnit.evidence.txt`. La copia local del log histórico del coordinador se restituyó desde su evidencia persistente idéntica. Los archivos F4.1-A/B/C anteriores se conservaron. Los resultados históricos no se han modificado.
