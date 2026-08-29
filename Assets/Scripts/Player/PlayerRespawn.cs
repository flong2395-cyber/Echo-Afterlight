using System.Collections;
using EchoAfterlight.Gameplay;
using UnityEngine;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerEnergy))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] private Transform checkpoint;
        [SerializeField] private float respawnDelay = 1.25f;

        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private PlayerController playerController;
        private Rigidbody2D body;
        private Vector2 initialPosition;
        private Coroutine respawnRoutine;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();
            playerController = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            initialPosition = body.position;
        }

        private void OnEnable()
        {
            playerHealth.Died += HandleDeath;
        }

        private void OnDisable()
        {
            playerHealth.Died -= HandleDeath;
        }

        private void HandleDeath()
        {
            if (respawnRoutine != null)
            {
                return;
            }

            playerController.enabled = false;
            StopBody();
            respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);

            body.position = checkpoint != null
                ? (Vector2)checkpoint.position
                : initialPosition;
            StopBody();
            playerHealth.RestoreFullHealth();
            playerEnergy.RestoreFullEnergy();
            playerController.enabled = true;
            respawnRoutine = null;
        }

        private void StopBody()
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }
}
