using UnityEngine;
using System;
using System.Collections.Generic;

public class ComponentManager
{
    private Dictionary<Type, IComponentPool> _componentPools = new Dictionary<Type, IComponentPool>();

    /*
     * Get a component pool by type.
     */
    public ComponentPool<S> GetPool<S>() where S : struct, IComponent {  return SafeGetPool<S>(); }

    /*
     * Set a component pool and its capacity.
     * You'll only really wanna do this if you want a specific capacity.
     */
    public void SetPoolCapacity<S>(int capacity) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        if (pool.Count > 0)
        {
            Debug.LogWarning($"ECS: SetPool called for {typeof(S)} but the pool already has {pool.Count} components. This will not resize the pool. The pool was likely accessed before the creation order, making it auto-created");
        }
        else
        {
            _componentPools[typeof(S)] = new ComponentPool<S>(capacity);
        }
    }

    /*
     * Determines if the pool will be sorted for memory locality.
     * Useful for components accessed frequently.
     */
    public void SetPoolSortable<S>(bool sortable) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        pool.Sortable = sortable;
    }
    /*
     * Sort a specific component pool by entity ID. This is useful for memory locality and cache friendliness.
     */
    public void Sort<S>() where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        if (pool.Sortable)
        {
            pool.Sort();
        }
        else
        {
            Debug.LogWarning($"ECS: Sort called for {typeof(S)} but the pool is not marked as sortable. This will do nothing.");
        }
    }
    /*
     * Sort all pools by entity ID. This is useful for memory locality and cache friendliness.
     */
    public void Sort()
    {
        foreach (var pool in _componentPools.Values)
        { 
            if (pool.Sortable)
            {
                pool.Sort();
            }
        }
    }

    /*
     * Clear out all components from an entity.
     */
    public void Wipe(int eID)
    {
        foreach (var pool in _componentPools.Values)
        {
            pool.TryRemove(eID);
        }
    }

    /*
     * Quicker ways to perform pool operations without needing direct access to the pool
     */
    public void Add<S>(int eID, S component) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        pool.Add(eID, component);
    }
    public void Remove<S>(int eID, S component) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        pool.Remove(eID);
    }
    public void TryRemove<S>(int eID, S component) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        pool.TryRemove(eID);
    }
    public ref S TryGet<S>(int eID, out bool found) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        return ref pool.TryGet(eID, out found);
    }
    public ref S Get<S>(int eID) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        return ref pool.Get(eID);
    }
    public bool Has<S>(int eID) where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        return pool.Has(eID);
    }
    public Span<S> GetComponents<S>() where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        return pool.GetComponents();
    }
    public ReadOnlySpan<int> GetEntities<S>() where S : struct, IComponent
    {
        var pool = SafeGetPool<S>();
        return pool.GetEntities();
    }

    /*
     * 
     * 
     * Private helpers
     * 
     * 
     */

    /*
     * private method to get a component pool by type, that creates the pool if it doesn't exist yet.
     */
    private ComponentPool<S> SafeGetPool<S>() where S : struct, IComponent
    {
        if (_componentPools.TryGetValue(typeof(S), out IComponentPool pool))
        {
            return (ComponentPool<S>)pool;
        }
        else
        {
            var newPool = new ComponentPool<S>();
            _componentPools.Add(typeof(S), newPool);
            return newPool;
        }
    }

}
