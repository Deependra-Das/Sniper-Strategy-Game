using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using SniperStrategyGame.SceneLoader;
using SniperStrategyGame.StageSelection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SniperStrategyGame.UI.StageSelection
{
    public class StageSelectionButton : MonoBehaviour
    {
        [SerializeField] private Button _stageButton;
        [SerializeField] private TMP_Text _stageNameText;
        [SerializeField] private Color _activeTextColor;
        [SerializeField] private Color _inactiveTextColor;
        [SerializeField] private TMP_Text _totalEnemyCountText;
        [SerializeField] private TMP_Text _guardEnemyCountText;
        [SerializeField] private TMP_Text _patrolEnemyCountText;
        [SerializeField] private TMP_Text _shieldEnemyCountText;

        EventBusService _eventBusServiceObj;

        public int StageIndex { get; private set; }
        private SceneNameEnum _sceneName;

        private void OnEnable() => SubscribeToEvents();
        private void OnDisable() => UnsubscribeToEvents();

        void SubscribeToEvents()
        {
            _stageButton.onClick.AddListener(OnSelectStageButtonClicked);
        }

        void UnsubscribeToEvents()
        {
            _stageButton.onClick.RemoveListener(OnSelectStageButtonClicked);
        }

        private void Awake()
        {
            _eventBusServiceObj = GameManager.Instance.Services.Get<EventBusService>();
        }

        public void Initialize(int stageIndex, StageData stageData)
        {
            StageIndex = stageIndex;
            _sceneName = stageData.sceneName;
            _stageNameText.text = stageData.stageName;
            _totalEnemyCountText.text = stageData.totalEnemyCount.ToString();
            _guardEnemyCountText.text = stageData.guardEnemyCount.ToString();
            _patrolEnemyCountText.text = stageData.patrolEnemyCount.ToString();
            _shieldEnemyCountText.text = stageData.shieldEnemyCount.ToString();

        }

        private void OnSelectStageButtonClicked()
        {
            Debug.Log("Clicked "+StageIndex.ToString());
            _eventBusServiceObj.Publish(new SelectedStageChangedEvent(StageIndex,_sceneName));
        }

        public void SetStageCardUISelectedHighlight(bool value)
        {
            if (value)
            {
            }
            else
            {
            }
        }

        private void OnDestroy()
        {
            UnsubscribeToEvents();
        }
    }
}
