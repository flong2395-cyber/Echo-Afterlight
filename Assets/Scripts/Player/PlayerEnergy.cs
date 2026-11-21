using System;
using UnityEngine;

namespace EchoAfterlight.Player
{
    public sealed class PlayerEnergy : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float maxEnergy = 100f;

        private float currentEnergy;

        public float CurrentEnergy => currentEnergy;
        public float MaxEnergy => Mathf.Max(0f, maxEnergy);
        public float NormalizedEnergy => MaxEnergy > 0f
            ? currentEnergy / MaxEnergy
            : 0f;
        public event Action<float, float> EnergyChanged;

        private void Awake()
        {
            currentEnergy = MaxEnergy;
        }

        public bool HasEnergy(float amount)
        {
            return amount <= 0f || currentEnergy >= amount;
        }

        public bool TrySpendEnergy(float amount)
        {
            if (amount <= 0f || !HasEnergy(amount))
            {
                return false;
            }

            currentEnergy -= amount;
            NotifyEnergyChanged();
            return true;
        }

        public bool RestoreEnergy(float amount)
        {
            if (amount <= 0f || currentEnergy >= MaxEnergy)
            {
                return false;
            }

            float previousEnergy = currentEnergy;
            currentEnergy = Mathf.Clamp(currentEnergy + amount, 0f, MaxEnergy);
            if (!Mathf.Approximately(previousEnergy, currentEnergy))
            {
                NotifyEnergyChanged();
                return true;
            }

            return false;
        }

        public float DrainEnergy(float amount)
        {
            if (amount <= 0f || currentEnergy <= 0f)
            {
                return 0f;
            }

            float previousEnergy = currentEnergy;
            currentEnergy = Mathf.Max(0f, currentEnergy - amount);
            float drained = previousEnergy - currentEnergy;
            if (drained > 0f)
            {
                NotifyEnergyChanged();
            }

            return drained;
        }

        public bool IncreaseMaxEnergy(float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount))
            {
                return false;
            }

            maxEnergy = Mathf.Max(0f, maxEnergy) + amount;
            currentEnergy = Mathf.Min(MaxEnergy, currentEnergy + amount);
            NotifyEnergyChanged();
            return true;
        }

        public void SetMaxEnergy(float value)
        {
            float normalizedValue = float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Mathf.Max(0f, value);
            if (Mathf.Approximately(maxEnergy, normalizedValue))
            {
                return;
            }

            maxEnergy = normalizedValue;
            currentEnergy = Mathf.Clamp(currentEnergy, 0f, MaxEnergy);
            NotifyEnergyChanged();
        }

        public void RestoreFullEnergy()
        {
            RestoreEnergyTo(MaxEnergy);
        }

        public void RestoreEnergyTo(float energy)
        {
            float previousEnergy = currentEnergy;
            currentEnergy = Mathf.Clamp(energy, 0f, MaxEnergy);
            if (!Mathf.Approximately(previousEnergy, currentEnergy))
            {
                NotifyEnergyChanged();
            }
        }

        private void NotifyEnergyChanged()
        {
            EnergyChanged?.Invoke(currentEnergy, MaxEnergy);
        }
    }
}
