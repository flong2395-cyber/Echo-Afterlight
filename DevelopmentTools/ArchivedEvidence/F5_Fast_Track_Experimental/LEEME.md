# F5 Fast Track — parche experimental pendiente

Preparado fuera del proyecto activo; no compilado, ejecutado ni aplicado. `F5_fast_track.patch` agrupa los tres cambios; los archivos `.patch` individuales permiten aplicarlos y revertirlos por separado. `original/` y `candidate/` preservan las fuentes comparables; `SHA256.txt` registra una referencia prospectiva, no histórica.

- Archer: sustituye el array temporal de dos pies por un bucle con -1 y +1 en el mismo orden.
- Blink y Assassin: sustituyen los arrays de cinco distancias por variables locales calculadas antes de consultar, con idénticas expresiones y orden de candidatos.
- No cambia consultas, buffers, parámetros, temporización, predicción, tratamiento de saturación o comportamiento intencionado. La equivalencia dinámica y el ahorro real están pendientes.

Antes de aplicar a una copia experimental independiente: comprobar hashes del archivo de partida y revisar el parche; compilar en Unity 6000.5.10f1 aislado y ejecutar regresiones funcionales (BackJump, ambos pies y geometría; orden de destinos, soporte, obstrucción, telegraph, objetivo móvil y cancelación de Blink/Assassin). Comparar las asignaciones y el coste con Unity Profiler nativo bajo carga equivalente. Un fallo o evidencia insuficiente impide promover el cambio; no transferir a producción sin autorización expresa.

Rollback por controlador: aplicar en reversa su `.patch` individual a la misma versión sin cambios adicionales, previa comprobación, o restaurar únicamente los bytes correspondientes desde `original/` tras verificar que no se perderá trabajo posterior. Evitar restauraciones globales.

No se comprobó disponibilidad efectiva de licencia para batch ni aislamiento íntegro de recursos compartidos; no se inició Unity. Los buffers existentes y EA-09 quedan pendientes: una política de saturación puede modificar resultados históricos y requiere validación funcional. Sin mediciones, no se declara mejora. `baselineValid=false`.
