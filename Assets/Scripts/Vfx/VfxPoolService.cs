using System.Collections.Generic;
using UnityEngine;

public class VfxPoolService
{
    private HitImpactVfx _hitImpactVfxPrefab;
    private Transform _vfxPoolContainerTransform;

    private readonly Queue<HitImpactVfx> _hitImpactVfxPoolQueue = new();

    public VfxPoolService(Vfx_SO vfx_SO, Transform vfxPoolContainerTransform)
    {
        _hitImpactVfxPrefab = vfx_SO.hitImpactVfxPrefab;
        _vfxPoolContainerTransform = vfxPoolContainerTransform;
    }

    public void SpawnHitImpactVfx(Vector3 spawnPosition)
    {
        HitImpactVfx hitImpactEffectVfx = null;

        if (_hitImpactVfxPoolQueue.Count > 0)
        {
            hitImpactEffectVfx = _hitImpactVfxPoolQueue.Dequeue();
        }
        else
        {
            hitImpactEffectVfx = CreateHitImpactVfx();
        }

        hitImpactEffectVfx.transform.SetParent(null, false);
        hitImpactEffectVfx.transform.position = spawnPosition;
        hitImpactEffectVfx.gameObject.SetActive(true);
        hitImpactEffectVfx.Play(this);
    }

    private HitImpactVfx CreateHitImpactVfx()
    {
        HitImpactVfx hitImpactEffectVfx = Object.Instantiate(_hitImpactVfxPrefab);
        hitImpactEffectVfx.gameObject.SetActive(false);
        return hitImpactEffectVfx;
    }

    public void DespawnHitImpactVfx(HitImpactVfx hitImpactEffectVfx)
    {
        hitImpactEffectVfx.gameObject.SetActive(false);
        hitImpactEffectVfx.Reset();
        hitImpactEffectVfx.transform.SetParent(_vfxPoolContainerTransform, false);
        hitImpactEffectVfx.transform.localPosition = Vector3.zero;
        _hitImpactVfxPoolQueue.Enqueue(hitImpactEffectVfx);
    }
}
