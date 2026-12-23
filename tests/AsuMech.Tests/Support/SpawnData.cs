using AsuMech.Core.Game;

namespace AsuMech.Tests;

// A spawn as the client got it: its config, and the world placement handed with it.
internal sealed record SpawnData(object Config, Placement Placement);
