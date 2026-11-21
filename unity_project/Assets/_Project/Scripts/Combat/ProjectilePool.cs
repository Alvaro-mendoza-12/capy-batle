using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Combat
{
    public class PooledProjectile : MonoBehaviour
    {
        private Vector3 _targetPos;
        private float _speed = 12f;
        private float _damage;
        private System.Action<PooledProjectile, float> _onHit;

        public void Launch(Vector3 startPos, Vector3 targetPos, float damage, float speed, System.Action<PooledProjectile, float> onHit)
        {
            transform.position = startPos;
            _targetPos = targetPos;
            _damage = damage;
            _speed = speed;
            _onHit = onHit;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, _targetPos, _speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _targetPos) <= 0.1f)
            {
                var cb = _onHit;
                var dmg = _damage;
                _onHit = null;
                cb?.Invoke(this, dmg);
            }
        }
    }

    public class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private PooledProjectile projectilePrefab;
        [SerializeField] private int initialCapacity = 64;

        private readonly Queue<PooledProjectile> _pool = new Queue<PooledProjectile>();

        private void Awake()
        {
            for (int i = 0; i < initialCapacity; i++)
            {
                CreateNew();
            }
        }

        private PooledProjectile CreateNew()
        {
            if (projectilePrefab == null) return null;
            var inst = Instantiate(projectilePrefab, transform);
            inst.gameObject.SetActive(false);
            _pool.Enqueue(inst);
            return inst;
        }

        public PooledProjectile Get()
        {
            if (_pool.Count == 0) CreateNew();
            return _pool.Count > 0 ? _pool.Dequeue() : null;
        }

        public void ReturnToPool(PooledProjectile proj)
        {
            if (proj == null) return;
            proj.gameObject.SetActive(false);
            _pool.Enqueue(proj);
        }
    }
}
