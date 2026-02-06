using System;
using UnityEngine;

namespace ReactUI.Player
{
    /// <summary>
    /// Handles coin collection for the player.
    /// Tracks collected coins and notifies listeners when coins are collected.
    /// </summary>
    public class CoinCollector : MonoBehaviour
    {
        /// <summary>
        /// Event fired when a coin is collected. Passes the new total coin count.
        /// </summary>
        public static event Action<int> OnCoinCollected;

        /// <summary>
        /// Event fired when the coin count changes. Passes old count and new count.
        /// </summary>
        public static event Action<int, int> OnCoinCountChanged;

        private int coinCount = 0;

        /// <summary>
        /// The current number of coins collected by this player.
        /// </summary>
        public int CoinCount => coinCount;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Coin"))
            {
                CollectCoin(other.gameObject);
            }
        }

        /// <summary>
        /// Collects a coin and updates the count.
        /// </summary>
        /// <param name="coinObject">The coin GameObject to collect.</param>
        private void CollectCoin(GameObject coinObject)
        {
            int oldCount = coinCount;
            coinCount++;

            // Log to console as specified in requirements
            Debug.Log($"Coins: {coinCount}");

            // Notify listeners
            OnCoinCollected?.Invoke(coinCount);
            OnCoinCountChanged?.Invoke(oldCount, coinCount);

            // Notify GameManager if it exists
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(1);
            }

            // Destroy the coin
            Destroy(coinObject);
        }

        /// <summary>
        /// Resets the coin count to zero.
        /// </summary>
        public void ResetCoins()
        {
            int oldCount = coinCount;
            coinCount = 0;

            Debug.Log($"Coins reset: {coinCount}");

            OnCoinCountChanged?.Invoke(oldCount, coinCount);
        }

        /// <summary>
        /// Adds coins directly (useful for testing or bonuses).
        /// </summary>
        /// <param name="amount">Number of coins to add.</param>
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;

            int oldCount = coinCount;
            coinCount += amount;

            Debug.Log($"Coins: {coinCount}");

            OnCoinCollected?.Invoke(coinCount);
            OnCoinCountChanged?.Invoke(oldCount, coinCount);
        }
    }
}
