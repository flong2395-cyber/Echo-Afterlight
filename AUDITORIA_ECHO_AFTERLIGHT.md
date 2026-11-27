# Auditoría técnica integral — Echo: Afterlight

**Fecha:** 22 de noviembre de 2026  
**Alcance:** proyecto Unity, arquitectura, jugador, enemigos, escenas, renderizado, rendimiento, guardado, Git y dependencia `ECHO_Bunker_Doors`.  
**Método:** inspección estática de assets YAML, GUID, scripts y configuración; compilación separada de ensamblados runtime/editor; y una prueba limitada de arranque en Play Mode.  
**Restricciones respetadas:** no se modificaron sistemas de juego, escenas, prefabs, parámetros, PNG ni partidas; no se hizo commit ni push; no se descartaron cambios locales.

## 1. Resumen ejecutivo

El proyecto tiene una base jugable coherente y modular en sus sistemas principales. Unity puede compilar los ensamblados runtime y editor sin errores, y una ejecución desde `Boot` cargó correctamente `GameplayPersistent` y `Prologue`, restauró el checkpoint `zone01_initial` y produjo **0 errores y 0 advertencias en la consola durante esa ejecución**. El movimiento, combate, transformaciones, enemigos, HUD, recompensas y guardado están implementados, aunque gran parte de su comportamiento completo no dispone de pruebas automatizadas y no se ejercitó exhaustivamente en esta auditoría.

No se encontraron bloqueos P0. Los riesgos principales son la integridad del guardado al reemplazar el archivo, la restauración incondicional de todas las vidas al cargar, la cantidad de assets funcionales aún sin seguimiento en Git y la cobertura incompleta del mapa de zonas declarado. También existe deuda de mantenimiento en clases grandes y lógica repetida entre distintas IA de enemigos.

`Assets/Art/ECHO_Bunker_Doors` **se conserva**. Su sprite cerrado y su Animator Controller tienen referencias directas desde `Assets/Prefabs/World/Navigation/InteractiveWorldTransition.prefab`; borrarlos dejaría referencias rotas. La ausencia de una instancia de ese prefab en las escenas activas actuales no demuestra ausencia de uso dinámico o futuro.

## 2. Inventario

### Entorno y paquetes

| Elemento | Estado observado |
|---|---|
| Unity | `6000.5.10f1 (3bd4f66ad299)` / Unity 6.5 |
| Render Pipeline | Universal RP `17.6.0`, Renderer 2D |
| 2D Animation | `15.1.0` |
| 2D Aseprite Importer | `5.0.3` |
| 2D PSD Importer | `14.0.3` |
| 2D SpriteShape | `15.0.3` |
| Input System | `1.20.0` |
| Timeline | `1.8.13` |
| Test Framework | `1.7.0`, sin tests de proyecto encontrados |
| Visual Scripting | `1.9.12` |

### Volumen de assets

| Tipo | Cantidad aproximada |
|---|---:|
| Scripts C# | 94 (88 runtime, 6 editor; ~22.079 líneas) |
| Prefabs | 41 |
| Escenas | 5, de las cuales 4 están habilitadas en Build Settings |
| Imágenes PNG | 111 |
| Clips `.anim` | 52 |
| Animator Controllers | 16 |
| Assets de configuración | 10 |
| Materiales | 2 |
| Shaders | 2 |
| Archivos `.meta` | 430 |

`Assets/Art` concentra aproximadamente 83,9 MB. No se encontraron archivos individuales superiores a 5 MB ni duplicados binarios exactos en el inventario revisado. `Assets/Audio` está vacío y no se encontraron recursos de audio de producción.

### Escenas y carga

Orden habilitado en `ProjectSettings/EditorBuildSettings.asset`:

1. `Assets/Scenes/Boot.unity`
2. `Assets/Scenes/GameplayPersistent.unity`
3. `Assets/Scenes/Prologue.unity`
4. `Assets/Scenes/Zone01_ImpactSite.unity`

`Boot` contiene cámara, Global Light 2D y `GameBootstrap`. El bootstrap sustituye la escena por `GameplayPersistent` y añade `Prologue`; la escena persistente aporta cámara, jugador, HUD y luz global. `Prologue` contiene geometría, parallax/VFX, cofre, plataforma de transición y las variantes actuales de enemigos. `Zone01_ImpactSite` es todavía una escena pequeña y su retorno heredado a Prologue está desactivado.

### Sistemas y scripts principales

- **Arranque y escenas:** `GameBootstrap`, `SceneTransitionController`, `WorldStructure`, `WorldSpawnPoint`.
- **Jugador:** `PlayerController`, `PlayerCombat`, `PlayerHealth`, `PlayerEnergy`, `PlayerRespawn`, `AbilitySystem`.
- **Transformaciones:** `LastResortAbility` y `EssencePowerAbility`/Seraph.
- **Guardado:** `SaveSystem`, checkpoints, estado de cofres, inventario de recompensas y energía de circuitos.
- **Enemigos:** `BasicEnemyAI`, `BasicEnemyMeleeAI`, `RangedEnemyAI`, `FlyingEnemyAI`, `BlinkMeleeEnemyAI`, `BugCrawlerEnemyAI`, `BurstTurretEnemyAI`.
- **Daño y recompensas:** `DamageableDummy`, contratos de daño, `EnemyEssenceReward`, `PlayerRewardInventory`.
- **UI:** HUD de salud/energía/esencia y presentación de transformaciones.
- **Renderizado/entorno:** URP 2D, perfiles Volume, lluvia, niebla, parallax, agua reflectante y VFX.

### Prefabs de enemigos observados

| Variante | Configuración relevante |
|---|---|
| BasicEnemy | 30 HP, recompensa 1, patrulla 1,5, persecución 2,75, detección 5, ataque corporal/visual heredado |
| BasicEnemy_Melee (Deku) | 30 HP, recompensa 1, patrulla 1,5, persecución 3,5, rango 1,1, cooldown 1,5 y hitbox de espada independiente |
| RangedEnemy | 4 HP, recompensa 10, proyectil velocidad 6/daño 1, cooldown 1,5 |
| RangedEnemy_Triple | 4 HP, recompensa 10, ráfaga de 3, `ForestProjectile` velocidad 6/daño 1 |
| FlyingEnemy / 02 / 03 | 4 HP, recompensa 10, patrulla 1,5, persecución 2,5; arte separado |
| BlinkMelee | Teletransporte, patrulla y combate melee; 4 HP/recompensa 10 |
| BugCrawler | Desplazamiento sobre superficies; 3 HP/recompensa 10 |
| BurstTurret | Máquina de estados desplegar → ráfaga → replegar |

## 3. Estado de los sistemas

La palabra “verificado” se limita a comprobaciones realmente ejecutadas; no implica cobertura completa del gameplay.

| Sistema | Clasificación | Evidencia / alcance |
|---|---|---|
| Compilación runtime | Funcional y verificado | 0 errores, 29 warnings de compilador, principalmente campos serializados `CS0649` |
| Compilación editor | Funcional y verificado | 0 errores, 85 warnings; principalmente `CS0649` y dos `CS0618` |
| Boot y carga inicial | Funcional y verificado | Play Mode: carga aditiva de `GameplayPersistent` + `Prologue`, checkpoint restaurado, consola 0/0 |
| Movimiento de Echo | Implementado, pendiente de pruebas completas | Aceleración, desaceleración, salto, coyote time, buffer, dash, wall slide/jump y física presentes en `PlayerController` |
| Combate A1/A2/A3 | Implementado, pendiente de pruebas completas | Combo, buffering, hitboxes, VFX y ataques direccionales presentes en `PlayerCombat`; no se ejercitó cada ataque |
| Salud, energía, vidas y HUD | Implementado, pendiente de pruebas completas | Eventos y referencias presentes; HUD resuelve referencias nulas en `Awake` |
| Last Resort / Shadow | Implementado, pendiente de pruebas completas | Condición de última vida y ≤25 % HP, drenaje/modificadores y salida definidos |
| Seraph / EssencePower | Implementado, pendiente de pruebas completas | Requiere esencia completa, duración 150 s, drenaje energético, exclusión mutua con Last Resort |
| BasicEnemy | Implementado, pendiente de pruebas completas | Prefab y estados configurados; no se alteró |
| BasicEnemy_Melee | Funcional en pruebas anteriores; no revalidado por completo aquí | Idle/Patrol/Chase/Attack/Recovery/Return y hitbox de espada independientes |
| Enemigos ranged/flying/variantes | Implementado, pendiente de pruebas completas | Prefabs, IA, daño, recompensas y respawn presentes |
| Guardado/carga | Parcialmente verificado | Carga real de checkpoint validada; no se hicieron pruebas destructivas, corrupción ni cierre forzado |
| Recompensas/cofres | Implementado, pendiente de pruebas completas | Estado serializable y recompensa conectados; no se abrió cada cofre/enemigo |
| Renderizado URP 2D | Funcional y verificado parcialmente | Prologue se renderizó en Play; no se perfiló GPU ni todas las escenas |
| Audio | No implementado o sin contenido de producción | Carpeta `Assets/Audio` vacía |
| Zonas 03–10 y EchoRefuge | No implementado en Build Settings | Declaradas en el catálogo, sin escenas disponibles en la build actual |
| Pruebas automatizadas | No implementado | No se encontraron tests de proyecto |

### Jugador Echo

`PlayerController` incluye movimiento horizontal con aceleración/deceleración, salto con coyote time y jump buffer de 0,12 s, dash (velocidad 16, duración 0,15, cooldown 0,35), wall slide/jump y tratamiento de agua/superficies. La escena persistente sobrescribe la velocidad horizontal habitual a 6. No se observaron cambios de escala usados como movimiento.

`PlayerCombat` centraliza A1/A2/A3, temporización a 24 FPS, seis frames por ataque, buffer de combo, hitboxes por consultas físicas, impacto/VFX y habilidades adicionales. Los VFX de impacto se reutilizan mediante pool; el código de combate es funcionalmente rico pero grande y con alto coste de mantenimiento.

`PlayerHealth` aplica invulnerabilidad (0,75 s), dash/inmunidad, escudo y modificadores de Last Resort. `PlayerEnergy` usa máximo 100. `AbilitySystem` inicializa habilidades y añade los componentes de transformación si faltan. Seraph y Last Resort son mutuamente excluyentes y tienen restauración explícita de estado al finalizar.

### Enemigos

Las IA comparten una arquitectura reconocible: adquisición del jugador, línea de visión cuando procede, movimiento por Rigidbody2D/casts, orientación, ataque, muerte, recompensa y respawn. `BasicEnemy_Melee` separa correctamente el daño de espada del collider corporal y conserva un máximo de impacto por ataque. `RangedEnemy_Triple` usa su prefab y proyectil propios, manteniendo intacto el `RangedEnemy` original.

No se encontraron `m_Script: {fileID: 0}` ni `m_SourcePrefab: {fileID: 0}` en escenas/prefabs revisados. La búsqueda estática de referencias no sustituye la validación runtime de objetos creados por código o cargados por nombre.

## 4. Problemas encontrados

### AUD-001 — Las vidas no se conservan al cargar

- **Severidad:** alta.
- **Archivo y línea:** `Assets/Scripts/Player/SaveSystem.cs:36-38`, `Assets/Scripts/Player/PlayerRespawn.cs:339-353`.
- **Evidencia:** `SaveGameData` persiste salud, energía y esencia, pero no el número actual de intentos; `ApplySaveData` termina llamando a `RestoreFullAttempts()`.
- **Impacto:** cargar una partida restaura todas las vidas aunque el jugador hubiera consumido intentos. Puede contradecir la progresión esperada.
- **Recomendación:** decidir explícitamente si las vidas deben persistir. Si sí, versionar el formato, guardar el contador y migrar partidas antiguas con un valor por defecto seguro.

### AUD-002 — Reemplazo del guardado con ventana de pérdida de datos

- **Severidad:** alta.
- **Archivo y línea:** `Assets/Scripts/Player/SaveSystem.cs:199-206`.
- **Evidencia:** se escribe un temporal, se elimina el guardado anterior y después se mueve el temporal; una interrupción entre `File.Delete` y `File.Move` deja al usuario sin el último guardado válido. El `catch` no registra la excepción.
- **Impacto:** pérdida de progreso ante fallo de disco, cierre o excepción en el reemplazo.
- **Recomendación:** usar reemplazo atómico con copia de respaldo cuando la plataforma lo permita y registrar el error sin exponer datos sensibles.

### AUD-003 — Catálogo mundial mayor que las escenas incluidas

- **Severidad:** media.
- **Archivo y línea:** `Assets/Scripts/World/WorldZoneId.cs:8-16`, `ProjectSettings/EditorBuildSettings.asset`.
- **Evidencia:** se declaran Zone03–Zone10 y EchoRefuge, pero solo Boot, GameplayPersistent, Prologue y Zone01 están en la build.
- **Impacto:** cualquier transición futura/activada a una zona ausente será rechazada por la comprobación de carga. En el flujo activo auditado no provocó un fallo.
- **Recomendación:** tratar el catálogo como hoja de ruta y añadir cada escena solo cuando exista y tenga spawn validado; incluir una prueba de coherencia catálogo/build.

### AUD-004 — Retorno heredado de Zone01 incompleto

- **Severidad:** media.
- **Archivo y línea:** `Assets/Scenes/Zone01_ImpactSite.unity:228-286`, `Assets/Scenes/Prologue.unity`.
- **Evidencia:** el objeto de retorno está desactivado y apunta a un spawn de Prologue que no figura entre los spawns actuales de esa escena.
- **Impacto:** no afecta al flujo actual porque está desactivado; si se activa sin corregirlo, la transición no podrá resolver el destino esperado.
- **Recomendación:** definir el spawn de retorno o retirar conscientemente el objeto legado antes de habilitarlo.

### AUD-005 — Sin cobertura automatizada del gameplay

- **Severidad:** media.
- **Archivo y línea:** estructura del proyecto / ausencia de tests bajo `Assets`.
- **Evidencia:** el paquete Test Framework está instalado, pero no se encontraron suites EditMode/PlayMode propias.
- **Impacto:** alto riesgo de regresión en guardado, combos, transformaciones, transiciones y múltiples IA.
- **Recomendación:** empezar por tests pequeños de datos/estados y una smoke test PlayMode de Boot, transición y daño/recompensa.

### AUD-006 — Assets funcionales sin seguimiento en Git

- **Severidad:** media.
- **Archivo y línea:** estado Git inicial/final.
- **Evidencia:** la nueva IA melee, prefab Deku, controlador, clips, scripts de hitbox/relay y recursos Forest aparecen como `??`.
- **Impacto:** pueden perderse o no llegar a otros entornos si se trabaja o distribuye desde el repositorio.
- **Recomendación:** revisar el conjunto como una unidad, confirmar sus `.meta` y versionarlo en un commit posterior deliberado. Esta auditoría no hace commit.

### AUD-007 — Clases grandes y lógica de IA repetida

- **Severidad:** media.
- **Archivo y línea:** `PlayerCombat.cs` (~2.902 líneas), `RangedEnemyAI.cs` (~1.944), `BasicEnemyAI.cs` (~1.606), `PlayerController.cs` (~1.235).
- **Evidencia:** adquisición de objetivo, LOS, movimiento, orientación, muerte/respawn y temporizadores se repiten entre varias IA; combate y movimiento concentran muchas responsabilidades.
- **Impacto:** correcciones inconsistentes y mayor coste de pruebas/mantenimiento.
- **Recomendación:** no refactorizar de forma masiva ahora. Extraer solo contratos o utilidades cuando una tarea funcional obligue a tocar dos implementaciones equivalentes y exista cobertura.

### AUD-008 — API obsoleta en el controlador visual de Zone01

- **Severidad:** baja.
- **Archivo y línea:** `Assets/Scripts/World/Zone01GothicNightController.cs:161`.
- **Evidencia:** las compilaciones editor señalan `CS0618` en la consulta `FindObjectsByType` usada.
- **Impacto:** no impide compilar, pero puede romper al actualizar Unity.
- **Recomendación:** migrar a la sobrecarga recomendada en una tarea aislada y validar que incluye objetos inactivos con el mismo orden.

### AUD-009 — Una única Sorting Layer para todo el proyecto

- **Severidad:** baja.
- **Archivo y línea:** `ProjectSettings/TagManager.asset:41-43`.
- **Evidencia:** solo existe `Default`; la composición depende de `sortingOrder`.
- **Impacto:** aumenta el riesgo de conflictos visuales al crecer fondos, personajes, VFX, foreground y UI en mundo.
- **Recomendación:** diseñar una jerarquía mínima de capas antes de ampliar escenarios, con migración visual controlada por escena.

### AUD-010 — Texturas con límite de importación 8192

- **Severidad:** media (riesgo potencial; no perfilado).
- **Archivo y línea:** `Attack1.png.meta:52`, `Attack2.png.meta:52`, `Attack3.png.meta:52`, `Forestattack.png.meta:58`.
- **Evidencia:** cuatro spritesheets permiten 8192 y algunas plataformas conservan ese límite.
- **Impacto:** posible uso elevado de memoria y tiempo de carga en equipos modestos; el tamaño real debe confirmarse con Memory Profiler/build de destino.
- **Recomendación:** medir primero y ajustar plataforma/compresión solo con evidencia visual y de memoria.

### AUD-011 — Consultas y asignaciones evitables en rutas de daño

- **Severidad:** media (riesgo potencial; no perfilado).
- **Archivo y línea:** `Assets/Scripts/Player/PlayerHealth.cs` (consultas `GetComponents<MonoBehaviour>()` en la ruta de daño) y disparos de `RangedEnemyAI`.
- **Evidencia:** la lista de componentes se construye repetidamente cuando Echo recibe daño; los proyectiles se instancian/destruyen, mientras los VFX sí están agrupados.
- **Impacto:** picos de GC/CPU si la frecuencia de daño o proyectiles crece.
- **Recomendación:** medir con Profiler; cachear receptores estables y valorar pool de proyectiles únicamente si aparece presión real.

### AUD-012 — Perfil de calidad activo muy bajo en el editor

- **Severidad:** baja (configuración a verificar).
- **Archivo y línea:** `ProjectSettings/QualitySettings.asset:7,25,32`.
- **Evidencia:** `m_CurrentQuality: 0`, AA 0 y VSync 0 en el primer nivel.
- **Impacto:** las validaciones visuales pueden no representar el perfil objetivo; también puede ocultar o exagerar costes.
- **Recomendación:** documentar el perfil por plataforma y probar al menos el mínimo y el objetivo; no cambiarlo globalmente solo para ocultar advertencias o mejorar una captura.

## 5. Deuda técnica

- Las clases centrales de jugador y varias IA son monolíticas. La prioridad es añadir cobertura y documentar invariantes antes de extraer módulos.
- Las IA duplican patrones de detección, orientación, casts, muerte, recompensa y respawn. Una base común rígida podría introducir regresiones; convienen servicios pequeños y optativos.
- Hay scripts con cero referencias serializadas estáticas, como controladores visuales o habilidades que pueden añadirse por código. **No se consideran abandonados solo por esa señal.**
- No se detectaron duplicados binarios exactos, `.meta` huérfanos ni assets sin `.meta`.
- Los dos asmdef (`Core` y `Gameplay`) mantienen una dependencia unidireccional; numerosos scripts permanecen en `Assembly-CSharp`. No se confirmó un ciclo entre ensamblados.
- Nombres y estructura presentan inconsistencias menores (`SitDaown`, `Proyectile`, mezcla de idiomas y carpetas de variantes), pero renombrar assets Unity sin una tarea específica es innecesariamente arriesgado.
- `Assets/Audio` está preparado como carpeta pero vacío; audio debe planificarse como sistema/contenido, no como limpieza.

## 6. Rendimiento

### CPU y GC

- Se identificaron numerosos `Update`, `FixedUpdate` y `LateUpdate`; su presencia es esperable en controladores y VFX, pero debe medirse en escena de carga representativa.
- `FindAnyObjectByType` aparece sobre todo en inicialización o como fallback, no como patrón general por frame.
- La ruta de daño de `PlayerHealth` consulta componentes repetidamente y los proyectiles ranged no usan pool: riesgos potenciales, no cuellos confirmados.
- Los VFX de impacto sí reutilizan instancias, lo que reduce churn durante combos.

### GPU y overdraw

- URP 2D está configurado con render scale 1, MSAA 1 y SRP Batcher activo.
- Prologue combina parallax, lluvia, niebla/esporas, luces 2D, perfiles Volume y varias capas de sprites; hay riesgo de overdraw en hardware integrado, no medido.
- Los perfiles globales usan Bloom, Vignette, Color Adjustments y otros ajustes con intensidades moderadas. Validar con GPU Profiler antes de recortar calidad.
- Una única Sorting Layer obliga a ordenar por enteros y dificulta diagnosticar composición.

### Memoria y carga

- No hay archivos individuales de más de 5 MB, pero cuatro spritesheets permiten importación 8192.
- `Assets/Art` concentra la mayor parte del tamaño; conviene generar un reporte de tamaño de build y usar Memory Profiler en Prologue antes de optimizar.
- No se encontraron Addressables configurados. `Resources` contiene recursos concretos y el código usa cargas por nombre para algunos VFX; estas dependencias dinámicas deben conservarse al limpiar.

## 7. Estado de Git

- **Rama:** `main`.
- **Remoto:** `origin` → `https://github.com/flong2395-cyber/Echo-Afterlight.git`.
- **Relación con `origin/main`:** 0 commits por delante, 0 por detrás en el momento de la auditoría.
- **HEAD inicial:** `a83c533…` (21 de noviembre de 2026).
- **Estado:** árbol de trabajo sucio antes de iniciar la auditoría.
- **`.gitignore`:** plantilla Unity adecuada; ignora `Library`, `Temp`, `Obj`, builds, logs y `UserSettings`.
- **Metadatos:** 0 assets sin `.meta` y 0 `.meta` huérfanos en el escaneo realizado.

Cambios locales preexistentes destacados:

- Modificados: animaciones/controlador Forest, builder Forest, `EnemyProjectile.prefab`, `RangedEnemy_Triple.prefab`, `Chest.prefab`, `Prologue.unity`, `EnemyProjectile.cs` y `RangedEnemyAI.cs`.
- Sin seguimiento: controlador y recursos `BasicEnemy_Melee`/Deku, clips y controlador ForestProjectile, spritesheets Forest, builders, prefab melee, prefab ForestProjectile y scripts melee/hitbox/relay.
- Cambio creado por esta auditoría: únicamente `AUDITORIA_ECHO_AFTERLIGHT.md`.

No se ejecutó `reset`, `clean`, `restore`, commit ni push. Los cambios preexistentes se preservaron.

## 8. Eliminación de ECHO_Bunker_Doors

### Ubicación e inventario

Ubicación: `Assets/Art/ECHO_Bunker_Doors` y su `Assets/Art/ECHO_Bunker_Doors.meta`.

| Recurso | GUID |
|---|---|
| `BunkerDoor_01_Closed.png` | `21ec872565a40c545a8033af2f3083f0` |
| `BunkerDoor_02_Activating.png` | `86691cc30a4616b42a7814f4faba4459` |
| `BunkerDoor_03_Open.png` | `ed3d9d87d76806542bfbb5668a0de6ed` |
| `BunkerDoor_04_OpenDark.png` | `9df5d47ab32d50e4582cc1864cb62184` |
| `Animations/BunkerDoor_Idle.anim` | `ca1501…` |
| `Animations/BunkerDoor_Open.anim` | `16c40…` |
| `Animations/BunkerDoor.controller` | `452c83b047574a55823088c42f035984` |
| Carpeta raíz | `cdb2ca…` |

Los GUID abreviados son suficientes para identificar el resultado documental; los valores completos permanecen en sus `.meta`.

### Referencias detectadas

- `Assets/Prefabs/World/Navigation/InteractiveWorldTransition.prefab:69` referencia el sprite cerrado (`21ec872…`).
- `Assets/Prefabs/World/Navigation/InteractiveWorldTransition.prefab:87` referencia el Animator Controller (`452c83…`).
- El controlador referencia los clips, y los clips referencian los cuatro sprites dentro de la carpeta.
- No se localizaron referencias por ruta/nombre desde scripts, ni entradas Addressables. `Assets/Resources` no contiene estos recursos.
- No se encontró una instancia serializada del prefab en las cuatro escenas activas, pero el prefab es un asset funcional versionado y podría instanciarse o reutilizarse posteriormente.

### Decisión

**Conservada; no eliminada.** Existen dependencias directas y borrarla violaría la condición de no dejar referencias rotas. La eliminación segura requiere primero una decisión de diseño explícita: retirar o rediseñar `InteractiveWorldTransition.prefab`, o confirmar que el propio prefab está obsoleto y autorizar su retirada. Después se debe repetir el escaneo de GUID y la validación de escenas/prefabs. No se sustituirán automáticamente estos recursos por otros.

## 9. Plan de prioridades

### P0 — Crítico

- No se identificaron fallos que impidan compilar o arrancar el flujo actual.

### P1 — Alto

1. Definir y corregir la persistencia de vidas (`AUD-001`).
2. Hacer atómico y diagnosticable el reemplazo del archivo de guardado (`AUD-002`).
3. Proteger en Git el conjunto funcional melee/Forest actualmente sin seguimiento (`AUD-006`) después de revisión humana.
4. Añadir smoke tests de Boot, guardado/carga, daño, muerte y recompensa.

### P2 — Medio

1. Completar y validar la navegación Prologue ↔ Zone01 antes de activar el retorno.
2. Mantener sincronizados catálogo de zonas, Build Settings y spawns.
3. Perfilar Prologue en CPU/GPU/memoria y decidir con datos sobre pools/texturas/postprocesado.
4. Añadir pruebas de estados a BasicEnemy_Melee, RangedEnemy_Triple y transformaciones.
5. Reducir duplicación de IA solo al tocar funcionalmente esos sistemas.

### P3 — Bajo

1. Migrar la API obsoleta de `Zone01GothicNightController`.
2. Diseñar Sorting Layers antes de ampliar el contenido visual.
3. Normalizar nombres únicamente mediante movimientos Unity controlados.
4. Documentar perfiles de calidad por plataforma y planificar audio.

## 10. Hoja de ruta propuesta

### Etapa 1 — Seguridad de progreso

- Acordar semántica de vidas guardadas.
- Introducir guardado atómico, backup y prueba de migración de versión.
- Crear tests EditMode para serialización y PlayMode para carga de checkpoint.

### Etapa 2 — Cerrar el vertical slice Prologue/Zone01

- Completar el retorno y los spawns bidireccionales.
- Ejecutar un recorrido manual: Boot → Prologue → Zone01 → retorno, muerte/respawn, cofre y recarga.
- Validar todos los enemigos presentes en Prologue contra A1/A2/A3, dash, Seraph y Last Resort.

### Etapa 3 — Estabilización del combate

- Añadir pruebas por estados para BasicEnemy, Deku, ranged triple y flying.
- Medir proyectiles, VFX e impacto antes de implementar pools adicionales.
- Separar responsabilidades de `PlayerCombat` de forma incremental y con pruebas.

### Etapa 4 — Rendimiento y presentación

- Capturar perfiles de CPU/GPU/memoria en hardware objetivo.
- Ajustar límites/compresión de texturas, overdraw, luces y Volume según mediciones.
- Definir Sorting Layers y perfiles de calidad por plataforma.
- Integrar audio y validar presupuesto de memoria/carga.

### Etapa 5 — Expansión mundial

- Crear e incorporar zonas en orden, cada una con escena, spawns, transición, iluminación, prueba de carga y entrada en Build Settings.
- No habilitar IDs del catálogo como destinos jugables hasta que la escena correspondiente sea cargable.

## Validaciones ejecutadas y límites

### Ejecutado

- Inventario de Assets y recuento de tipos.
- Auditoría Git, rama/remoto, `.gitignore` y cambios locales.
- Comprobación de pares asset/`.meta` y `.meta` huérfanos.
- Búsqueda de GUID, rutas, nombres, Resources y Addressables para `ECHO_Bunker_Doors`.
- Escaneo estático de scripts, prefabs, escenas, Build Settings, URP, Quality y paquetes.
- Búsqueda de Missing Scripts y Missing Prefabs serializados.
- Compilación runtime: 0 errores.
- Compilación editor: 0 errores.
- Play Mode desde `Boot`: carga de `GameplayPersistent` y `Prologue`, restauración de `zone01_initial`, 3 logs, 0 warnings, 0 errors.

### Pendiente

- Recorrido completo con control del jugador y pruebas de A1/A2/A3, dash, wall movement y todas las habilidades.
- Ataque, daño, muerte, recompensa y respawn de cada enemigo/variante.
- Transiciones bidireccionales y todas las condiciones de fallback.
- Guardado bajo corrupción, falta de espacio, cierre forzado y migración de versión.
- Perfil CPU/GPU/memoria y build ejecutable de plataforma objetivo.
- Validación visual sistemática de Sorting, postprocesado y todos los VFX.

Estas pruebas pendientes no se declaran superadas.
