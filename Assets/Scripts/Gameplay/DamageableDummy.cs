using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class DamageableDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float hitFlashSeconds = 0.08f;
        [SerializeField] private Color hitColor = Color.red;

        private int currentHealth;
        private SpriteRenderer spriteRenderer;
        private Color defaultColor;
        private float flashEndTime;

        private void Awake()
        {
            currentHealth = maxHealth;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (spriteRenderer != null)
            {
                defaultColor = spriteRenderer.color;
            }
        }

        private void Update()
        {
            if (spriteRenderer != null && flashEndTime > 0f && Time.time >= flashEndTime)
            {
                spriteRenderer.color = defaultColor;
                flashEndTime = 0f;
            }
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || currentHealth <= 0)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - damage);
            FlashHit();

            if (currentHealth == 0)
            {
                gameObject.SetActive(false);
            }
        }

        private void FlashHit()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = hitColor;
            flashEndTime = Time.time + hitFlashSeconds;
        }
    }
}
