using Xunit.Sdk;
using Xunit.v3;

// Tests that load the fixture solution run MSBuild design-time builds, which write to the
// fixture project's obj/ folder. On a clean tree, parallel loads collide on those files
// ("being used by another process"), so the whole test assembly runs serially.
[assembly: Parallelization(Mode = ParallelMode.None)]
