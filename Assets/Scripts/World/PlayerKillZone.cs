using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using EchoAfterlight.Player;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class PlayerKillZone : MonoBehaviour
    {
        private readonly HashSet<PlayerHealth> processedPlayers = new HashSet<PlayerHealth>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryRequestDeath(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryRequestDeath(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                processedPlayers.Remove(playerHealth);
            }
        }

        private void OnDisable()
        {
            processedPlayers.Clear();
        }

        private void TryRequestDeath(Collider2D other)
        {
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null
                || playerHealth.IsDead
                || !playerHealth.CompareTag("Player")
                || processedPlayers.Contains(playerHealth))
            {
                return;
            }

            if (playerHealth.TryConsumeAttempt())
            {
                processedPlayers.Add(playerHealth);

                PlayerRespawn playerRespawn = playerHealth.GetComponent<PlayerRespawn>();
                if (!playerHealth.IsDead && playerRespawn != null)
                {
                    playerRespawn.TryRespawnAfterAttemptLoss();
                }
            }
        }

        private void OnValidate()
        {
            Collider2D killTrigger = GetComponent<Collider2D>();
            if (killTrigger != null)
            {
                killTrigger.isTrigger = true;
            }
        }
    }
}
