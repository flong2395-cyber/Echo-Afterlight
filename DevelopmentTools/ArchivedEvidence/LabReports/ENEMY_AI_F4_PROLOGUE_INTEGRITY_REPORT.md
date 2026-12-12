# F4.5-A.1 — investigación de integridad de Prologue

**INCONCLUSIVE_PROLOGUE_CHANGE_ORIGIN** · clasificación **INCONCLUSIVE_NO_PREVIOUS_SNAPSHOT**. No se halló una copia verificable con el SHA-256 anterior en las ubicaciones examinadas. Por tanto no puede determinarse qué cambió exactamente entre ambos hashes ni atribuir autoría o causa. No se acepta automáticamente el nuevo hash.

## Estado inicial

Rama `main`, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío. Archivo `Assets/Scenes/Prologue.unity`, 199.128 bytes, última modificación informada por sistema `2026-12-02 19:15:00 UTC`; SHA-256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Hash protegido previamente registrado `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`. Git: escena modificada, EXCLUDE / UNKNOWN_ORIGIN. Las 11 evidencias originales excluidas coinciden con los hashes del manifiesto F4.4. Informe de locomoción no rastreado ya existía al iniciar.

## Referencias y comparación

Informes F4.4 y manifiesto registran el hash anterior, no su contenido. `RecoveryBackups/2026-11-21_Prologue-zeroed/Prologue.unity.corrupt-all-zeroes` es una copia dañada distinta, SHA-256 `7507BAB7AB3F1E47C7FD6FA5E59D176D2290248D82C27B759E0FA6DF280BF62D`; su manifiesto documenta recuperación histórica desde otro blob con SHA-256 `D4FA59AF17C8045C10B57E071106823BF597B713DD5AA7FDE7912244D4CEAC7C`. La copia `.codex-forest-archer-verify/Assets/Scenes/Prologue.unity` tiene SHA-256 `F0A30375D50926B84C2BDAB9C66ABF67372ED16A3002D5A2BE4318D7A3C5C6C7` y Git blob `d3edf9f0d0853bb41751adc31b9f6b8815b41d08`, igual al blob HEAD. Se buscaron nombres Prologue en el workspace, incluidos ignorados, y backups existentes; no se asegura inexistencia de otras copias externas o entre todos los objetos Git inaccesibles. `git fsck` mostró blobs inalcanzables, sin identificación completa de su contenido; no se atribuye a ellos el hash anterior.

Como referencia secundaria únicamente, `git diff` frente a HEAD muestra 120 líneas añadidas y ninguna eliminada: dos `PrefabInstance` en SceneRoots, `BasicEnemy_ForestAssassin` (GUID `ef89ae2c046fc9f4a8e0f8ee819ef6c4`, posición −24,868853/−16,366) y `BasicEnemy_Melee` (GUID `55d63b9f77be4c47816ef81a47bb81b5`, posición −25,575203/−16,07887; sorting order 4). Los GUID coinciden con los meta de sus prefabs. Son diferencias potencialmente funcionales frente a HEAD, no prueba de que ambas sean nuevas frente al hash protegido. No aparecen cambios de cámaras, luz, cinemáticas, Timeline o configuración en ese diff; esto no acredita ausencia de cambios entre los dos hashes locales sin snapshot anterior.

Actual y copia equivalente a HEAD son UTF-8 decodificable, sin BOM, finales LF únicamente: 7.407 y 7.287 LF respectivamente; la actual conserva cabeceras/objetos YAML de Unity. La diferencia frente a HEAD no se explica únicamente por finales de línea. No se realizó comparación binaria con el hash anterior inexistente; el diff de HEAD es referencia secundaria, no reconstrucción.

## Origen y recomendación

La hora de modificación posterior al commit F4.4 (`19:08:27 UTC`) es una pista temporal, no prueba de autoría. `Logs/Editor.log` contiene cargas/apertura y reimportación de Prologue, además de restauraciones de escenas de respaldo; no acredita quién guardó ni demuestra que alguna operación produjera este contenido. No hay evidencia suficiente para distinguir guardado manual, autosave, reserialización, validador u otra herramienta externa; los registros examinados no permiten correlación causal concluyente. No se ejecutó Unity en esta intervención.

Recomendación **C**: mantener EXCLUDE y solicitar revisión del usuario de las dos instancias frente a HEAD; si no aparece el snapshot exacto, proponer nueva línea base condicionada con decisión explícita. Una eventual recuperación desde copia exacta requiere autorización posterior. No restaurar HEAD automáticamente: podía existir trabajo local anterior no representado por HEAD.

## Integridad final

Prologue permanece en el SHA-256 inicial `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; 11 evidencias originales intactas; índice vacío. No se modificó producción. Únicos documentos autorizados de esta intervención: este informe y la referencia añadida al informe de locomoción. No se ejecutaron pruebas, commit ni push.

# F4.5-A.2 — identificación de instancias frente a HEAD

**REVIEW_PROLOGUE_USER_CONFIRMATION_REQUIRED.** Las dos instancias son raíces activas serializadas; no hay prueba concluyente de su origen ni de cuándo se añadieron respecto al hash protegido anterior. La comparación es únicamente frente a HEAD. Se recomienda **B**: solicitar confirmación del usuario sobre su finalidad; mantener Prologue excluida y no eliminar ni aceptar automáticamente una nueva línea base.

## Forest Assassin

- Nombre exacto en jerarquía: `BasicEnemy_ForestAssassin`; raíz de escena, sin padre (`m_TransformParent` fileID 0), PrefabInstance de escena **fileID 33113467**. Prefab `Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab`, GUID `ef89ae2c046fc9f4a8e0f8ee819ef6c4`, fuente prefab fileID 100100000; GameObject fuente 4450473918105288407 y Transform fuente 5079143732180528964.
- Posición mundial/local por ser raíz **(−24,868853, −16,366, 0)**; rotación quaternion (0,0,0,1), Euler hint (0,0,0); escala heredada del prefab (1,1,1). Activo heredado `m_IsActive=1`; layer 0, Untagged.
- Jerarquía heredada: `ForestAssassin Visual` y `ForestAssassin Attack Hitbox`. Raíz: Transform, Rigidbody2D cinemático con gravedad 0, BoxCollider2D habilitado, DamageableDummy y ForestAssassinAI habilitados. Visual: SpriteRenderer, Animator y ForestAssassinAnimationRelay; hitbox: BoxCollider2D trigger inicialmente deshabilitado y MeleeWeaponHitbox habilitado. Hijo activo no significa collider de ataque armado.
- Overrides de escena: nombre, posición, rotación y Euler hint; sin overrides de escala, activo, IA, componentes añadidos/eliminados ni hijos añadidos/eliminados. Valores de IA heredados: patrulla 1,5, radio 3, detección 20, pérdida 26, persecución 9, blink 4 / cooldown 2,5, ataque rango 1,15 / daño 1 / cooldown 0,8; salud 50. Target serializado null, búsqueda runtime; hitbox, Animator y visual enlazados dentro del prefab. Ningún override de referencia externa a objeto de escena; la instancia aparece en SceneRoots, sin otra referencia explícita por su fileID en la escena. Esto no excluye búsquedas dinámicas.
- **UNKNOWN_ORIGIN**. Los validadores F44B4/F44B41/F44B42 usan el mismo prefab, pero F44B41 y F44B42 renombran a `F44B41 enemigo` y `F44B42 enemy`; F44B4 instancia en escenario vacío y temporal. El validador histórico usa `Validation Forest Assassin` en (0,0,0). No se hallaron las coordenadas exactas en búsquedas de código Editor y logs disponibles. Son diferencias de montaje, no prueba de colocación del usuario ni exclusión definitiva de otros procedimientos.

## Basic Melee / Deku

- Nombre exacto: `BasicEnemy_Melee`; raíz sin padre, PrefabInstance de escena **fileID 1734750260**. Prefab `Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee.prefab`, GUID `55d63b9f77be4c47816ef81a47bb81b5`, fuente prefab fileID 100100000; GameObject fuente 630000, Transform 630001. Es el prefab base denominado **Deku** por `EnemyAICloseoutValidator` y los builders de variantes; no es el prefab `BasicEnemy_Melee_Champes` ni `BasicEnemy_Plant`.
- Posición mundial/local **(−25,575203, −16,07887, 0)**; quaternion (0,0,0,1), Euler hint (0,0,0); escala heredada (0,9,1,5,1). Activo heredado `m_IsActive=1`; layer 0, Untagged.
- Jerarquía heredada: `Visual`, `Basic Enemy Alert Indicator` y `Sword Hitbox`. Raíz: Transform, Rigidbody2D cinemático gravedad 0, BoxCollider2D habilitado, DamageableDummy y BasicEnemyMeleeAI habilitados. Visual: SpriteRenderer, Animator y relay de animación; indicador: SpriteRenderer inicialmente deshabilitado y componente indicador; hitbox: BoxCollider2D trigger inicialmente deshabilitado y MeleeWeaponHitbox habilitado.
- Overrides: nombre, posición, rotación/Euler hint y `Visual` SpriteRenderer fileID fuente 640002 `m_SortingOrder=4` frente a 3 en prefab. Sin override de escala, activo, configuración IA o referencias; sin componentes o hijos añadidos/eliminados. IA heredada: patrulla 1,5, radio 2,5, detección 5, pérdida 7, persecución 3,5, retorno 1,5, rango ataque 1,1, daño 1, cooldown 1,5; salud 30. Referencias de hitbox, Animator y visual son internas al prefab; sin referencia externa de escena en overrides ni otra referencia explícita al fileID de instancia fuera de SceneRoots. La adquisición dinámica del objetivo no se excluye.
- **UNKNOWN_ORIGIN**. F44BTemporalLimits instancia ese prefab en escena temporal vacía, con dos copias y comprobación de limpieza; otros validadores usan el mismo prefab para Recovery/Animator. Compartir prefab no demuestra procedencia. No se hallaron coordenadas exactas en búsqueda de fuentes Editor y logs disponibles; otros montajes o acciones no quedan descartados.

## Impacto potencial y límites

Al estar activos y tener controladores y colisionadores habilitados, ambos **podrían** ejecutar IA, detectar/interactuar con el jugador y causar daño si se cumplen sus condiciones de objetivo, estados, alcance, colisiones y eventos. También podrían aparecer visualmente o afectar la composición y el encuadre si cámara/secuencia los incluye. No se observó gameplay: no se acredita activación efectiva, daño real, aparición en cámara, interferencia con cinemáticas ni permanencia inactiva. No se identifican referencias directas de estas instancias a cámaras o Timeline en los overrides; la geometría y encuadre dinámico requieren revisión visual posterior.

Para identificación manual en Unity: buscar los nombres anteriores en la raíz de Prologue y verificar sus posiciones; no abrir ni modificar la escena como parte de esta intervención. Sin snapshot del hash anterior, no se puede afirmar que estas instancias se añadieran en el cambio reciente ni atribuirles autoría.

## Integridad F4.5-A.2

Rama main, HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, índice vacío. Prologue permanece SHA-256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`, hash observado, no línea base aprobada. Las 11 evidencias originales excluidas coinciden con el manifiesto. No se ejecutó Unity ni pruebas, ni se cambió producción; solo se amplió este informe.

# F4.5-A.3 — resolución autorizada de conservación

**GO_PROLOGUE_RETENTION_APPROVED_WITH_LIMITATIONS.** El propietario autoriza conservar `BasicEnemy_ForestAssassin` y `BasicEnemy_Melee` (Deku): **USER_RETENTION_APPROVED**, sin eliminar, desactivar ni reposicionar. Origen histórico de ambas: **UNKNOWN_ORIGIN**; investigación causal **INCONCLUSIVE**. La autorización no acredita autoría de colocación. Prologue sigue **EXCLUDE**.

Referencia histórica SHA-256 `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB`; referencia protegida para intervenciones posteriores Enemy AI 2.0, verificada antes de esta actualización: `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA` (**APPROVED_WITH_LIMITATIONS**). No supone equivalencia funcional entre versiones. Se cierra la investigación extraordinaria con sus límites y evidencias históricas intactos.
