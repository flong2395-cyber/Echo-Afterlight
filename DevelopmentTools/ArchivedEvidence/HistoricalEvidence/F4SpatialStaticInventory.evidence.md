# F4.0-C.3 — inventario estático de recursos

Inspección textual del árbol en `9cb6c775c1f2f2e8154ee177dbff2258f533b06b`, sin modificar recursos. Los cambios F4 de documentación y validadores sin seguimiento se conservan aparte.

- `Assets/Prefabs/Enemies/Melee/BasicEnemy.prefab`: un `BoxCollider2D` habilitado, sólido, en raíz activa, capa 0; `worldLayerMask` 4294967295. GUID de prefab `ad53ddb0d6484533bd9e8f4e71577b4b`.
- `Assets/Prefabs/Enemies/Ranged/RangedEnemy.prefab`: un `BoxCollider2D` habilitado, sólido, en raíz activa, capa 0; `worldLayerMask` 4294967295. GUID `6304c134f18546ac8dc755d7ccd03a34`.
- Búsqueda textual de ambos GUID en `Assets` sobre `.unity` y `.prefab`: ninguna referencia directa. No excluye instanciación mediante código, referencias indirectas, contenido dinámico o escenas externas.
- Conteo de colliders serializados directamente, sin resolver jerarquías de prefabs: `Boot` 0; `GameplayPersistent` 1 en capa 0 y una instancia de prefab; `Prologue` 4 BoxCollider2D — dos triggers en capa 0 y dos sólidos en capa 6 — y ocho instancias de prefab; `Zone01_ImpactSite` 0 directos y cuatro instancias de prefab. Este conteo **no** incluye colliders dentro de prefabs, overrides anidados ni generación dinámica.
- `ProjectSettings/TagManager.asset`: capa 0 `Default`, capa 6 `WorldBoundary`. `StaticFloor.prefab` y `StaticWall.prefab` tienen cada uno BoxCollider2D habilitado de tamaño local `(1,1)`, capa 0 y no trigger. Hay referencias a `StaticFloor` en Prologue y Zone01; las transformaciones y otras instancias requieren interpretación de overrides.
- Se identificó `Assets/Settings/Scenes/URP2DSceneTemplate.unity` fuera de `Assets/Scenes`; no se ha inventariado en detalle. No se han cargado ni medido densidades o líneas de visión reales de las escenas.

La evidencia dinámica `F4SpatialRepresentative.evidence.txt` usa prefabs reales y un objetivo artificial a 4 u, pero alinea y solapa artificialmente varios enemigos; no representa una ubicación probada de escena. El diagnóstico acústico saturado está en `F4PerceptionClosure.evidence.txt` y utiliza hijos sintéticos.
