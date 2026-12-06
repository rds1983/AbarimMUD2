using Xunit;

// GameContext holds process-wide game singletons that tests swap in their setup, so test
// classes must not run in parallel or they would clobber each other's context.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
