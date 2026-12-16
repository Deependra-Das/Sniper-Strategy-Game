using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SniperStrategyGame.Enemy
{
    public abstract class BaseEnemy : MonoBehaviour
    {
        [SerializeField] protected float behaviourLoopInterval = 0.1f;
        [SerializeField] protected EnemyTypeEnum enemyType;
        [SerializeField] private float _dissolveDuration = 2f;
        [SerializeField] protected float _dissolveRate = 0.0125f;
        [SerializeField] protected float _refreshRate = 0.025f;
        [SerializeField] private List<Renderer> _renderers = new List<Renderer>();

        private List<Material> _meshMaterials = new List<Material>();
        private string _dissolvePropertyName = "_DissolveAmount";
        private int _dissolvePropertyID;

        public EnemyTypeEnum EnemyType => enemyType;
        protected Animator animator;
        protected NavMeshAgent agent;
        private Coroutine _behaviourLoopCoroutine;
        private bool _isActive;
        protected EventBusService eventBusServiceObj;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            _dissolvePropertyID = Shader.PropertyToID(_dissolvePropertyName);
            
            if(_renderers.Count > 0)
            {
                foreach (var renderer in _renderers)
                {
                    _meshMaterials.AddRange(renderer.materials);
                }
            }
        }

        protected virtual void SubscribeToEvents()
        {
            eventBusServiceObj.Subscribe<ActivateEnemiesEvent>(OnActivateEnemies);
            eventBusServiceObj.Subscribe<PlayerBulletFiredEvent>(OnPlayerBulletFired);
            eventBusServiceObj.Subscribe<PlayerBulletHitEnemyEvent>(OnPlayerBulleteEemyImpact);
            eventBusServiceObj.Subscribe<PlayerBulletMissedEnemyEvent>(OnPlayerBulletMissedEnemy);
        }

        protected virtual void UnsubscribeToEvents()
        {
            eventBusServiceObj.Unsubscribe<ActivateEnemiesEvent>(OnActivateEnemies);
            eventBusServiceObj.Unsubscribe<PlayerBulletFiredEvent>(OnPlayerBulletFired);
            eventBusServiceObj.Unsubscribe<PlayerBulletHitEnemyEvent>(OnPlayerBulleteEemyImpact);
            eventBusServiceObj.Unsubscribe<PlayerBulletMissedEnemyEvent>(OnPlayerBulletMissedEnemy);
        }

        public void Initialize()
        {
            eventBusServiceObj = GameManager.Instance.Services.Get<EventBusService>();

            if (agent == null)
            {
                Debug.LogError($"NavMeshAgent missing on {name}");
                return;
            }
            if (!agent.isOnNavMesh)
            {
                Debug.LogError($"Enemy {name} is not placed on NavMesh");
                return;
            }

            SubscribeToEvents();
            SetActive(false);
        }

        private void OnActivateEnemies(ActivateEnemiesEvent eventObj)
        {
            ActivateEnemy();
        }

        protected virtual void ActivateEnemy()
        {
            SetActive(true);

            if (_behaviourLoopCoroutine == null)
            {
                _behaviourLoopCoroutine = StartCoroutine(BehaviourLoop());
            }
        }

        private IEnumerator BehaviourLoop()
        {
            while (true)
            {
                if (_isActive)
                    ExecuteBehaviour();

                yield return new WaitForSeconds(behaviourLoopInterval);
            }
        }

        private void SetActive(bool isActive)
        {
            _isActive = isActive;

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = !isActive;
            }
            if (animator != null)
            {
                animator.speed = isActive ? 1f : 0f;
            }
        }

        private void OnPlayerBulletFired(PlayerBulletFiredEvent eventObj)
        {
            Freeze();
        }

        private void OnPlayerBulleteEemyImpact(PlayerBulletHitEnemyEvent eventObj)
        {
            StartCoroutine(UnFreeze());
        }

        private void OnPlayerBulletMissedEnemy(PlayerBulletMissedEnemyEvent eventObj)
        {
            StartCoroutine(UnFreeze());
        }

        private void Freeze()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            if (animator != null)
            {
                animator.speed = 0f;
            }
        }

        private IEnumerator UnFreeze()
        {
            yield return new WaitForSeconds(_dissolveDuration);

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }

            if (animator != null)
            {
                animator.speed = 1f;
            }
        }

        protected abstract void ExecuteBehaviour();

        public virtual bool OnBulletHit(Collider hitCollider)
        {
            HandleDeath();
            return true;
        }

        protected virtual void HandleDeath()
        {
            StartCoroutine(DeathCoroutine());
        }

        protected virtual void Cleanup()
        {
            if (_behaviourLoopCoroutine != null)
            {
                StopCoroutine(_behaviourLoopCoroutine);
                _behaviourLoopCoroutine = null;
            }

            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            if (animator != null)
            {
                animator.enabled = false;
            }

            if (eventBusServiceObj != null)
            {
                UnsubscribeToEvents();
            }
        }

        private IEnumerator DeathCoroutine()
        {
            if(_meshMaterials.Count > 0)
            {
                float elapsedTime = 0f;
                float currentDissolveAmount = 0f;
                float maxDissolveAmount = 1f;
                float initialDissolveAmount = _meshMaterials[0].GetFloat(_dissolvePropertyID);

                while (elapsedTime < _dissolveDuration)
                {
                    elapsedTime += _refreshRate;
                    currentDissolveAmount = Mathf.Lerp(initialDissolveAmount, maxDissolveAmount, Mathf.Clamp01(elapsedTime / _dissolveDuration));
                    UpdateMaterialDissolveValue(currentDissolveAmount);

                    yield return new WaitForSeconds(_refreshRate);
                }

                UpdateMaterialDissolveValue(maxDissolveAmount);
                Cleanup();
                eventBusServiceObj.Publish(new EnemyDiedEvent(this));
            }            
        }

        private void UpdateMaterialDissolveValue(float amount)
        {
            foreach (var material in _meshMaterials)
            {
                material.SetFloat(_dissolvePropertyID, amount);
            }
        }

        protected virtual void OnDestroy()
        {
            Cleanup();
        }
    }
}
