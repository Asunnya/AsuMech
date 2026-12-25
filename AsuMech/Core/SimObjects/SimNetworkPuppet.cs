using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Motion;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;

namespace AsuMech.Core.SimObjects;

// A party slot occupied by a real remote player. Same doppel spawn path as SimPartyNpc, but its
// position is the owner's reported pose and orders don't move it (RemoteMotion), so code that
// addresses every slot uniformly skips it the way it skips SimPlayer.
//
// Not a SimPartyNpc subclass: that class is sealed and the two share only a dozen lines.
public sealed class SimNetworkPuppet : SimNpc, ISimPartyMember
{
    private readonly RemoteMotion motion;

    public PartyRole Role { get; set; }
    public byte ClassJob { get; }
    public string DisplayName { get; }

    // The seat's own client plays it with a bot: its player's debug bot, or the host's bot as a
    // peer sees it. Multiplayer keeps it current.
    public bool BotDriven { get; internal set; }

    internal SimNetworkPuppet(IBattleCharaProxy proxy, Coordinates coordinates, PartyRole role, byte classJob, string name)
        : base(proxy, coordinates, self => new RemoteMotion(() => self.Proxy, coordinates))
    {
        motion = (RemoteMotion)Motion;
        Role = role;
        ClassJob = classJob;
        DisplayName = name;
    }

    public void ApplyNetworkPose(Vector3 position, float rotation, Vector3 velocity, bool jumping) => motion.ApplyPose(position, rotation, velocity, jumping);

    // Its walk alone, while the rest of the run stands frozen.
    internal void FollowPose(float deltaSeconds) => motion.Tick(deltaSeconds, new MotionGates(this.IsAlive(), MovementLocked, AnimationLock));

    public Vector3 PoseVelocity => motion.PoseVelocity;
    public bool PoseJumping => motion.PoseJumping;
    public override bool FlyingLate => PoseVelocity.Length() > RemoteMotion.FastestRun;

    // A forced move here only moves the host's copy through the owner's poses; MultiplayerManager
    // drains these to tell the owning peer to apply them to their real character.
    internal IReadOnlyList<ForcedMove> DrainForcedMoves() => motion.DrainForced();

    protected override void OnPacketSpawned(IBattleCharaProxy chara) => ActorControl.ZoneIn();

    public void OnKilled(bool byEnvironment)
    {
        GoDown(byEnvironment);
    }
}
