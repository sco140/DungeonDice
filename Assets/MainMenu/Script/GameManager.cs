using GameUtility;
using UnityEngine;

namespace DungeonDice
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        private void Awake()
        {
            if (Instance && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
