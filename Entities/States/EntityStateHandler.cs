using UnityEngine;
using System;
public class EntityStateHandler
{
    private int MAX_ENTITIES = 10000;
    private bool[] _alive;
    private Vector2[] _positions;

    public EntityStateHandler(int maxEntities = 0)
    {
        if (maxEntities > MAX_ENTITIES) { Debug.LogWarning($"EntityStateHandler: Capacity of {maxEntities} exceeds MAX_ENTITIES of {MAX_ENTITIES}."); maxEntities = MAX_ENTITIES; }
        if (maxEntities == 0) { maxEntities = MAX_ENTITIES; }

        _alive = new bool[maxEntities];
        _positions = new Vector2[maxEntities];
    }

    public void SetAlive(int eID, bool alive)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "SetAlive"); return; }
        _alive[eID] = alive;
    }
    public void SetPosition(int eID, Vector2 position)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "SetPosition"); return; }
        _positions[eID] = position;
    }
    public bool IsAlive(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "IsAlive"); return false; }
        return _alive[eID];
    }
    public Vector2 GetPosition(int eID)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "GetPosition"); return Vector2.zero; }
        return _positions[eID];
    }
    public bool TryGetPosition(int eID, out Vector2 position)
    {
        if (OutOfBounds(eID)) { WarnOOB(eID, "TryGetPosition"); position = Vector2.zero; return false; }
        position = _positions[eID];
        return true;
    }

    /*
    * 
    * 
    * Private helpers
    * 
    * 
    */

    private bool OutOfBounds(int eID)
    {
        return eID < 0 || eID >= MAX_ENTITIES;
    }

    private void WarnOOB(int eID, string operation)
    {
        Debug.LogWarningFormat("EntityStateHandler: {0} attempted for entity ID {1} which is out of bounds.", operation, eID);
    }

}
