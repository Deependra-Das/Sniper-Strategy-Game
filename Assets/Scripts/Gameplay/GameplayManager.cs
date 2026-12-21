using SniperStrategyGame.Enemy;
using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using SniperStrategyGame.Path;
using SniperStrategyGame.Player;
using SniperStrategyGame.SceneLoader;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace SniperStrategyGame.Gameplay
{
    public class GameplayManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private PlayerController _playerControllerObj;

        [Header("Camera")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private CinemachineCamera _playerCamera;
        [SerializeField] private CinemachineCamera _bulletCamera;
        [SerializeField] private CinemachineCamera _mapOverviewCamera;

        [Header("Guide Camera Animation")]
        [SerializeField] private AnimationClip _guideAnimation;
        [SerializeField] private Animator _guideAnimator;

        [Header("Input")]
        [SerializeField] private InputActionAsset _inputActionObj;

        [Header("Mission Goal Data")]
        [SerializeField] private GameplayStageMissionGoal_SO _missionGoalData_SO;

        [Header("Spawn Data")]
        [SerializeField] private List<Transform> _guardSpawnPointList;
        [SerializeField] private List<Transform> _patrolSpawnPointList;
        [SerializeField] private List<Transform> _shieldSpawnPointList;
        [SerializeField] private List<PatrolPath> _patrolPathList;

        private Transform _bulletSpawnPoint;
        private Vector3 _originalMapOverviewCamPosition;
        private Quaternion _originalMapOverviewCamRotation;
        private float _mapOverviewduration = 0;
        private readonly List<BaseEnemy> _aliveEnemies = new();
        private EventBusService _eventBusServiceObj;
        private EnemyService _enemyServiceObj;

        private SceneLoaderService _sceneLoaderObj;

        private InputActionMap _uiActionMap;
        private InputAction _pauseAction;

        private bool _canTeleport = false;
        private bool _isPaused;
        private bool _isCleanedUp;
        private bool _isPlayerInputEnabled;
        private bool _playerInputBeforePause;
        private bool _isStageCompleted;
        private bool _canPauseGameplay;

        public bool IsPaused => _isPaused;

        public bool CanPause => _canPauseGameplay && !_isPaused && !_isCleanedUp && !_isStageCompleted;

        private void SubscribeToEvents()
        {
            _eventBusServiceObj.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBusServiceObj.Subscribe<RequestPauseGameplayEvent>(OnPauseGameplayRequested);
            _eventBusServiceObj.Subscribe<RequestResumeGameplayEvent>(OnResumeGameplayRequested);
            _eventBusServiceObj.Subscribe<RequestRestartGameplayEvent>(OnRestartGameplayRequested);
            _eventBusServiceObj.Subscribe<RequestExitGameplayEvent>(OnExitGameplayRequested);
            _eventBusServiceObj.Subscribe<TogglePauseButtonVisibilityEvent>(OnTogglePauseButtonVisibilityGameplayStage);
            _eventBusServiceObj.Subscribe<SwitchToBulletCameraEvent>(OnSwitchToBulletCamera);
            _eventBusServiceObj.Subscribe<SwitchToPlayerCameraEvent>(OnSwitchToPlayerCamera);
        }

        private void UnsubscribeFromEvents()
        {
            _eventBusServiceObj.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            _eventBusServiceObj.Unsubscribe<RequestPauseGameplayEvent>(OnPauseGameplayRequested);
            _eventBusServiceObj.Unsubscribe<RequestResumeGameplayEvent>(OnResumeGameplayRequested);
            _eventBusServiceObj.Unsubscribe<RequestRestartGameplayEvent>(OnRestartGameplayRequested);
            _eventBusServiceObj.Unsubscribe<RequestExitGameplayEvent>(OnExitGameplayRequested);
            _eventBusServiceObj.Unsubscribe<TogglePauseButtonVisibilityEvent>(OnTogglePauseButtonVisibilityGameplayStage);
            _eventBusServiceObj.Unsubscribe<SwitchToBulletCameraEvent>(OnSwitchToBulletCamera);
            _eventBusServiceObj.Unsubscribe<SwitchToPlayerCameraEvent>(OnSwitchToPlayerCamera);
        }

        private void Awake()
        {
            var services = GameManager.Instance.Services;

            _eventBusServiceObj = services.Get<EventBusService>();
            _enemyServiceObj = services.Get<EnemyService>();
            _sceneLoaderObj = services.Get<SceneLoaderService>();

            _uiActionMap = _inputActionObj.FindActionMap("UI");
            _pauseAction = _uiActionMap.FindAction("Cancel");
        }

        private void OnEnable()
        {
            _pauseAction.performed += TogglePause;
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            _pauseAction.performed -= TogglePause;
            UnsubscribeFromEvents();
        }

        private void Start()
        {
            _originalMapOverviewCamPosition = _mapOverviewCamera.transform.position;
            _originalMapOverviewCamRotation = _mapOverviewCamera.transform.rotation;
            _mapOverviewduration = _guideAnimation.length / _guideAnimator.speed;
            StartGameplay();
            PlayMapOverviewSequence();
        }

        private void StartGameplay()
        {
            if (_isCleanedUp)
                return;

            _isStageCompleted = false;            
            SpawnEnemies();
            RaiseUpdateMissionInfoEvent(GetUpdatedMissionInfoText(), _missionGoalData_SO.missionGoalInfo);
            RaiseActivateEnemiesEvent();
            SetBulletCameraTarget();  
            DisableCursor();
            DisablePlayerInput();
            RaiseTogglePauseButtonVisibilityEvent(false);
        }

        private void SpawnEnemies()
        {
            SpawnEnemyGroup(EnemyTypeEnum.Guard, _guardSpawnPointList);
            SpawnEnemyGroup(EnemyTypeEnum.Shield, _shieldSpawnPointList);
            SpawnEnemyGroup(EnemyTypeEnum.Patrol, _patrolSpawnPointList);
        }

        private void SpawnEnemyGroup(EnemyTypeEnum enemyType, List<Transform> spawnPointList)
        {
            if (!_enemyServiceObj.TryGetEnemyPrefab(enemyType, out BaseEnemy enemyPrefab))
            {
                Debug.LogError($"Missing prefab for {enemyType}");
                return;
            }
            for (int j = 0; j < spawnPointList.Count; j++)
            {
                Transform spawnPoint = spawnPointList[j];

                if (spawnPoint == null)
                    continue;

                if (!NavMesh.SamplePosition(spawnPoint.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    Debug.LogWarning($"No NavMesh found near {spawnPoint.name}");
                    continue;
                }

                BaseEnemy enemy = Instantiate(enemyPrefab, spawnPoint.position, spawnPoint.rotation);
                enemy.Initialize();

                if (enemy is PatrolEnemy patrolEnemy)
                {
                    patrolEnemy.SetPatrolPath(GetPatrolPath(j));
                }

                _aliveEnemies.Add(enemy);
                RaiseEnemySpawnedEvent(enemy);
            }
        }

        private PatrolPath GetPatrolPath(int index)
        {
            if (index >= _patrolPathList.Count)
            {
                Debug.LogWarning("Missing patrol path");
                return null;
            }

            return _patrolPathList[index];
        }

        private int GetTotalEnemiesAlive()
        {
            return _aliveEnemies.Count;
        }

        private int GetTotalEnemiesSpawned()
        {
            return _guardSpawnPointList.Count + _patrolSpawnPointList.Count + _shieldSpawnPointList.Count;
        }

        private int GetEnemiesDefeated()
        {
            return GetTotalEnemiesSpawned() - GetTotalEnemiesAlive();
        }

        private string GetUpdatedMissionInfoText()
        {
            int totalEnemiesSpawned = GetTotalEnemiesSpawned();
            int enemiesDefeated = GetEnemiesDefeated();
            return _missionGoalData_SO.missionName + " : " + enemiesDefeated.ToString() + " / " + totalEnemiesSpawned.ToString();
        }

        private void OnEnemyDied(EnemyDiedEvent eventObj)
        {
            if (_isCleanedUp || _isStageCompleted)
                return;

            if (eventObj.Enemy == null)
                return;

            if (!_aliveEnemies.Remove(eventObj.Enemy))
                return;

            if (eventObj.Enemy is PatrolEnemy patrolEnemy)
            {
                patrolEnemy.ResetPatrolPath();
            }

            Destroy(eventObj.Enemy.gameObject);
            RaiseUpdateMissionInfoEvent(GetUpdatedMissionInfoText(), _missionGoalData_SO.missionGoalInfo);

            if (_aliveEnemies.Count == 0)
            {
                StageCompleted();
            }
        }

        private void StageCompleted()
        {
            if (_isStageCompleted || _isCleanedUp)
                return;

            _isStageCompleted = true;

            DisablePlayerInput();
            RaiseTogglePauseButtonVisibilityEvent(false);
            EnableCursor();

            Debug.Log("Stage Complete");
        }

        private void EnablePlayerInput()
        {
            _isPlayerInputEnabled = true;
            RaiseTogglePlayerInputEvent(true);
        }

        private void DisablePlayerInput()
        {
            _isPlayerInputEnabled = false;
            RaiseTogglePlayerInputEvent(false);
        }

        private void EnableCursor()
        {
            RaiseToggleCursorEvent(true);
        }

        private void DisableCursor()
        {
            RaiseToggleCursorEvent(false);
        }

        private void TogglePause(InputAction.CallbackContext context)
        {
            if (!CanPause) return;

            PauseGameplay();
        }

        private void OnPauseGameplayRequested(RequestPauseGameplayEvent eventObj)
        {
            if (!CanPause) return;

            PauseGameplay();
        }

        private void OnResumeGameplayRequested(RequestResumeGameplayEvent eventObj)
        {
            if (!_isPaused || _isCleanedUp) return;

            ResumeGameplay();
        }

        private void PauseGameplay()
        {
            _playerInputBeforePause = _isPlayerInputEnabled;

            _isPaused = true;

            DisablePlayerInput();
            EnableCursor();
            Time.timeScale = 0f;
            RaiseGameplayPausedEvent();
        }

        private void ResumeGameplay()
        {
            _isPaused = false;

            Time.timeScale = 1f;

            if (_playerInputBeforePause)
            {
                EnablePlayerInput();
            }

            DisableCursor();
            RaiseTogglePlayerInputEvent(_playerInputBeforePause);
            RaiseGameplayResumedEvent();

            _playerInputBeforePause = false;
        }

        private void CleanUpGameplay()
        {
            if (_isCleanedUp) return;

            _isCleanedUp = true;
            DisablePlayerInput();
            Time.timeScale = 1f;
            _isPaused = false;

            foreach (BaseEnemy enemy in _aliveEnemies)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }

            _aliveEnemies.Clear();
            _isStageCompleted = false;
            _isPlayerInputEnabled = false;
            _playerInputBeforePause = false;
            _canPauseGameplay = false;

            RaiseResetPlayerEvent();
            SetBulletCameraTarget();
            RaiseTogglePauseButtonVisibilityEvent(false);
            EnableCursor();

            Debug.Log("Gameplay Cleaned Up");
        }

        private void OnRestartGameplayRequested(RequestRestartGameplayEvent eventObj)
        {
            if (_isCleanedUp) return;

            RestartGameplay();
        }

        private void RestartGameplay()
        {
            RaiseGameplayRestartedEvent();
            CleanUpGameplay();
            _isCleanedUp = false;
            StartGameplay();
            PlayMapOverviewSequence();
        }

        private void OnExitGameplayRequested(RequestExitGameplayEvent eventObj)
        {
            if (_isCleanedUp) return;

            ExitGameplay();
        }

        private void ExitGameplay()
        {
            RaiseGameplayExitedEvent();
            CleanUpGameplay();
            _isCleanedUp = false;
            _sceneLoaderObj.LoadScene(SceneNameEnum.StageSelection);
        }

        private void SetBulletCameraTarget()
        {
            _bulletSpawnPoint = _playerControllerObj.BulletSpawnPoint;
            _bulletCamera.Follow = _bulletSpawnPoint;
            _bulletCamera.LookAt = _bulletSpawnPoint;
            _bulletCamera.transform.position = _bulletSpawnPoint.position;
            _bulletCamera.transform.rotation = _bulletSpawnPoint.rotation;
        }

        private void OnSwitchToBulletCamera(SwitchToBulletCameraEvent eventObj)
        {
            if (!_canTeleport)
            {
                SetBulletCameraTarget();
            }

            _bulletCamera.Follow = eventObj.BulletTransform;
            _bulletCamera.LookAt = eventObj.BulletTransform;

            _playerCamera.Priority = 10;
            _bulletCamera.Priority = 20;
        }

        private void OnSwitchToPlayerCamera(SwitchToPlayerCameraEvent eventObj)
        {
            _bulletCamera.Follow = null;
            _bulletCamera.LookAt = null;

            _bulletCamera.Priority = 10;
            _playerCamera.Priority = 20;

            if (_canTeleport)
            {
                StartCoroutine(ResetBulletCameraNextFrame());
            }
        }

        private IEnumerator ResetBulletCameraNextFrame()
        {
            yield return null;
            SetBulletCameraTarget();
        }

        private void ResetCameraPriority()
        {
            _mapOverviewCamera.Priority = 20;
            _playerCamera.Priority = 10;
            _bulletCamera.Priority = 0;
        }

        private void PlayMapOverviewSequence()
        {
            ResetMapOverviewCamera();
            _mapOverviewCamera.gameObject.SetActive(true);
            ResetCameraPriority();            
            StartCoroutine(MapOverviewSequenceCoroutine(_mapOverviewduration));
        }

        private IEnumerator MapOverviewSequenceCoroutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            SwitchCameraAfterGuideAnimation();
            _canTeleport = true;
            RaiseActivatePlayerTeleportAbilityEvent();
            EnablePlayerInput();
            _canPauseGameplay = true;
            RaiseTogglePauseButtonVisibilityEvent(true);
        }

        private void SwitchCameraAfterGuideAnimation()
        {
            _playerCamera.Priority = 20;
            _bulletCamera.Priority = 10;
            _mapOverviewCamera.Priority = 0;
            _mapOverviewCamera.gameObject.SetActive(false);
        }

        private void ResetMapOverviewCamera()
        {
            _mapOverviewCamera.transform.position = _originalMapOverviewCamPosition;
            _mapOverviewCamera.transform.rotation = _originalMapOverviewCamRotation;
        }

        private void OnTogglePauseButtonVisibilityGameplayStage(TogglePauseButtonVisibilityEvent eventObj)
        {
            _canPauseGameplay = eventObj.IsVisible;
        }

        private void RaiseEnemySpawnedEvent(BaseEnemy enemy)
        {
            _eventBusServiceObj.Publish(new EnemySpawnedEvent(enemy));
        }

        private void RaiseActivateEnemiesEvent()
        {
            _eventBusServiceObj.Publish(new ActivateEnemiesEvent());
        }

        private void RaiseActivatePlayerTeleportAbilityEvent()
        {
            _eventBusServiceObj.Publish(new ActivatePlayerTeleportAbilityEvent());
        }

        private void RaiseTogglePlayerInputEvent(bool value)
        {
            _eventBusServiceObj.Publish(new TogglePlayerInputEvent(value));
        }

        private void RaiseToggleCursorEvent(bool value)
        {
            _eventBusServiceObj.Publish(new ToggleCursorEvent(value));
        }

        private void RaiseTogglePauseButtonVisibilityEvent(bool value)
        {
            _eventBusServiceObj.Publish(new TogglePauseButtonVisibilityEvent(value));
        }

        private void RaiseGameplayPausedEvent()
        {
            _eventBusServiceObj.Publish(new GameplayPausedEvent());
        }

        private void RaiseGameplayResumedEvent()
        {
            _eventBusServiceObj.Publish(new GameplayResumedEvent());
        }

        private void RaiseGameplayRestartedEvent()
        {
            _eventBusServiceObj.Publish(new GameplayRestartedEvent());
        }

        private void RaiseGameplayExitedEvent()
        {
            _eventBusServiceObj.Publish(new GameplayExitedEvent());
        }

        private void RaiseResetPlayerEvent()
        {
            _eventBusServiceObj.Publish(new ResetPlayerEvent());
        }

        private void RaiseUpdateMissionInfoEvent(string missionName, string missionGoal)
        {
            _eventBusServiceObj.Publish(new UpdateMissionInfoEvent(missionName, missionGoal));
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();

            if (_pauseAction != null)
            {
                _pauseAction.performed -= TogglePause;
            }

            Time.timeScale = 1f;
        }
    }
}
