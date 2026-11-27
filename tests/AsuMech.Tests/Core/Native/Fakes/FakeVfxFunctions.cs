using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Tests;

internal sealed class FakeVfxFunctions : IVfxFunctions
{
    public HashSet<string> Paths { get; } = [];

    public IStaticVfxProxy? SpawnStatic(string path, Placement placement, Vector3 scale)
    {
        Paths.Add(path);
        return new FakeVfxHandle();
    }
}
