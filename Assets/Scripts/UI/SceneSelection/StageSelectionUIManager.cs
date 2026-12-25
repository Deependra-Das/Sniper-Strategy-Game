using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using SniperStrategyGame.SceneLoader;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SniperStrategyGame.UI.StageSelection
{
    public class StageSelectionUIManager : MonoBehaviour
    {
        [SerializeField] private StageSelectionButton _stageSelectionButtonPrefab;
        [SerializeField] private Transform _stageSelectionButtonContainer;
        [SerializeField] private StageData_SO _stageData_SO;
        [SerializeField] private Button _startStageButton;
        [SerializeField] private Button _backToMainMenuButton;

        private List<StageSelectionButton> _stageSelectionUICardList = new();
        private int _selectedStage = -1;
        private SceneNameEnum _sceneToLoad = SceneNameEnum.Bootstrap;

        EventBusService _eventBusServiceObj;
        SceneLoaderService _sceneLoaderServiceObj;

        private void OnEnable() => SubscribeToEvents();
        private void OnDisable() => UnsubscribeToEvents();

        private void Awake()
        {
            _sceneLoaderServiceObj = GameManager.Instance.Services.Get<SceneLoaderService>();
            _eventBusServiceObj = GameManager.Instance.Services.Get<EventBusService>();
        }

        void SubscribeToEvents()
        {
            _startStageButton.onClick.AddListener(OnStartStageButtonClicked);
            _backToMainMenuButton.onClick.AddListener(OnBackToMainMenuButtonClicked);
            _eventBusServiceObj.Subscribe<SelectedStageChangedEvent>(OnSelectedStageChanged_UI);
        }

        void UnsubscribeToEvents()
        {
            _startStageButton.onClick.RemoveListener(OnStartStageButtonClicked);
            _backToMainMenuButton.onClick.RemoveListener(OnBackToMainMenuButtonClicked);
            _eventBusServiceObj.Unsubscribe<SelectedStageChangedEvent>(OnSelectedStageChanged_UI);
        }


        private void Start()
        {
            ToggleStartStageButton(false);
            CreateStageButtons();
        }

        private void CreateStageButtons()
        {
            for (int stageIndex = 0; stageIndex < _stageData_SO.stageDataList.Count; stageIndex++)
            {
                StageSelectionButton newStageSelectionButton = Instantiate(_stageSelectionButtonPrefab, _stageSelectionButtonContainer);
                newStageSelectionButton.Initialize(stageIndex, _stageData_SO.stageDataList[stageIndex]);
                _stageSelectionUICardList.Add(newStageSelectionButton);
            }
        }

        private void ClearStageSelectionButtons()
        {
            if (_stageSelectionUICardList == null || _stageSelectionUICardList.Count == 0)
            {
                return;
            }

            foreach (StageSelectionButton card in _stageSelectionUICardList)
            {
                if (card != null)
                {
                    Destroy(card.gameObject);
                }
            }

            _stageSelectionUICardList.Clear();
        }

        private void OnSelectedStageChanged_UI(SelectedStageChangedEvent eventObj)
        {
            _selectedStage = eventObj.StageIndex;
            _sceneToLoad = eventObj.SelectedSceneName;

            foreach (var stage in _stageSelectionUICardList)
            {
                if (stage.StageIndex == _selectedStage)
                {
                    stage.SetStageCardUISelectedHighlight(true);
                }
                else
                {
                    stage.SetStageCardUISelectedHighlight(false);
                }
            }

            ToggleStartStageButton(true);
        }

        private void ToggleStartStageButton(bool value)
        {
            _startStageButton.interactable = value;
        }

        private void OnStartStageButtonClicked()
        {
            _sceneLoaderServiceObj.LoadScene(_sceneToLoad);
        }

        private void OnBackToMainMenuButtonClicked()
        {
            _sceneLoaderServiceObj.LoadScene(SceneNameEnum.MainMenu);
        }

        private void OnDestroy()
        {
            UnsubscribeToEvents();
            ClearStageSelectionButtons();
        }
    }
}