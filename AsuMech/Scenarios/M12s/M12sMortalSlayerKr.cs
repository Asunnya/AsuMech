using System;
using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.M12s;

public sealed class M12sMortalSlayerKr
{
    private const int Pairs = 4;

    private static readonly Vector2 InsideBait = new(6.9f, -8.7f);
    private static readonly Vector2 OutsideBait = new(13.4f, -13.5f);
    private static readonly Vector2 WaitOnThePurpleSide = new(12.7f, -3.4f);

    private static readonly PartyRole[] NearestToTheBossFirst = [PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.ShieldHealer, PartyRole.CasterDps];
    private static readonly Vector2[] JustAcrossTheMiddle = [new(-0.8f, -0.4f), new(-0.8f, 6.1f), new(-0.8f, 14.2f), new(-9f, 14.2f)];

    private readonly int purpleSide;
    private readonly Dictionary<PartyRole, (int Pair, bool Outside)> purpleSideBaits = [];
    private readonly Dictionary<PartyRole, int> farSideHit = [];

    public M12sMortalSlayerKr(int purpleSide, Func<int, bool, IReadOnlyList<bool>> purplesFalling)
    {
        this.purpleSide = purpleSide;
        var tanks = new Queue<PartyRole>([PartyRole.MainTank, PartyRole.OffTank]);
        var melees = new Queue<PartyRole>([PartyRole.MeleeDpsA, PartyRole.MeleeDpsB]);
        var outs = new Queue<PartyRole>(NearestToTheBossFirst);
        for (var pair = 0; pair < Pairs; pair++)
        {
            var here = purplesFalling(pair, purpleSide > 0);
            for (var i = 0; i < here.Count; i++)
                purpleSideBaits[(here[i] ? tanks : melees).Dequeue()] = (pair, here.Count > 1 && i == 0);
            for (var i = 0; i < purplesFalling(pair, purpleSide < 0).Count; i++)
                farSideHit[outs.Dequeue()] = pair;
        }
    }

    public Vector2 Station(PartyRole role, int pair)
    {
        if (farSideHit.TryGetValue(role, out var hit))
        {
            var line = JustAcrossTheMiddle[Array.IndexOf(NearestToTheBossFirst, role)];
            return hit < pair ? new Vector2(purpleSide * MathF.Abs(line.X), line.Y) : new Vector2(purpleSide * line.X, line.Y);
        }
        var (mine, outside) = purpleSideBaits[role];
        var spot = mine != pair ? WaitOnThePurpleSide + Opener.M12sOpenerAi.StackOffset(role) : outside ? OutsideBait : InsideBait;
        return new Vector2(purpleSide * spot.X, spot.Y);
    }
}
