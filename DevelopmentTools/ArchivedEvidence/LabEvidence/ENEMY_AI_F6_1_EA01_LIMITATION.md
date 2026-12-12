# F6.1 — limitación de reloj vinculada a EA-01

EA-01 permanece pendiente. ForestArcherAI usa UnityEngine.Time y no implementa EnemyLocalClock. El piloto no añade temporizadores y conserva el reloj original; su comportamiento bajo escalado temporal local no está validado. No se modifica el estado ni el alcance de EA-01.
