using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Core.Game.Ai;

// Drives slot-ordered party movement from a scenario's position functions.
// Owns jitter, run speed, and event scheduling. Position functions return an
// AiMove whose entries are scenario-local XZ coords — same space MoveTo
// consumes, so AiManager forwards them as-is. Eye-spawn flip and slot
// reordering are handled inside the AiMove before it reaches here.
public sealed class AiManager
{
    // Measured in-game.
    public const float RunSpeed = 6.5f;
    public const float SprintSpeed = 8.3f;
    private const float DefaultJitter = 0.3f;
    // Move's deadline math leaves zero margin, and a move needing speed within a hair of RunSpeed
    // arrives short. Only ever makes arrival earlier.
    private const float MoveDeadlineSafetyMargin = 0.25f;

    private readonly SimWorld world;

    public AiManager(SimWorld world)
    {
        this.world = world;
    }

    /// <summary>Schedule bots movement</summary> 
    /// <param name="arrivalTime">If not empty, this is expected arrival time for bots. They will sprint if there is not enough time to walk, and they will leave as late as possible otherwise</param>
    /// <param name="sprint">Ignored if arrivalTime is set. Sprint towards target instead of walking</param>
    /// <param name="at">The step's time literal for the guidance key when `time` is relative (a move scheduled from inside an event)</param>
    /// <param name="live">The spot was picked off where players stand at that moment, so each client's bot picks its own</param>
    public void Move(float time, Func<IAiMove> positions, float jitter = DefaultJitter, float? arrivalTime = null, bool sprint = false, float? at = null, bool live = false,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var due = world.Events.Elapsed + MathF.Max(0f, time);
        world.Events.Add(time, () =>
        {
            // Fired late when the clock was moved past it (a skipped lead-in): what's left is
            // measured from now.
            var late = MathF.Max(0f, world.Events.Elapsed - due);
            var move = positions();
            for (int i = 0; i < 8; i++)
            {
                if (move[i] is not { } local) continue;
                var member = world.Party.Get(i);
                if (member == null || !member.IsAlive()) continue;
                // The player's slot gets the exact spot: a lesson shows it, and nobody else walks it.
                var isPlayer = ReferenceEquals(member, world.Party.Player);
                var target = isPlayer ? new Vector3(local.X, 0f, local.Y) : Jitter(new Vector3(local.X, 0f, local.Y), jitter);
                var partyMember = member as ISimPartyMember;
                var role = partyMember?.Role.ToString() ?? $"slot{i}";
                var dist = Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), new Vector2(target.X, target.Z));
                var (sprinting, delay) = arrivalTime is { } arrival
                    ? PlanArrival(dist, arrival - time - late - MoveDeadlineSafetyMargin)
                    : (sprint, 0f);
                var speed = sprinting ? SprintSpeed : RunSpeed;
                if (partyMember is { } seat)
                {
                    var order = new GuidanceOrder(GuidanceKey.Of(positions, at ?? time, $"{System.IO.Path.GetFileName(file)}:{line}"), seat.Role, target, world.Events.Elapsed, arrivalTime, sprinting);
                    world.RecordOrder(order);
                    if (isPlayer && world.Guidance is { } sink) sink.OnMove(order);
                }

                if (sprinting) partyMember?.UseSprint(dist / SprintSpeed + 1f);
                // `for`: the spot before the jitter, which each client rolls on its own stream.
                // `Move@`: the step as the guidance key names it, alike on every client; a `Live move@` only near the same spot.
                AsuMech.Core.DiagnosticLog.Info($"[AiManager] {(live ? "Live move" : "Move")}@{at ?? time:F1}: {role} ({member.Position.X:F1},{member.Position.Z:F1}) -> ({target.X:F1},{target.Z:F1}) for ({local.X:F2},{local.Y:F2}) {dist:F1}y{(sprinting ? " sprinting" : "")}{(delay > 0f ? $", leaving in {delay:F2}s" : "")}.");
                if (delay > 0f) world.Events.Add(delay, () => member.MoveTo(target, speed: speed), file, line);
                else member.MoveTo(target, speed: speed);
            }
        }, file, line);
    }

    // For a strat that decides each seat's spot as the fight unfolds instead of through Move's
    // position functions: records the order and guides the player's seat to it as Move does, without
    // moving anyone. `at` is the order's time literal when it has one, so the key matches across runs
    // whatever frame the event lands on; a reaction without one is keyed by the clock.
    public void Order(SimCharacter member, Vector3 target, float? at = null, float? arrivalTime = null, bool sprint = false,
        [CallerMemberName] string method = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (member is not ISimPartyMember seat) return;
        var key = new GuidanceKey(System.IO.Path.GetFileNameWithoutExtension(file), at ?? world.Events.Elapsed, $"{System.IO.Path.GetFileName(file)}:{line}", method);
        var order = new GuidanceOrder(key, seat.Role, target, world.Events.Elapsed, arrivalTime, sprint);
        world.RecordOrder(order);
        if (ReferenceEquals(member, world.Party.Player) && world.Guidance is { } sink) sink.OnMove(order);
    }

    // Order, then the move; a human's MoveTo stays a no-op, so only bots walk.
    public void MoveNow(SimCharacter member, Vector3 target, float speed, float? at = null, float? arrivalTime = null,
        [CallerMemberName] string method = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        Order(member, target, at, arrivalTime, speed > RunSpeed, method, file, line);
        member.MoveTo(target, speed);
    }

    // Walk, leaving as late as still arrives in time; sprint now if walking can't make it.
    private static (bool Sprint, float Delay) PlanArrival(float dist, float available)
    {
        var slack = available - dist / RunSpeed;
        return slack >= 0f ? (false, slack) : (true, 0f);
    }

    // `target` is read when the press happens and a null one skips it; no `target` presses on
    // themselves.
    public void UseAction(float time, PartyRole role, uint actionId, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => UseAction(time, role, _ => actionId, target, file, line);

    // The action picked from the member's job, e.g. Arm's Length or Surecast.
    public void UseAction(float time, PartyRole role, Func<byte, uint> actionForJob, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            if (world.Party.Get(role) is not ISimPartyMember member) return;
            var at = target?.Invoke();
            if (target is not null && at is null) return;
            member.UseAction(actionForJob(member.ClassJob), at);
        }, file, line);

    public void Automarker(float time, Func<Dictionary<PartyRole, Sign>> mapping, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            world.Party.ClearMarks();
            var marks = mapping();
            AsuMech.Core.DiagnosticLog.Info($"[AiManager] Automarker@{time:F1}: [{string.Join(", ", marks.Select(kv => $"{kv.Key}={kv.Value}"))}].");
            foreach (var (role, sign) in marks)
                if (world.Party.Get(role) is { } member && member.IsAlive())
                    world.Party.Mark(sign, member);
        }, file, line);
    }

    private Vector3 Jitter(Vector3 target, float radius)
    {
        var rng = world.Stream("ai-jitter");
        var theta = rng.NextDouble() * 2.0 * Math.PI;
        var r = radius * MathF.Sqrt((float)rng.NextDouble());
        return new Vector3(
            target.X + r * MathF.Cos((float)theta),
            target.Y,
            target.Z + r * MathF.Sin((float)theta));
    }
}
