namespace SquadRush.Pooling
{
    /// <summary>
    /// Optional callbacks for pooled objects. Use these instead of Start/OnDestroy
    /// to reset state, because pooled objects are reused, never re-created.
    /// </summary>
    public interface IPoolable
    {
        /// <summary>Called right after the object is activated and positioned.</summary>
        void OnSpawnedFromPool();

        /// <summary>Called right before the object is deactivated and returned.</summary>
        void OnReturnedToPool();
    }
}
