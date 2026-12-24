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
            _cardBorder.gameObject.SetActive(false);
        }

        private void OnSelectStageButtonClicked()
        {
            _eventBusServiceObj.Publish(new SelectedStageChangedEvent(StageIndex,_sceneName));
        }

        public void SetStageCardUISelectedHighlight(bool value)
        {
            _isSelected = value;
            _cardBorder.gameObject.SetActive(value);

            if (value)
            {
                _cardBorder.color = _selectedHighlightColor;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _cardBorder.gameObject.SetActive(true);
            _cardBorder.color = _hoverHighlightColor;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isSelected)
            {
                _cardBorder.gameObject.SetActive(true);
                _cardBorder.color = _selectedHighlightColor;
            }
            else
            {
                _cardBorder.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeToEvents();
        }
    }
}
