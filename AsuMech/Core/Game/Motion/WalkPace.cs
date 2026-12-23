using System;
using System.Numerics;

namespace AsuMech.Core.Game.Motion;

// Holds a steered player to the walk's sim speed. The client runs its player in real time, so in a
// fight played slower than life a bot-driven one would get everywhere early.
internal sealed class WalkPace
{
    // How far ahead of the pace an uneven frame may run; at full speed the client never catches it up.
    private const float Slack = 0.5f;
    // Faster than the walk by this much, something else is moving the player: a slide, a carry.
    private const float CarriedFactor = 1.5f;

    private Vector3? from;
    private float speed;
    private float budget = Slack;

    public void Walking(Vector3 position, float walkSpeed) => (from, speed) = (position, walkSpeed);

    public void Rest() => from = null;

    // Where the player should be by now, or null to leave them where the client put them.
    // `timeScale` is the fight's speed: `deltaSeconds` of it took the client deltaSeconds / timeScale.
    public Vector3? Settle(Vector3 position, float deltaSeconds, float timeScale)
    {
        if (timeScale >= 1f || from is not { } start) return null;
        budget = MathF.Min(Slack, budget + speed * deltaSeconds);
        var moved = new Vector2(position.X - start.X, position.Z - start.Z);
        var length = moved.Length();
        if (length > speed * deltaSeconds / timeScale * CarriedFactor) return null;
        if (length <= budget)
        {
            budget -= length;
            return null;
        }
        var kept = budget / length;
        budget = 0f;
        return new Vector3(start.X + moved.X * kept, position.Y, start.Z + moved.Y * kept);
    }
}
