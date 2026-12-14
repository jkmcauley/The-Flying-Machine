using System;
using UnityEngine;

namespace Project.Architecture
{
    public static class GameEvents
    {
        // Broadcasts current health and maximum health.
        public static event Action<int, int> OnPlayerHealthChanged;

        // Applies one coin's points and returns the stored total. GameManager registers this.
        public static Func<int, int> ApplyCoin;

        // This coin's points, then the stored total after GameManager adds them.
        public static event Action<int, int> OnPlayerScoreChanged;

        // Lives remaining after the player loses a life.
        public static event Action<int> OnPlayerDeath;

        // This run's score, the saved high score, and whether this run beat it.
        public static event Action<int, int, bool> OnGameOverScores;

        public static void TriggerPlayerHealthChanged(int currentHealth, int maxHealth)
        {
            OnPlayerHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public static void TriggerPlayerScoreChanged(int coinPoints)
        {
            int newTotal = coinPoints;
            if (ApplyCoin != null)
                newTotal = ApplyCoin(coinPoints);

            OnPlayerScoreChanged?.Invoke(coinPoints, newTotal);
        }

        public static void TriggerPlayerDeath(int livesRemaining)
        {
            OnPlayerDeath?.Invoke(livesRemaining);
        }

        public static void TriggerGameOverScores(int score, int highScore, bool newHighScore)
        {
            OnGameOverScores?.Invoke(score, highScore, newHighScore);
        }
    }
}
