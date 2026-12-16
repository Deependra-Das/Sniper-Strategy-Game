using SniperStrategyGame.Enemy;
using SniperStrategyGame.Event;
using SniperStrategyGame.Main;
using UnityEngine;

namespace SniperStrategyGame.Bullet
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerBullet : MonoBehaviour
    {
        [SerializeField] private float _lifeTime = 100f;
        [SerializeField] private Rigidbody _rigidbodyObj;
        [SerializeField] private Transform _bulletVisual;
        [SerializeField] private float _rotationSpeed = 360f;

        private EventBusService _eventBusServiceObj;
        private VfxPoolService _vfxPoolServiceObj;
        private Vector3 _shotDirection;
        private bool _canRotate;

        private void Awake()
        {
            _eventBusServiceObj = GameManager.Instance.Services.Get<EventBusService>();
            _vfxPoolServiceObj = GameManager.Instance.Services.Get<VfxPoolService>();
        }

        public void Initialize(Vector3 direction, float speed)
        {
            _rigidbodyObj.linearVelocity = direction.normalized * speed;
            _shotDirection = direction.normalized;
            _canRotate = true;
            Destroy(gameObject, _lifeTime);
        }

        private void Update()
        {
            if (!_canRotate) return;

            _bulletVisual.Rotate(Vector3.back * _rotationSpeed * Time.deltaTime, Space.Self);
        }

        private void OnCollisionEnter(Collision collision)
        {
            BaseEnemy enemy = collision.collider.GetComponentInParent<BaseEnemy>();
            Vector3 collisionPosition = collision.GetContact(0).point;

            _vfxPoolServiceObj.SpawnHitImpactVfx(collisionPosition);

            if (enemy != null)
            {
                Vector3 enemyosition = enemy.transform.position;
                bool hitEnemy = enemy.OnBulletHit(collision.collider);

                if (hitEnemy)
                {
                    _eventBusServiceObj.Publish(new PlayerBulletHitEnemyEvent(enemyosition, _shotDirection));
                }
                else
                {
                    _eventBusServiceObj.Publish(new PlayerBulletMissedEnemyEvent());
                }
            }
            else
            {
                _eventBusServiceObj.Publish(new PlayerBulletMissedEnemyEvent());
            }
            Destroy(gameObject);
        }
    }
}