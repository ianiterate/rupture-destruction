using System.Runtime.CompilerServices;

// The Editor bake and the tests use Rupture's internal helpers (CellSolid); nothing else sees them.
[assembly: InternalsVisibleTo("Rupture.Editor")]
[assembly: InternalsVisibleTo("Rupture.Tests.Editor")]
