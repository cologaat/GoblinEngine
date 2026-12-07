using UnityEngine;
using System;

/*
/// Component pools handle the distribution of a component type to entities.
/// Used by ComponentManager.
*/

public class ComponentPool<S> : IComponentPool where S : struct, IComponent
{
    private int MAX_ENTITIES = 10000;
    private S emergencyDefault = default(S);
    public bool Sortable { get; set; } = false;
    public int Count { get; private set; } = 0;
    private S[] _dense;
    private int[] _sparse;
    private int[] _reverse;

    public ComponentPool(int capacity = 0 )
    {
        if (capacity > MAX_ENTITIES) { Debug.LogWarning($"ComponentPool<{typeof(S).Name}>: Capacity of {capacity} exceeds MAX_ENTITIES of {MAX_ENTITIES}."); capacity = MAX_ENTITIES; }
        if (capacity == 0) { capacity = MAX_ENTITIES; }
        
        _dense = new S[capacity];
        _sparse = new int[MAX_ENTITIES];
        _reverse = new int[capacity];
        Array.Fill(_sparse, -1);
    }

    /*
     *  Get a span of all components in the pool.
     *  (Basically lets you grab a slice of the dense array)
     *  var list = pool.GetComponents();
     */
    public Span<S> GetComponents()
    {
        return new Span<S>(_dense, 0, Count);
    }
    /*
    *  Get a span of all entities that have a component in the pool.
    *  Parallel with GetComponents() to get the entity ID for a given component.
    */
    public ReadOnlySpan<int> GetEntities()
    {
        return new ReadOnlySpan<int>(_reverse, 0, Count);
    }

    /*
     *  Get a component from the pool by its entity ID.
     *  Should be used with ref if it will be modified
     *  ref S component = ref pool.Get(eID);
     */
    public ref S Get(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "Get"); return ref emergencyDefault; }
        if (SparseHas(eID, out int denseID))
        {
            return ref _dense[denseID];

        }
        else
        {
            Debug.LogWarningFormat("ComponentPool<{0}>: Get attempted for entity that does not have this component. Returning default value. Recommended: Use TryGet instead for uncertainties", typeof(S).Name);
            return ref EmergencyDefault();
        }
    }

    /*
     *  More efficient than Get() as it removes unneccesary Gets after a found check.
     */
    public ref S TryGet(int eID, out bool found)
    {
        found = false;
        if (OutOfBounds(eID)) { WarnOOB(eID, "TryGet"); return ref emergencyDefault; }
        if (SparseHas(eID, out int denseID))
        {
            found = true;
            return ref _dense[denseID];
        }
        else
        {
            return ref EmergencyDefault();
        }
    }

    /*
     *  Sort by entity ID for more efficient iteration. Only works if the pool is marked as sortable
     */
    public void Sort()
    {
        if (!Sortable) { Debug.LogWarningFormat("ComponentPool<{0}>: Sort attempted on a pool that is not marked as sortable. Set sortable = true to enable sorting.", typeof(S).Name); return; }
        Array.Sort(_reverse, _dense, 0, Count);
        for (int i = 0; i < Count; i++)
        {
            int eID = _reverse[i];
            _sparse[eID] = i;
        }
    }

    /*
     *  Check if an entity has a component of this type.
     */
    public bool Has(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "Has"); return false; }
        return _sparse[eID] != -1;
    }

    /*
    *  Add a component to the pool for an entity.
    */
    public void Add(int eID, S component)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "Add"); return; }
        
        if (Has(eID))
        {
            Debug.LogWarningFormat("ComponentPool<{0}>: Add attempted for entity that already has this component. Use Get() or Write() to modify instead.", typeof(S).Name);
            return;
        }

        int dID = Count;
        _dense[dID] = component;
        SetID(eID, dID);
        Count++;
    }

    /*
     * Clears a component from the pool for an entity
     */
    public void Remove(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "Remove"); return; }

        if (!Has(eID))
        {
            Debug.LogWarningFormat("ComponentPool<{0}>: Remove attempted for entity that does not have this component. Use TryRemove() instead for uncertainties.", typeof(S).Name);
            return;
        }

        Count--;
        int last = Count;
        int dID = _sparse[eID];
        SwapPopDense(last, dID);
    }

    /*
     * Clears a component from the pool for an entity without alerting to missing components
     */
    public void TryRemove(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "TryRemove"); return; }
        if (!Has(eID)) return;
        Remove(eID);
    }

    /*
    *  Add, except if the entity already has a component of the type it will overwrite it.
    */
    public void Write(int eID, S component)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "Write"); return; }

        if (Has(eID))
        {
            int dID = _sparse[eID];
            _dense[dID] = component;
            return;
        }

        Add(eID, component);
    }

    /*
     * 
     * 
     * Private helpers
     * 
     * 
     */

    private bool SparseHas(int eID, out int denseID)
    {
        denseID = _sparse[eID];
        return denseID != -1;
    }

    private bool OutOfBounds(int eID)
    {
        return eID < 0 || eID >= MAX_ENTITIES;
    }

    private void WarnOOB(int eID, string operation)
    {
        Debug.LogWarningFormat("ComponentPool<{0}>: {1} attempted for entity ID {2} which is out of bounds.", typeof(S).Name, operation, eID);
    }

    private ref S EmergencyDefault()
    {
        emergencyDefault = default(S);
        return ref emergencyDefault;
    }

    // Overwrites another denseID
    // Set/decrement count before this function.
    private void SwapPopDense(int swap, int pop)
    {
        // get the replaced entity's data
        int popID = _reverse[pop];

        if (swap != pop)
        {
            // Get the moved entity's info
            int swapID = _reverse[swap];
            S swapS = _dense[swap];

            // Move the component to its new home
            _dense[pop] = swapS;
            SetID(swapID, pop);
        }

        // Wipe the old component
        _dense[swap] = default;
        WipeID(popID, swap);
    }

    private void SetID(int sparse, int dense)
    {
        _sparse[sparse] = dense;
        _reverse[dense] = sparse;
    }

    private void WipeID(int sparse, int dense)
    {
        _sparse[sparse] = -1;
        _reverse[dense] = -1;
    }
}


/// Wrapper that can be used to make dictionaries of different-typed component pools.
public interface IComponentPool
{
    void TryRemove(int eID);
    bool Sortable { get; set; }
    void Sort();
}