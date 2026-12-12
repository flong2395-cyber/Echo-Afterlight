# Enemy AI — consolidación C3

**Estado: C3 parcialmente verificada. No se emite GO_C3_ALL_CANDIDATES_CONSOLIDATED.** Los seis candidatos están disponibles en este proyecto y Unity compiló, pero la comprobación de ausencia de cambios en Plant es inconclusa: entró en Chase con ambos flags false y desplazamiento medido 0,00 en dos ejecuciones aisladas. Sin referencia equivalente previa no puede determinarse si es comportamiento esperado o regresión. `baselineValid=false`.

## Clasificación

| Candidato | Estado | Resultado |
|---|---|---|
| Champes F6.2 | INTEGRATED_ACTIVE | `requireVisibleTargetToStartAttack=false` por defecto y `true` solo en prefab Champes. Persecución, oclusión, reanudación, hitbox y daño 5→4 observados. La protección frente a efectos compartidos en Plant queda inconclusa. |
| Forest Archer F6.1 | INTEGRATED_DISABLED | `tacticalPilotEnabled=false`; prefab sin activación. En escenario aislado atacó con piloto apagado. Ruta original preservada en el diff; no es una comparación exhaustiva. EA-01 sin modificar. |
| Attack Slots | INTEGRATED_DISABLED | `useAttackSlots=false`; no se asignó coordinador ni se modificaron escenas. Champes, Deku y Plant registraron `false`. Prueba de comportamiento desactivado limitada a los escenarios descritos. |
| Forest Assassin F5 | INTEGRATED_ACTIVE | SHA-256 del archivo integrado `061D9BAB437CE804C6A65D5F025A8DABDDC4AE731DB1CF322F573827509786AB`, igual a candidato validado histórico. Prueba dirigida observó Blink, destino alcanzado, Attack y Recovery. No se midió rendimiento. |
| Forest Archer F5 | PRESERVED_EXPERIMENTAL_PATCH | Original, candidato, parches completo e incremental, hashes, dependencias y rollback bajo `DevelopmentTools/ExperimentalPatches/F5_FT_02/`; no aplicado ni combinado con F6.1. |
| Blink Melee F5 | PRESERVED_EXPERIMENTAL_PATCH | Original, candidato, parche, hashes y rollback en la misma carpeta; no aplicado. |

## Cambios y dependencias

- `Assets/Scripts/Gameplay/BasicEnemyMeleeAI.cs`: opción de visión F6.2 y cambios opt-in de Attack Slots. `Assets/Scripts/Gameplay/EnemyCombatCoordinator.cs` y su `.meta` añadidos; GUID `d454b0414c4b8d24bb709f809d6d06e2` sin duplicado detectado.
- `Assets/Scripts/Gameplay/ForestArcherAI.cs`: rama F6.1 desactivada, sin cambios de consultas F5. `ForestArcherTactics.cs` y `.meta` añadidos; GUID `a1380dc8718b7b64084c9f8d3cfa084e` sin duplicado detectado.
- `Assets/Scripts/Gameplay/ForestAssassinAI.cs`: sustitución exclusiva del array temporal por cinco valores y selección en el mismo orden.
- `Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee_Champes.prefab`: un campo serializado añadido, activado; su `.meta` intacto. Ningún otro prefab o escena editado.
- No se detectaron rutas a Profiling Lab ni Profiling Results en los scripts integrados. Los 122 archivos del archivo C2 coinciden con su manifiesto.

## Verificación y evidencias

Unity 6000.5.10f1 compiló correctamente tras retirar la herramienta temporal: `Tundra build success` en `Logs/Editor.log`. La consola final mostró cero errores. La prueba se inició por menú explícito en una escena vacía, sin `InitializeOnLoad` ni lectores automáticos; se retiró de `Assets` y su fuente quedó archivada como texto.

`DevelopmentTools/C3Rollback/C3_directed_results.txt` recoge la última ejecución. Champes: Chase y desplazamiento 1,61; objetivo oculto no inició ataque; al recuperar visión atacó y causó daño. Deku: flags false, Chase y desplazamiento 1,96. Plant: flags false y Chase, pero desplazamiento 0,00 incluso con objetivo nuevo; **INCONCLUSIVE**, sin comparación diferencial contra la versión previa. Assassin: Blink, Attack, Recovery y posición final igual al destino registrado. Archer: piloto false y Attack observado. Estas pruebas no acreditan todas las geometrías ni condiciones de combate.

`DevelopmentTools/ExperimentalPatches/C3Evidence/` conserva evidencias históricas F6.1, incluida diferencia de cadencia a 5u, cooldown y rearme, F6.2, slots y FT02. No se modificó EA-01; siguen pendientes saturación/fallback y otras limitaciones de F5. No se afirma beneficio de rendimiento.

Prologue SHA-256 antes y después `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; partida persistente `77559BEF0CD05238752739714BE8D8495C6B33DCD9C0921CC03DA57841C907BD`. Se comprobó que únicamente Champes declara el flag táctico activado en prefabs y que los GUID nuevos no duplican otros `.meta` en Assets. La inspección estática no garantiza todas las referencias indirectas.

## Rollback y pendientes

`DevelopmentTools/C3Rollback/README.md` documenta parches y restauración individual, incluyendo las dependencias compartidas de Champes/Slots; los parches se comprobaron con `git apply --check` sobre el estado C3. Las copias previas de los archivos afectados y sus metas están en esa carpeta. Verificar cambios posteriores antes de aplicar rollback.

Pendiente para dictamen global: repetir Plant con una referencia comparable anterior y establecer si el movimiento nulo corresponde al escenario o a una regresión. Si se demuestra fallo causado por F6.2, revertir solo Champes según el procedimiento y preservar su parche. No se restauró F4.8, no se ejecutó una batería general, no se eliminó Profiling Lab, ni se hizo commit/push. Unity queda abierto en Boot; sandbox mantenido.

## C3.8 — comparación Plant: INCONCLUSIVE

Se recuperó para comparación estática la copia pre-C3 `DevelopmentTools/C3Rollback/Assets/Scripts/Gameplay/BasicEnemyMeleeAI.cs` (SHA-256 `AACE20168D9C3CFFA3E27B46F5401AF67B1C5753187256000616A47AA419802D`), sin sustituir el controlador activo consolidado (`40D1437C9B7B507EF2B9EB689E6EFBAA77670F38D2B7EC6AA5CC7A11671C395E`). Plant prefab `39A17959D8BC6374710FD01AB0CB8E8347699264021630163FC72C83C3C61D0D`. El diff introduce cache local del resultado de visión y condición adicional que se cortocircuita con `requireVisibleTargetToStartAttack=false`; solicitud de slot solo si `useAttackSlots=true` y existe coordinador; llamadas Release adicionales si hay coordinador asignado. En el prefab probado los flags son false; la influencia potencial de un coordinador asignado en Release debe verificarse por separado. Estas observaciones estáticas no demuestran equivalencia dinámica.

No se ejecutó la comparación A/B solicitada ni se registraron velocidad, suelo, obstáculos, daño y recuperación para ambas versiones. Por tanto no se identifica causa del desplazamiento nulo ni se descarta regresión; permanece INCONCLUSIVE. El controlador consolidado no se cambió y no se aplicó corrección hipotética. Prologue y partida mantienen los hashes documentados arriba. No se repitieron baterías ni se usó Profiling Lab. `baselineValid=false`. Sigue sin proceder el dictamen GO global.
