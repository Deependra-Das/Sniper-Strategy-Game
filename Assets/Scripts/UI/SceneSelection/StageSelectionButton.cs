using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using SniperStrategyGame.SceneLoader;
using SniperStrategyGame.StageSelection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SniperStrategyGame.UI.StageSelection
{
    public class StageSelectionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _stageButton;
        [SerializeField] private TMP_Text _stageNameText;
        [SerializeField] private Image _cardBorder;
        [SerializeField] private Image _cardLockedOverlay;
        [SerializeField] private Color _selectedHighlightColor;
        [SerializeField] private Color _hoverHighlightColor;
        [SerializeField] private TMP_Text _totalEnemyCountText;
        [SerializeField] private TMP_Text _guardEnemyCountText;
        [SerializeField] private TMP_Text _patrolEnemyCountText;
        [SerializeField] private TMP_Text _shieldEnemyCountText;

        EventBusService _eventBusServiceObj;

        public int StageIndex { get; private set; }
        private SceneNameEnum _sceneName;
        private bool _isSelected = false;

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

            bool isLocked = stageData.stageType != StageTypeEnum.Tutorial && !GameDataManager.Instance.HasCompletedTutorial;
            ToggleButtonCardInteraction(!isLocked);
            ToggleCardLockedOverlay(isLocked);
            ToggleCardBorder(false);
        }

        private void OnSelectStageButtonClicked()
        {
            _eventBusServiceObj.Publish(new SelectedStageChangedEvent(StageIndex,_sceneName));
        }

        public void SetStageCardUISelectedHighlight(bool value)
        {
            _isSelected = value;
            ToggleCardBorder(value);

            if (value)
            {
                ChangeCardBorderColor(_selectedHighlightColor);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            ToggleCardBorder(true);
            ChangeCardBorderColor(_hoverHighlightColor);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isSelected)
            {
                ToggleCardBorder(true);
                ChangeCardBorderColor(_selectedHighlightColor);
            }
            else
            {
                ToggleCardBorder(false);
            }
        }

        private void ToggleCardBorder(bool value)
        {
            _cardBorder.gameObject.SetActive(value);
        }

        private void ChangeCardBorderColor(Color color)
        {
            _cardBorder.color = color;
        }

        private void ToggleCardLockedOverlay(bool value)
        {
            _cardLockedOverlay.gameObject.SetActive(value);
        }

        private void ToggleButtonCardInteraction(bool value)
        {
            _stageButton.interactable = value;
        }

        private void OnDestroy()
        {
            UnsubscribeToEvents();
        }
    }
}
