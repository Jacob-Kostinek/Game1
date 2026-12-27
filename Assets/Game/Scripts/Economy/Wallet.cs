using System;

namespace InfinityForge.Economy
{
    /// <summary>
    /// Plain C# money rule with no Unity dependencies. Money is a double (see ARCHITECTURE.md for precision limits).
    /// Callers must never compare balances with == ; use CanAfford / TrySpend instead.
    /// </summary>
    public class Wallet
    {
        public double Balance { get; private set; }

        /// <summary>Raised with the new balance after any change.</summary>
        public event Action<double> Changed;

        public bool CanAfford(double amount) => amount >= 0d && Balance >= amount;

        /// <summary>Sets the balance directly. Used only when loading a save. Invalid values become 0.</summary>
        public void SetBalance(double amount)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0d) amount = 0d;

            Balance = amount;
            Changed?.Invoke(Balance);
        }

        public void Add(double amount)
        {
            if (amount <= 0d || double.IsNaN(amount) || double.IsInfinity(amount)) return;

            Balance += amount;
            Changed?.Invoke(Balance);
        }

        /// <summary>Removes money if the player can afford it. Returns false (and changes nothing) otherwise.</summary>
        public bool TrySpend(double amount)
        {
            if (!CanAfford(amount)) return false;

            Balance -= amount;
            Changed?.Invoke(Balance);
            return true;
        }
    }
}
