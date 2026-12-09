using Xunit;

// MewUI's VisualTree traversal uses non-thread-safe UI-thread scratch buffers,
// so test classes constructing UI controls must execute sequentially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
