# C3 — rollback por candidato

Cerrar Unity y verificar cambios posteriores y hashes antes de aplicar. Estos parches se comprobaron sobre el estado C3, pero pueden requerir adaptación si los archivos cambian; usar `git apply --check` antes de cada operación. No usar `git reset` ni sobrescribir cambios no relacionados.

- Champes F6.2: revertir `Champes_prefab.patch` con `git apply --reverse` y aplicar `remove_F62.patch` en sentido directo. Este último conserva Attack Slots. Volver a comprobar ambos parches si hay cambios posteriores.
- Attack Slots: aplicar `remove_AttackSlots.patch` en sentido directo; conserva F6.2. Después de verificar que no hay referencias, retirar únicamente `Assets/Scripts/Gameplay/EnemyCombatCoordinator.cs` y su `.meta` del árbol compilado, conservándolos fuera de Assets. No modificar ninguna escena.
- Archer F6.1: revertir `Archer_F61.patch` con `git apply --reverse`, y archivar `ForestArcherTactics.cs` y su `.meta` tras comprobar referencias.
- Assassin F5: revertir `../ExperimentalPatches/ForestAssassin_C3.patch` con `git apply --reverse`.
- Archer F5 y Blink F5 no se han aplicado: su rollback es no aplicar o, si se aplican en una etapa autorizada, revertir individualmente su parche sobre la versión exacta.

Las copias de los archivos originales y metas en esta carpeta son respaldo adicional; no sobrescribir ciegamente código que tenga cambios posteriores. Los dos parches de eliminación del controlador compartido se comprobaron sobre el estado inicial C3: tras aplicar uno, comprobar y adaptar el otro si se desea retirarlos ambos.
