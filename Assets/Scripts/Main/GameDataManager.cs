using UnityEngine;

namespace SniperStrategyGame.Main
{ 
    public class GameDataManager : MonoBehaviour
    {
        public static GameDataManager Instance { get; private set; }

        public bool HasCompletedTutorial { get; private set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            UpdateTutorialCompletionStatus(false);
        }

        public void UpdateTutorialCompletionStatus(bool value)
        {
            HasCompletedTutorial = value;
        }
    }
}