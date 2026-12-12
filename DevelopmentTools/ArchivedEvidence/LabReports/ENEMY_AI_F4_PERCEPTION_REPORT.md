# F4.2-A — Perception aislado

Punto de recuperación `4f8531d44dacbbd39ccfdfd305f742d9f8f4d133`; rama `main`, índice inicialmente vacío y árbol limpio.

## Diseño y frontera

`EchoAfterlight.Gameplay.Perception` es una clase estática sin estado mutable ni `MonoBehaviour`. API: `IsWithinInitialDetectionRange(deltaX, distanciaHorizontal, facing, rango, multiplicadorFrontal, multiplicadorTrasero)`; `HasLineOfSight(colliderPropio, transformPropio, target, máscara, buffer)`; `IsNoiseOccluded(colliderPropio, transformPropio, target, posiciónRuido, máscara, buffer)`. El consumidor posee los arrays y decide cuándo invocar. Visión requiere target válido como en el método original; la comprobación de null previa sigue fuera. La entrada cero en visión usa `distance <= Mathf.Epsilon`, en ruido `Mathf.Approximately`; no se unifican.

Se preservan Physics2D.Raycast con ContactFilter2D, máscara explícita y triggers desactivados, orden de resultados, selección del collider válido más cercano y distinción de filtros: visión ignora propios/hijos y otros `DamageableDummy`, mientras sonido ignora propios/hijos y objetivo pero considera aliados como obstáculos. Los buffers existentes son 8 visual y 16 acústico por controlador, sin ampliar ni compartir. La clase acepta los buffers del dueño y no impone capacidad alternativa; el contrato de integración debe pasar los originales. Al saturarse sigue truncando antes de filtrar: EA-13 P2 provisional, sin corrección.

Fuera quedan adquisición/tag y comprobación de target nulo, decisión y frecuencia de evaluación, condiciones de rango del ruido, priorización, memoria, estados, locomoción, combate y reloj. `CanSeePlayer` y `HandleNoise` se mantienen en los controladores, incluidos orden de llamadas y cortocircuitos. No se crea Spatial Queries. No hay integración ni cambios de controladores.

## Archivos

- `Assets/Scripts/Gameplay/Perception.cs` y `.meta`: primitivas comunes.
- `Assets/Editor/PerceptionModuleValidation.cs` y `.meta`: comparación dirigida con controladores existentes en escena temporal de Play Mode.
- `Evidencias/EnemyAI/F42PerceptionModule.evidence.txt`: resultado persistente de la comparación ampliada; `F42PerceptionModuleFirst.evidence.txt` conserva la primera ejecución.
- Este informe.

## Plan futuro para Basic

En intervención separada, conservar arrays existentes, serialización, máscaras, orden y número de consultas; sustituir una llamada concreta por vez, pasando sus argumentos actuales. Comparar rangos delante/detrás, visión, ruido, triggers, aliados, memoria/estados, ruido y escalas temporales, capacidades y truncamiento EA-13; verificar limpieza y regresiones dirigidas antes de extender a Ranged. No se inicia F4.2-B.

## Compilación y resultados

**GO_PERCEPTION_MODULE_READY**, limitado a las primitivas y condiciones aquí descritas; no autoriza integrar ningún controlador. Unity 6000.5.10f1 compiló Gameplay y Editor: Tundra 11,69 s en la versión final, sin errores CS. Play Mode aislado: **68 PASS, 0 FAIL, 0 INCONCLUSIVE**, incluidos limpieza y restauración. Evidencia íntegra `Evidencias/EnemyAI/F42PerceptionModule.evidence.txt`, SHA-256 `1B6C8916AEBF8B4CEC2B217A2975DD82C7FAC0BEF03E695FEF81ADC0B0BA12D6`, idéntica al log de ejecución. La primera ejecución está conservada por separado.

| Comprobación | Resultado para Basic y Ranged |
|---|---|
| Rango horizontal | PASS comparativo interior, umbral y exterior; facing +1 y -1. Basic rango 5/frente 1/atrás 0,55; Ranged 7/1/0,55. En el límite trasero de Ranged se observó `False` en ambos por la representación de flotante; no se redondeó ni cambió la comparación original. |
| Visión y ruido sin obstáculo / con muro | PASS: libre `True/False` y muro `False/True` respectivamente (visión/oclusión) en original y módulo. |
| Triggers y máscara | PASS: trigger excluido; capa 8 excluida con máscara `0xFFFFFEFF`, sin obstáculo efectivo. Máscara y orientación se cambiaron solo en instancias temporales de prueba. |
| Collider aliado | PASS: aliado con `DamageableDummy` ignorado por visión pero oclusor acústico, igual a originales. |
| Propios e hijos | PASS: pruebas con 3, 5, 6, 8, 14, 16 y 18 hijos autocolliders, con y sin muro. |
| EA-13 visual/acústico | PASS comparativo de la disposición sintética: a 10 hits diagnósticos visuales se omitió el objetivo del buffer de 8; a 19 hits con muro se observó ausencia de oclusión en el buffer acústico de 16. No establecer un umbral universal ni asumir orden estable entre consultas de Physics2D; el PASS acredita estos montajes y la misma lógica, no equivalencia de todo orden posible. |
| Propiedad y restauración | PASS: arrays suministrados independientes 8/16 y segundo array visual distinto; escena temporal con cero raíces y persistentes nuevos, escenas/activa/background restaurados. La clase no conserva buffers ni estado entre llamadas; no se probaron hilos concurrentes ni múltiples escenas. |

**N/A para primitivas extraídas:** ruido dentro/fuera de radio y activación del estímulo: esas guardas permanecen en `HandleNoise`; sus resultados históricos se conservan en `Evidencias/EnemyAI/F4Perception.evidence.txt`. **NOT_RUN:** todas las máscaras/capas y jerarquías, objetivo sin collider, distancia exactamente cero de raycast y configuraciones de escena reales; no se repitió la batería de 14 prefabs. Los resultados no garantizan orden estable ni ausencia de saturación en gameplay.

## Integridad

`git status` muestra únicamente el módulo, su validador, sus `.meta`, este informe y dos evidencias nuevas. Los controladores, `TargetMemory`, `EnemyLocalClock`, prefabs, Animator, escenas y configuración funcional permanecen intactos. No se creó commit ni se inició F4.2-B.

# F4.2-B — integración de Perception en Basic: parcial

**PARTIAL_PERCEPTION_BASIC_INTEGRATED.** La integración está aplicada pero todavía no se ha compilado ni validado en Unity; no autoriza F4.2-C. Punto de recuperación `4f8531d44dacbbd39ccfdfd305f742d9f8f4d133`, rama `main`, índice inicialmente vacío; los siete archivos F4.2-A sin seguimiento se preservan.

## Diff y contratos

`BasicEnemyAI.cs` conserva los métodos privados `IsWithinInitialDetectionRange`, `HasLineOfSightToTarget` e `IsNoiseOccluded` como fachadas y delega respectivamente en las tres operaciones de `Perception`, pasando datos, máscara y buffers originales por instancia (8 y 16). Se eliminó el filtro privado `ShouldIgnoreLineOfSightHit` al quedar su lógica en el módulo; no se hallaron referencias de herramientas a ese método. Los demás métodos privados y los campos de buffer permanecen, por lo que las herramientas que los inspeccionan no requieren adaptación. `IsTargetCollider` continúa porque interviene en otras operaciones. La revisión estática no mostró cambios en llamadas, guardas, estados, memoria, reloj, consultas adicionales ni políticas. Ninguna equivalencia dinámica de esta integración se da por probada.

EA-13 sigue P2 provisional: no se ampliaron buffers ni se añadió ordenación o filtro. La referencia de 68 PASS de F4.2-A, SHA-256 `1B6C8916AEBF8B4CEC2B217A2975DD82C7FAC0BEF03E695FEF81ADC0B0BA12D6`, corresponde al módulo aislado anterior y no se presenta como regresión de Basic integrado.

## Bloqueo y resultados

**NOT_RUN:** compilación de la integración, regresiones de percepción, saturación, memoria, ataques, daño, ciclo de vida y escalado; limpieza y restauración correspondientes. Unity 6000.5.10f1 está abierto pero minimizado; la automatización no pudo restaurar su ventana para iniciar la importación. Se solicitó restaurarla. Una solicitud de percepción se ejecutó antes de importar el cambio: el assembly Gameplay tenía fecha anterior al archivo modificado. No cuenta como resultado tras la integración y no se promovió como evidencia. No se repitió la batería completa.

**Pendiente:** restaurar Unity, comprobar que el assembly Gameplay incluye el cambio y compila sin errores, y ejecutar los validadores dirigidos de percepción, cierre de saturación/prioridades/tiempo, memoria, ciclo de vida y BasicEnemy, registrando resultados y restauración. Comparar con las evidencias F4.0/F4.1 sin exigir orden físico determinista. Hasta entonces no se recomienda integrar Ranged ni cerrar F4.2-B.

## Integridad

`Perception.cs`, `TargetMemory.cs`, `RangedEnemyAI.cs` y `IDamageable.cs` conservan SHA-256 iniciales; el único archivo rastreado modificado es `BasicEnemyAI.cs`. No se modificaron otros controladores, prefabs, Animator ni escenas. No se creó commit ni push.

# F4.2-B.1 — validación de la integración existente

**GO_PERCEPTION_BASIC_INTEGRATED**, limitado a las condiciones observadas; no autoriza F4.2-C. El dictamen parcial F4.2-B anterior queda actualizado. La ejecución previa con el assembly antiguo sigue excluida y no se suma a los resultados. Los 68 PASS de F4.2-A corresponden únicamente al módulo aislado y permanecen separados.

## Compilación y correspondencia

Unity 6000.5.10f1, proyecto Echo Afterlight: tras restaurar la ventana se completó Csc, postprocesado y copia de `EchoAfterlight.Gameplay.dll`; Tundra PASS en 11,24 s, sin errores CS. El assembly se generó a las 19:54:36, después de la modificación de Basic a las 19:48:25, y Unity recargó assemblies antes de las pruebas. SHA-256 de Basic antes y después: `32A7D5BE5EF3C701FB17C64C4647C51FE6E7C0043BEF659D3DD0A6A72FA5A299`; assembly: `19E043E1A7BF0B68899F905BBA5EF8C19C63C4DCDDFE83FB56811E038D8FDF60`. Evidencia `Evidencias/EnemyAI/F42BasicPerceptionCompilation.evidence.txt`. La comprobación de tiempos, hash de fuente sin cambios y registro de compilación/recarga relaciona las pruebas con el código actual; no se ha realizado una comparación formal de IL.

## Resultados individuales y baseline

| Contrato | Resultado con Basic integrado |
|---|---|
| Rango y orientación | PASS: frente 4,95/5,05 y atrás 2,70/2,80 unidades → visible/no visible; igual a F4.0. |
| Visión, oclusión, máscaras y triggers | PASS: libre sí, muro no, trigger sí y al retirar sí; exclusión de capa 2 y aliado `DamageableDummy` igual a baseline. |
| Ruido | PASS: radio 6, estímulo a 6,1 ignorado; muro a distancia 2 bloquea, sin muro escribe `(2,0)`; ruido con visión ignorado. |
| Prioridad y daño | OBSERVED: daño visible aceptado con alerta/memoria; oculto o sin objetivo aceptado sin alerta/memoria. Dash `(1,0)`, Attack posterior `(1,0)`, HardLanding `(3,0)`; tras 0,660 s Attack actualiza `(2,0)`. Coincide cualitativamente con F4.0; OBSERVED no se transforma en PASS. |
| Saturación EA-13 | OBSERVED: buffers 8/16. En geometría sintética, con 8 hijos se omite visualmente el muro; con 15 hijos y 18 hits diagnósticos se omitió el muro acústico; mismos resultados observados en la baseline. La coincidencia no presupone orden determinista ni incidencia en gameplay. No se corrigió EA-13. |
| Tiempo | OBSERVED: escalas 1/0,5/0,25/0/1; avance local 0,245/0,114/0,058/0/0,227 s en ventanas reales aproximadas de 0,22–0,24 s. A escala 0 no cambió la sospecha; al restaurar se alcanzó alerta visual. Compatible con baseline; no se midió la frecuencia exacta de consultas físicas. |
| TargetMemory | PASS: ruido y visión actualizan, movimiento visible de `(0,10;0)` a `(0,60;0)`; oclusión retiene; salida a los 0,378 s limpia posición/bandera; mismo objetivo recuperado a los 0,019 s. Valores de baseline F4.1: salida 0,380 s y recuperación 0,008 s, con resolución de frame. Reemplazo no adquirido tras la ventana de observación, sin funcionalidad nueva. |
| Independencia y ciclo de vida | PASS: dos Basic recuerdan `(1,50;0)` y `(31,50;0)` de manera independiente; desactivar/reactivar conserva; daño aceptado, recuperación observada, muerte limpia y reaparición a los 2,360 s limpia. |
| Patrulla, detección, ataque | PASS: sospecha/reacción/alerta, persecución 2,77 u, telégrafo, ataque, impacto y recuperación; pérdida visual, Disengage y retorno a Patrol. Recepción de daño figura NOT_RUN en el coordinador y se comprueba por separado en el caso de ciclo de vida. |
| Aislamiento | PASS de limpieza de raíces, ausencia de persistentes nuevos y restauración de escenas, activa y background en los validadores dirigidos; coordinador restauró escenas. |

Evidencias persistentes: `F42BasicPerceptionIntegration.evidence.txt`, `F42BasicPerceptionClosure.evidence.txt`, `F42BasicTargetMemoryDynamic.evidence.txt`, `F42BasicPerceptionLifecycle.evidence.txt` y `F42BasicPerceptionCombat.evidence.txt`, todas en `Evidencias/EnemyAI/`. Los validadores de percepción y memoria ejecutan también Ranged sin modificarlo; el coordinador seleccionó solo Basic. No se ejecutó toda la batería de enemigos.

## Límites e integridad

No se probaron todas las capas, geometrías, combinaciones de estados, overrides ni frecuencias exactas; `OBSERVED` conserva su clasificación. La saturación continúa como P2 provisional. El diff de producción sigue siendo únicamente las tres delegaciones F4.2-B en Basic, sin modificación adicional en esta intervención. `Perception`, `TargetMemory`, Ranged y `IDamageable.cs` conservaron sus hashes iniciales; no aparecen cambios en otros controladores, prefabs, Animator, escenas o configuración funcional. El log histórico local del coordinador se restauró desde su evidencia persistente idéntica. No se realizó commit ni push.

Recomendación para F4.2-C: revisar los filtros y puntos de llamada específicos de Ranged, conservar sus buffers y políticas, y repetir sus regresiones caracterizadas antes de declarar integración. No se inicia esa fase aquí.

# F4.2-C — integración de Perception en Ranged

**GO_PERCEPTION_RANGED_INTEGRATED**, limitado a las condiciones ensayadas; no autoriza F4.2-D. Rama `main`, HEAD `4f8531d44dacbbd39ccfdfd305f742d9f8f4d133`, índice inicialmente vacío. Los 68 PASS de F4.2-A siguen siendo resultados separados del módulo aislado.

## Diff y compilación

`RangedEnemyAI.cs` conserva como fachadas privadas `IsWithinInitialDetectionRange`, `HasLineOfSightToTarget` e `IsNoiseOccluded`, que delegan en `Perception` pasando orientación, distancias, máscara y buffers originales por instancia (8 visual, 16 acústico). Se eliminó `ShouldIgnoreLineOfSightHit` al usar la lógica equivalente del módulo; no había referencias de Editor a ese método. `IsTargetCollider` permanece para otras operaciones. Puntos de invocación, guardas, adquisición, prioridades, TargetMemory, reloj, estados y combate no se han cambiado. Los validadores de percepción y memoria se ampliaron para añadir `RangedEnemy_Triple` como tercera variante sin cambiar sus criterios ni tolerancias; Basic y Ranged normal se siguen ejecutando.

Unity 6000.5.10f1 recompiló `EchoAfterlight.Gameplay.dll` después del cambio: fuente Ranged 19:59:11, assembly 20:00:15; Tundra PASS 17,22 s, sin errores CS. SHA-256 fuente `613BCB2BFB340E0246FDD558E071371CC12C5554C25D273DCD6A6EF3D0CC55BF`, assembly `F18A6522079A255AAC07EFE5CCE113FE7CD7615F5546A1EDA03DA2CB50DC9043`, comprobados sin cambios tras las pruebas. Los validadores ampliados se compilaron después (11,27 s), sin cambiar el assembly Gameplay. Evidencia: `Evidencias/EnemyAI/F42RangedPerceptionCompilation.evidence.txt`. No se comparó IL formalmente.

## Percepción y memoria por prefab

| Caso | RangedEnemy | RangedEnemy_Triple |
|---|---|---|
| Rango frente/atrás | PASS: rango 7, frente 6,95/7,05 y atrás 3,80/3,90 → dentro/fuera; coincide con F4.0. | PASS con los mismos valores configurados. |
| Visión/filtros | PASS: línea libre, muro, trigger excluido, restauración, máscara capa 2 y aliado `DamageableDummy`, igual a F4.0. | PASS con idénticos criterios en su prefab real. |
| Audición | PASS: ruido con visión ignorado; a 6,1 fuera del radio 6, ocluido a 2 ignorado y libre actualiza memoria. | PASS con los mismos criterios; posición libre observada `(2,49;0,50)` según su montaje. |
| Memoria / contacto original | PASS: actualización visual, retención y limpieza al salir a 0,369 s; contacto original 0,018 s. Baseline F4.0 dinámica: 0,377 y 0,017 s. | PASS: actualización `(1,31;0,74)` → `(1,81;0,74)`, retención, limpieza a 0,364 s y contacto original a 0,018 s. No hay medición F4.0 idéntica de este prefab: no se inventa. |
| Daño y prioridades | OBSERVED: daño visible activa alerta/memoria; oculto o sin objetivo no; Dash prevalece frente a Attack inmediato y HardLanding posterior prevalece. Igual cualitativamente a F4.0 Ranged. | OBSERVED con iguales políticas en el montaje; no se transforma en PASS ni en equivalencia universal. |
| EA-13 | OBSERVED: buffers 8/16, con hijos y muro omitido bajo saturación como en F4.0; sin cambiar consulta ni exigir orden de Physics2D. | OBSERVED con los mismos tamaños y montaje sintético; incidencia en escenas reales desconocida. P2 provisional, sin corrección. |
| Tiempo | OBSERVED escalas 1/0,5/0,25/0/1; a 0 no avanzó tiempo local ni sospecha y al restaurar volvió alerta. Diferencias de muestras y frames respecto a F4.0 quedan registradas. | OBSERVED mismas escalas y congelación/restauración en el montaje. No se midió frecuencia exacta de consultas físicas. |

## Combate, aislamiento y regresión cruzada

Coordinador solo para las dos variantes: **PASS** patrulla, audición, detección, distancia de combate, cancelación por oclusión, memoria y vuelta a patrulla, daño y muerte. Ranged normal: dos proyectiles observados, origen/dirección/velocidad y cadencia PASS; sincronización de animación de ráfaga **NOT_RUN**, pues ese prefab no la usa. Triple: seis proyectiles en dos ráfagas completas, origen/dirección/velocidad, cadencia y sincronización de animación PASS. Son los mismos resultados de estado que F4.1. Prueba adicional Triple: daño y muerte limpian memoria, reaparece a 2,361 s y vuelve a disparar; se observó al menos un proyectil tras reaparición, no una ráfaga completa posterior. Ranged normal reapareció a 2,359 s con memoria limpia.

Comprobación cruzada Basic: PASS rango, visión, ruido ocluido y actualización de memoria; prueba conjunta de dos Ranged y Basic PASS de independencia. Limpieza de raíces, ausencia de persistentes nuevos y restauración de escenas/activa/background PASS; el coordinador restauró escenas. FAIL e INCONCLUSIVE: ninguno en las evidencias nuevas; demás prefabs NOT_RUN. No se repitió la batería de 14.

Evidencias persistentes en `Evidencias/EnemyAI/`: `F42RangedPerceptionIntegration.evidence.txt`, `F42RangedPerceptionClosure.evidence.txt`, `F42RangedTargetMemoryDynamic.evidence.txt`, `F42RangedPerceptionIsolation.evidence.txt`, `F42RangedPerceptionCombat.evidence.txt`, `F42RangedPerceptionTripleRespawn.evidence.txt`, `F42RangedPerceptionAllVariants.evidence.txt`, `F42RangedPerceptionAllVariantsClosure.evidence.txt` y `F42RangedTargetMemoryAllVariants.evidence.txt`.

## Límites, integridad y siguiente paso

Cobertura limitada a geometrías, capas, variantes y estados ensayados; saturación y frecuencia real de consultas no se generalizan. Una ráfaga completa posterior a reaparición de Triple **NOT_RUN**; se comprobó disparo posterior y ráfagas completas por separado. Basic, Perception, TargetMemory y `IDamageable.cs` conservaron hashes iniciales; no hay cambios en otros siete controladores, prefabs, Animator, escenas o configuración funcional. El log histórico del coordinador se restituyó desde su copia persistente. No se hizo commit ni push. Para F4.2-D se recomienda auditar el diff acumulado y las dependencias de validadores, ejecutar la regresión conjunta aplicable y consolidar evidencias; no se inicia aquí.

# F4.2-D — regresión conjunta y consolidación

**GO_F4_2_PERCEPTION_READY_TO_COMMIT**, limitado a las condiciones validadas; no autoriza crear el commit ni iniciar F4.3. Punto de recuperación `4f8531d44dacbbd39ccfdfd305f742d9f8f4d133`. Los 124 PASS de F2 y cuatro PASS complementarios de F3 son históricos; F4.1, los 68 PASS aislados de Perception, las integraciones F4.2 y esta regresión se conservan por separado y no se suman.

## Arquitectura e integridad

API definitiva `Perception.IsWithinInitialDetectionRange`, `HasLineOfSight` e `IsNoiseOccluded`, estática sin estado mutable compartido. El controlador suministra colliders, target, máscara, distancias, orientación y arrays propios; Basic y Ranged conservan arrays de 8 hits visuales y 16 acústicos. Las consultas son `Physics2D.Raycast` con `ContactFilter2D`, máscara original y triggers desactivados. La visión filtra jerarquía propia y aliados `DamageableDummy`, excepto objetivo, y selecciona el hit válido más cercano; la audición excluye propios y objetivo, manteniendo aliados como posibles obstáculos. Las guardas de adquisición, radio, orden de llamadas, prioridades, memoria, estados, combate y reloj permanecen en los controladores.

La revisión estática del diff confirma que las fachadas privadas y sus invocaciones permanecen; los cuerpos de las tres primitivas delegan al módulo. Los filtros y el truncamiento se aplican después de la misma consulta y con el buffer original. EA-13 sigue P2 provisional, sin ampliación ni corrección; las observaciones sintéticas no establecen orden determinista ni incidencia en gameplay. No se ha medido la frecuencia exacta de consultas físicas. Quedan `IsTargetCollider` y filtros de mundo usados por otras funciones y políticas específicas, sin proponer una abstracción universal. No se auditó duplicación de percepción en los otros siete controladores.

TargetMemory, EnemyLocalClock, los siete controladores restantes, prefabs, Animator, clips, escenas y configuración funcional no presentan cambios. Los hashes de `BasicEnemyAI.cs`, `RangedEnemyAI.cs`, `Perception.cs` y `TargetMemory.cs` siguen respectivamente `32A7D5BE5EF3C701FB17C64C4647C51FE6E7C0043BEF659D3DD0A6A72FA5A299`, `613BCB2BFB340E0246FDD558E071371CC12C5554C25D273DCD6A6EF3D0CC55BF`, `3AA8FD53447717842DF3F2DECAD35A59DA5FD157DAD8279261E2233E6DB27F73` y `37AA37D18746465410F603F79AF7EAC7B6ED64C7DE7040E37447AF7F8668CC88`.

## Compilación y resultados conjuntos

Unity 6000.5.10f1: Gameplay compilado a las 20:00:15 después de Basic 19:48:25 y Ranged 19:59:11, SHA-256 `F18A6522079A255AAC07EFE5CCE113FE7CD7615F5546A1EDA03DA2CB50DC9043`, igual al registrado en F4.2-C; las fuentes no cambiaron. La última compilación de Editor fue posterior al validador Triple (20:13:51 frente a 20:13:19), Tundra 18,27 s, sin errores CS; cuatro avisos CS0618 de API obsoleta en ese validador. El Gameplay no se recompiló de nuevo durante esa compilación de Editor; su correspondencia se apoya en hashes, tiempos y la compilación/recarga F4.2-C, sin verificación formal de IL.

| Prefab | Resultado de la regresión |
|---|---|
| BasicEnemy | PASS rango, visión, filtros, audición, memoria, persecución, ataque y retorno; daño/muerte/reaparición e independencia respaldados por la ejecución dirigida F4.2-B. |
| RangedEnemy | PASS rango, visión, filtros, audición, memoria, patrulla y combate, dos proyectiles con origen/dirección/velocidad y cadencia; daño/muerte PASS y reaparición/independencia en evidencia F4.2-C. Sincronización de animación de ráfaga NOT_RUN porque ese prefab no la usa. |
| RangedEnemy_Triple | PASS rango, visión, filtros, audición, memoria, patrulla y combate; dos ráfagas completas, origen/dirección/velocidad, cadencia y sincronización. Prueba dirigida posterior: muerte limpia memoria, reaparición 2,366 s y tres proyectiles distintos posteriores; intervalos 0,844/0,793 s frente a 0,800 s configurados, tolerancia 0,12 s. Antes de morir se destruyeron los proyectiles temporales activos; no se contaron como posteriores. |

Regresión conjunta: coordinador 35 PASS, 17 NOT_RUN y 0 FAIL/INCONCLUSIVE; percepción 25 PASS; memoria 34 PASS; cierre de percepción 4 PASS y 57 OBSERVED; Triple posterior a reaparición 7 PASS. Los conteos incluyen limpieza/restauración y no deben sumarse como una batería nueva. La prueba de independencia ya válida de F4.2-C no se repitió. Los resultados son coherentes con F4.0/F4.1/F4.2-A–C para escenarios equivalentes; en Triple no había baseline previa idéntica de ráfaga después de reaparecer.

Prioridades OBSERVED: Dash se conservó ante Attack inmediato, HardLanding posterior prevaleció; daño visible activó alerta y memoria, oculto o sin objetivo no. En escalas 1/0,5/0,25/0/1 se observó detención local y de sospecha a 0 y restauración. Saturación OBSERVED en geometría sintética: a 15 hijos/18 hits diagnósticos el muro acústico pudo omitirse de 16, coherente con la evidencia anterior; no se exige reproducir una omisión concreta. Escenarios temporales registraron limpieza, cero persistentes nuevos y restauración de escenas/activa/background PASS; el coordinador restauró escenas. No se repitió la batería de 14.

## Evidencias y límites

Evidencias conjuntas: `Evidencias/EnemyAI/F42JointRegression.evidence.txt`, `F42JointPerception.evidence.txt`, `F42JointPerceptionClosure.evidence.txt`, `F42JointTargetMemory.evidence.txt` y `F42TripleBurstAfterRespawn.evidence.txt`; integridad por SHA-256 y lista individual de cambios en `ENEMY_AI_F4_2_COMMIT_MANIFEST.md`. Se recuperó el registro de memoria completado antes de la interrupción y su copia coincide con el original. El log histórico del coordinador se restituyó desde su evidencia persistente. `OBSERVED`, `NOT_RUN` y los avisos no se convierten en PASS.

La equivalencia funcional se limita a estas variantes, geometrías, escalas y estados. No se prueban todas las escenas, overrides o combinaciones; EA-01 y eventuales correcciones EA-09/EA-13 permanecen independientes. No se modificó producción en F4.2-D, no se preparó el índice ni se creó commit o push, y no se inició F4.3.
