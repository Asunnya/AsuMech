using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Dsr.P1Knights;
using AsuMech.Scenarios.Dsr.P2Thordan;
using AsuMech.Scenarios.Dsr.P3Nidhogg;
using AsuMech.Scenarios.Dsr.P6DoubleDragons;
using AsuMech.Scenarios.Dsr.P7DragonKing;
using AsuMech.Scenarios.Fru.P3OracleOfDarkness;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;
using AsuMech.Scenarios.M12s.IdyllicDream;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using AsuMech.Scenarios.Tea.P4PerfectAlexander;
using AsuMech.Scenarios.Top;
using AsuMech.Scenarios.Top.P2LimitlessSynergy;
using AsuMech.Scenarios.Ucob.P2Nael;
using AsuMech.Scenarios.Ucob.P3Heavensfall;
using AsuMech.Scenarios.Umad.P1TeleTrouncing;
using AsuMech.Scenarios.Umad.P2Forsaken;
using AsuMech.Scenarios.Umad.P3BlackHole;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AsuMech.Multiplayer;

// Wire format; the relay is a per-session broadcaster that knows nothing of it. Positions are
// flattened to floats: System.Text.Json doesn't serialize Vector3's fields without a converter.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "t", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
[JsonDerivedType(typeof(HelloMessage), "hello")]
[JsonDerivedType(typeof(LobbyStateMessage), "lobby")]
[JsonDerivedType(typeof(ClaimRoleMessage), "claim")]
[JsonDerivedType(typeof(ReleaseRoleMessage), "release")]
[JsonDerivedType(typeof(EnterMessage), "enter")]
[JsonDerivedType(typeof(EnteredMessage), "entered")]
[JsonDerivedType(typeof(StartMessage), "start")]
[JsonDerivedType(typeof(StartCheckMessage), "startCheck")]
[JsonDerivedType(typeof(StartCheckResponseMessage), "startCheckResponse")]
[JsonDerivedType(typeof(StartAbortMessage), "startAbort")]
[JsonDerivedType(typeof(SelfPoseMessage), "pose")]
[JsonDerivedType(typeof(GamePacketsMessage), "packets")]
[JsonDerivedType(typeof(RolesSnapshotMessage), "rolesSnapshot")]
[JsonDerivedType(typeof(RoleKilledMessage), "killed")]
[JsonDerivedType(typeof(KnockbackMessage), "knockback")]
[JsonDerivedType(typeof(TeleportMessage), "teleport")]
[JsonDerivedType(typeof(PushMessage), "push")]
[JsonDerivedType(typeof(CarryMessage), "carry")]
[JsonDerivedType(typeof(FollowMessage), "follow")]
[JsonDerivedType(typeof(MarchMessage), "march")]
[JsonDerivedType(typeof(EndMessage), "end")]
[JsonDerivedType(typeof(PingMessage), "ping")]
[JsonDerivedType(typeof(PongMessage), "pong")]
[JsonDerivedType(typeof(PeerStatusMessage), "status")]
[JsonDerivedType(typeof(SessionEndedMessage), "sessionEnded")]
[JsonDerivedType(typeof(ResetRequestMessage), "resetRequest")]
[JsonDerivedType(typeof(LeaveRequestMessage), "leaveRequest")]
[JsonDerivedType(typeof(AiReplayStateMessage), "aiReplayState")]
[JsonDerivedType(typeof(P2AiReplayStateMessage), "p2AiReplayState")]
[JsonDerivedType(typeof(P2LockonsUpdateMessage), "p2LockonsUpdate")]
[JsonDerivedType(typeof(AnnouncementMessage), "announcement")]
[JsonDerivedType(typeof(P4AiReplayStateMessage), "p4AiReplayState")]
[JsonDerivedType(typeof(P5AiReplayStateMessage), "p5AiReplayState")]
[JsonDerivedType(typeof(TopP6WaveCannon2AiReplayStateMessage), "topP6Wc2AiReplayState")]
[JsonDerivedType(typeof(TopP2OpenerAiReplayStateMessage), "topP2OpenerAiReplayState")]
[JsonDerivedType(typeof(TopP2LimitlessSynergyAiReplayStateMessage), "topP2LimitlessSynergyAiReplayState")]
[JsonDerivedType(typeof(TopP2PartySynergyAiReplayStateMessage), "topP2PsAiReplayState")]
[JsonDerivedType(typeof(TopP5SigmaAiReplayStateMessage), "topP5SigmaAiReplayState")]
[JsonDerivedType(typeof(TopP1ProgramLoopAiReplayStateMessage), "topP1ProgramLoopAiReplayState")]
[JsonDerivedType(typeof(TopP1PantokratorAiReplayStateMessage), "topP1PantokratorAiReplayState")]
[JsonDerivedType(typeof(TopP3MonitorsAiReplayStateMessage), "topP3MonitorsAiReplayState")]
[JsonDerivedType(typeof(TopP3IntermissionAiReplayStateMessage), "topP3IntermissionAiReplayState")]
[JsonDerivedType(typeof(TopP3HelloWorldAiReplayStateMessage), "topP3HelloWorldAiReplayState")]
[JsonDerivedType(typeof(TopP4BlueScreenAiReplayStateMessage), "topP4BlueScreenAiReplayState")]
[JsonDerivedType(typeof(TopP6AlphaOmegaAiReplayStateMessage), "topP6AlphaOmegaAiReplayState")]
[JsonDerivedType(typeof(TopP5OmegaAiReplayStateMessage), "topP5OmegaAiReplayState")]
[JsonDerivedType(typeof(UltimatePredationAiReplayStateMessage), "ultimatePredationAiReplayState")]
[JsonDerivedType(typeof(TopP5DeltaAiReplayStateMessage), "topP5DeltaAiReplayState")]
[JsonDerivedType(typeof(UmadP3LimitCutAiReplayStateMessage), "umadP3LimitCutAiReplayState")]
[JsonDerivedType(typeof(UmadP1OpeningAiReplayStateMessage), "umadP1OpeningAiReplayState")]
[JsonDerivedType(typeof(UmadP2TrinesAiReplayStateMessage), "umadP2TrinesAiReplayState")]
[JsonDerivedType(typeof(UmadP3DecisiveBattleAiReplayStateMessage), "umadP3DecisiveBattleAiReplayState")]
[JsonDerivedType(typeof(UmadP1TeleTrouncingAiReplayStateMessage), "umadP1TeleTrouncingAiReplayState")]
[JsonDerivedType(typeof(UmadP5FloodAiReplayStateMessage), "umadP5FloodAiReplayState")]
[JsonDerivedType(typeof(UcobP5ExaflaresAiReplayStateMessage), "ucobP5ExaflaresAiReplayState")]
[JsonDerivedType(typeof(UcobP1TwintaniaAiReplayStateMessage), "ucobP1TwintaniaAiReplayState")]
[JsonDerivedType(typeof(UcobP2NaelAiReplayStateMessage), "ucobP2NaelAiReplayState")]
[JsonDerivedType(typeof(UcobP3SeventhUmbralEraAiReplayStateMessage), "ucobP3SeventhUmbralEraAiReplayState")]
[JsonDerivedType(typeof(UcobP3QuickmarchAiReplayStateMessage), "ucobP3QuickmarchAiReplayState")]
[JsonDerivedType(typeof(UcobP3BlackfireAiReplayStateMessage), "ucobP3BlackfireAiReplayState")]
[JsonDerivedType(typeof(UcobP3FellruinAiReplayStateMessage), "ucobP3FellruinAiReplayState")]
[JsonDerivedType(typeof(UcobP3HeavensfallAiReplayStateMessage), "ucobP3HeavensfallAiReplayState")]
[JsonDerivedType(typeof(UcobP3TenstrikeAiReplayStateMessage), "ucobP3TenstrikeAiReplayState")]
[JsonDerivedType(typeof(UcobP3GrandOctetAiReplayStateMessage), "ucobP3GrandOctetAiReplayState")]
[JsonDerivedType(typeof(UcobP4AddsAiReplayStateMessage), "ucobP4AddsAiReplayState")]
[JsonDerivedType(typeof(UcobP5GoldenBahamutAiReplayStateMessage), "ucobP5GoldenBahamutAiReplayState")]
[JsonDerivedType(typeof(UmadP5CelestriadAiReplayStateMessage), "umadP5CelestriadAiReplayState")]
[JsonDerivedType(typeof(UmadP5OrchestraAiReplayStateMessage), "umadP5OrchestraAiReplayState")]
[JsonDerivedType(typeof(UmadP5ForsakenAiReplayStateMessage), "umadP5ForsakenAiReplayState")]
[JsonDerivedType(typeof(UltimateSuppressionAiReplayStateMessage), "ultimateSuppressionAiReplayState")]
[JsonDerivedType(typeof(LivePlanUpdateMessage), "livePlanUpdate")]
[JsonDerivedType(typeof(UwuP1GarudaAiReplayStateMessage), "uwuP1GarudaAiReplayState")]
[JsonDerivedType(typeof(UwuP2IfritAiReplayStateMessage), "uwuP2IfritAiReplayState")]
[JsonDerivedType(typeof(UwuP3TitanAiReplayStateMessage), "uwuP3TitanAiReplayState")]
[JsonDerivedType(typeof(UltimateAnnihilationAiReplayStateMessage), "ultimateAnnihilationAiReplayState")]
[JsonDerivedType(typeof(PrimalRouletteAiReplayStateMessage), "primalRouletteAiReplayState")]
[JsonDerivedType(typeof(FruP2UsurperOfFrostAiReplayStateMessage), "fruP2UsurperOfFrostAiReplayState")]
[JsonDerivedType(typeof(FruP3OracleOfDarknessAiReplayStateMessage), "fruP3OracleOfDarknessAiReplayState")]
[JsonDerivedType(typeof(FruP4UsurperAndOracleAiReplayStateMessage), "fruP4UsurperAndOracleAiReplayState")]
[JsonDerivedType(typeof(FruP5PandoraAiReplayStateMessage), "fruP5PandoraAiReplayState")]
[JsonDerivedType(typeof(FruNoRollsAiReplayStateMessage), "fruNoRollsAiReplayState")]
[JsonDerivedType(typeof(FruP1FatebreakerAiReplayStateMessage), "fruP1FatebreakerAiReplayState")]
[JsonDerivedType(typeof(TeaP1LivingLiquidAiReplayStateMessage), "teaP1LivingLiquidAiReplayState")]
[JsonDerivedType(typeof(TeaI1LimitCutAiReplayStateMessage), "teaI1LimitCutAiReplayState")]
[JsonDerivedType(typeof(TeaP2BjCcAiReplayStateMessage), "teaP2BjCcAiReplayState")]
[JsonDerivedType(typeof(TeaI2TemporalStasisAiReplayStateMessage), "teaI2TemporalStasisAiReplayState")]
[JsonDerivedType(typeof(TeaP3AlexanderPrimeAiReplayStateMessage), "teaP3AlexanderPrimeAiReplayState")]
[JsonDerivedType(typeof(TeaP4PerfectAlexanderAiReplayStateMessage), "teaP4PerfectAlexanderAiReplayState")]
[JsonDerivedType(typeof(M12sIdyllicDreamAiReplayStateMessage), "m12sIdyllicDreamAiReplayState")]
[JsonDerivedType(typeof(DsrP1KnightsAiReplayStateMessage), "dsrP1KnightsAiReplayState")]
[JsonDerivedType(typeof(DsrP2ThordanAiReplayStateMessage), "dsrP2ThordanAiReplayState")]
[JsonDerivedType(typeof(DsrP3NidhoggAiReplayStateMessage), "dsrP3NidhoggAiReplayState")]
[JsonDerivedType(typeof(DsrP4EyesAiReplayStateMessage), "dsrP4EyesAiReplayState")]
[JsonDerivedType(typeof(DsrP4RewindAiReplayStateMessage), "dsrP4RewindAiReplayState")]
[JsonDerivedType(typeof(DsrP5WrathAiReplayStateMessage), "dsrP5WrathAiReplayState")]
[JsonDerivedType(typeof(DsrP5DeathAiReplayStateMessage), "dsrP5DeathAiReplayState")]
[JsonDerivedType(typeof(DsrP6DoubleDragonsAiReplayStateMessage), "dsrP6DoubleDragonsAiReplayState")]
[JsonDerivedType(typeof(DsrP7DragonKingAiReplayStateMessage), "dsrP7DragonKingAiReplayState")]
[JsonDerivedType(typeof(DsrP7DragonKingFacingUpdateMessage), "dsrP7DragonKingFacingUpdate")]
[JsonDerivedType(typeof(TopP5DeltaBeyondDefenseUpdateMessage), "topP5DeltaBeyondDefenseUpdate")]
[JsonDerivedType(typeof(TopP2LimitlessSynergyBeyondDefenseUpdateMessage), "topP2LimitlessSynergyBeyondDefenseUpdate")]
[JsonDerivedType(typeof(TopP4BlueScreenStacksUpdateMessage), "topP4BlueScreenStacksUpdate")]
[JsonDerivedType(typeof(TopP5OmegaHelloWorld2UpdateMessage), "topP5OmegaHelloWorld2Update")]
[JsonDerivedType(typeof(FruP4CrystallizeTimeDragonPuddlesUpdateMessage), "fruP4CrystallizeTimeDragonPuddlesUpdate")]
[JsonDerivedType(typeof(PeerAppliedEnemyStatusMessage), "peerAppliedEnemyStatus")]
[JsonDerivedType(typeof(PeerAppliedRoleStatusMessage), "peerAppliedRoleStatus")]
[JsonDerivedType(typeof(KickMessage), "kick")]
[JsonDerivedType(typeof(ActedMessage), "acted")]
[JsonDerivedType(typeof(StreamStateMessage), "streamState")]
[JsonDerivedType(typeof(StreamGapMessage), "streamGap")]
[JsonDerivedType(typeof(StreamLostMessage), "streamLost")]
public abstract record MpMessage
{
    // Its place in the sender's stream (SessionStream); 0 outside it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long Seq { get; init; }

    // On a peer's numbered message, or its StreamLost, which of its streams it's about: each join
    // starts a new one.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long Epoch { get; init; }
}

// Sent outside the sender's stream: never numbered, kept or sent again. Only the newest one
// matters (poses, pings, statuses), or it keeps the stream itself in step.
internal interface IUnsequencedMessage;

// Host -> PeerId, answering the Hello of its stream StreamEpoch: the host's latest message (where
// a fresh join starts) and the last of that stream's the host has taken.
public sealed record StreamStateMessage(Guid PeerId, long StreamEpoch, long Sent, long Received) : MpMessage, IHostOnlyMessage, IUnsequencedMessage;

// How far the host has taken one peer's stream, named by its epoch: a peer that joined again only
// trusts what is about its current one.
public sealed record StreamCursor(Guid PeerId, long Epoch, long Received);

// The sender lacks the other end's messages from From on. From a peer, PeerId is the sender;
// from the host, the peer whose stream it is.
public sealed record StreamGapMessage(Guid PeerId, long From) : MpMessage, IPeerMessage, IUnsequencedMessage;

// The answer to a StreamGap that can't be filled any more: go on from Next. PeerId as StreamGap's.
public sealed record StreamLostMessage(Guid PeerId, long Next) : MpMessage, IPeerMessage, IUnsequencedMessage;

// Only the host legitimately sends these; DispatchCore drops one the relay says came from
// elsewhere. A relay without "senderIdentity" can't attest, and the tag then defaults to
// trusted.
internal interface IHostOnlyMessage;

// A peer may send these, naming itself: the only types RelayWire.PeerMessageTypes takes from a
// peer, and the host drops one whose PeerId isn't its sender.
internal interface IPeerMessage
{
    Guid PeerId { get; }
}

// One generic Dispatch case per interface instead of one per scenario (see IMultiplayerReplayable).
internal interface IScenarioReplayStateMessage : IHostOnlyMessage;
internal interface IScenarioMidRunUpdateMessage : IHostOnlyMessage;

// Peer -> host on connect. Version/Checksum catch a build mismatch before it desyncs. Stream*: the
// peer's stream (a new epoch for each join) and how far it has taken the host's, -1 if not yet.
// DebugBot: the peer's own debug bot plays its seat.
public sealed record HelloMessage(Guid PeerId, string DisplayName, string Version, string Checksum, byte ClassJob = 0,
    long StreamEpoch = 0, long StreamSent = 0, long StreamReceived = -1, bool DebugBot = false) : MpMessage, IPeerMessage, IUnsequencedMessage;

public sealed record PeerBuildInfo(string Version, string Checksum)
{
    public string ShortChecksum => Checksum.Length >= 6 ? Checksum[..6] : Checksum;
}

// Full state, so a client that missed an update self-heals and a late joiner resolves the same
// scenario/strat/waymark and clock. ScenarioSettings is the display summary; ScenarioSettingsJson
// is the same overrides for a peer to actually apply (see ScenarioSettingsSync). DebugBots: the
// players, the host included, whose own debug bot plays their seat.
public sealed record LobbyStateMessage(
    Guid HostId,
    Dictionary<PartyRole, Guid> ClaimedBy,
    Dictionary<Guid, string> Names,
    Dictionary<Guid, PeerBuildInfo> Builds,
    Dictionary<Guid, byte> Jobs,
    bool Started,
    int ScenarioIndex,
    int SelectedAi,
    int SelectedWaymark,
    List<string>? ScenarioSettings = null,
    string? ScenarioSettingsJson = null,
    RunClockState? Clock = null,
    List<Guid>? DebugBots = null) : MpMessage, IHostOnlyMessage;

// The host's event clock when the message left. A peer starts its run from it instead of from
// zero, which would leave it behind by the host's load time plus the travel time. FrameSeconds is
// the host's average frame, part of the lead the peer takes on top.
public sealed record RunClockState(float EventClock, float FrameSeconds);

public sealed record ClaimRoleMessage(Guid PeerId, PartyRole Role) : MpMessage, IPeerMessage;
public sealed record ReleaseRoleMessage(Guid PeerId) : MpMessage, IPeerMessage;

// The named peer leaves on receipt. Banned: the host also drops everything it sends afterwards,
// a fresh Hello included, until unbanned.
public sealed record KickMessage(Guid PeerId, bool Banned = false) : MpMessage, IHostOnlyMessage;

// After the start check: everyone zones in and sets the run's stage (Game.PrepareRun), answering
// with EnteredMessage; the host starts once all have.
public sealed record EnterMessage : MpMessage, IHostOnlyMessage;

public sealed record EnteredMessage(Guid PeerId) : MpMessage, IPeerMessage;

public sealed record StartMessage(RunClockState? Clock = null) : MpMessage, IHostOnlyMessage;

// Sent before StartMessage; every claimed peer answers, so "can't start" reaches the host
// instead of the peer's own start refusing it unseen.
public sealed record StartCheckMessage : MpMessage, IHostOnlyMessage;

public sealed record StartCheckResponseMessage(Guid PeerId, bool Ready, string? Reason) : MpMessage, IPeerMessage;

// The start check is advisory (a host can skip it, and state changes in between), so the
// receiver re-checks on Start; the host then ends the run for everyone and names the reason.
public sealed record StartAbortMessage(Guid PeerId, string Reason) : MpMessage, IPeerMessage;

// Peer -> host. Applied to that peer's SimNetworkPuppet and republished in the next Roles list.
// VX/VZ: the player's own velocity over the ground, so the others' copies carry on at their pace
// between poses and know when they stopped. Jumping: their own client has them in a jump.
public sealed record SelfPoseMessage(Guid PeerId, float X, float Y, float Z, float Rotation, float VX, float VZ, bool Jumping) : MpMessage, IPeerMessage, IUnsequencedMessage;

// The players' seats, the host's own included, where the host has them.
public sealed record RoleState(PartyRole Role, float X, float Y, float Z, float Rotation, float VX, float VZ, bool Jumping);

public sealed record RolesSnapshotMessage(List<RoleState> Roles) : MpMessage, IHostOnlyMessage, IUnsequencedMessage;

// One per Game.PartyMemberKilled; the recipient kills whatever holds that role locally.
public sealed record RoleKilledMessage(PartyRole Role, string Cause) : MpMessage, IHostOnlyMessage;

// One per knockback on a SimNetworkPuppet, applied to whoever holds that role locally. Row: the
// Knockback sheet row, whose ActionEffect entry that seat's own client applies itself.
public sealed record KnockbackMessage(PartyRole Role, float SourceX, float SourceY, float SourceZ, uint Row) : MpMessage, IHostOnlyMessage;

// The other forced movements a scenario applies to a party member, each from the matching
// ForcedMove on a SimNetworkPuppet. Push takes DurationSeconds when > 0, else Distance / Speed;
// Follow with a null TargetRole releases the follow; March walks to (X, Y, Z) at Speed. A Carry's
// Timeline is the one its character plays, null for the plain warp, and left off the wire then.
public sealed record TeleportMessage(PartyRole Role, float X, float Y, float Z, float Rotation) : MpMessage, IHostOnlyMessage;
public sealed record PushMessage(PartyRole Role, float Heading, float Distance, float Speed, float DurationSeconds) : MpMessage, IHostOnlyMessage;
public sealed record CarryMessage(PartyRole Role, float X, float Y, float Z,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ushort? Timeline = null) : MpMessage, IHostOnlyMessage;
public sealed record FollowMessage(PartyRole Role, PartyRole? TargetRole, uint TargetEnemy, float Speed) : MpMessage, IHostOnlyMessage;
public sealed record MarchMessage(PartyRole Role, float X, float Y, float Z, float Speed) : MpMessage, IHostOnlyMessage;

// ReturnedToInn distinguishes Reset() (stays in-zone) from Leave() (unloads); both clear
// ActiveScenario identically. Reason is set only when the group couldn't otherwise explain
// the end (see StartAbortMessage).
public sealed record EndMessage(bool ReturnedToInn, string? Reason = null) : MpMessage, IHostOnlyMessage;

// Every PingIntervalSeconds, lobby included. SentAtMs is the host's own clock and only the
// host compares it. StreamSent: the host's latest message; StreamReceived: how far it has taken
// each peer's. Clock: the run's, while one is up.
public sealed record PingMessage(long SentAtMs, long StreamSent = 0, List<StreamCursor>? StreamReceived = null, RunClockState? Clock = null)
    : MpMessage, IHostOnlyMessage, IUnsequencedMessage;

public sealed record PongMessage(Guid PeerId, long SentAtMs, long StreamEpoch = 0, long StreamSent = 0, long StreamReceived = -1) : MpMessage, IPeerMessage, IUnsequencedMessage;

public sealed record PeerStatusEntry(float? LatencyMs, float SecondsSinceLastSeen);

public sealed record PeerStatusMessage(Dictionary<Guid, PeerStatusEntry> Statuses) : MpMessage, IHostOnlyMessage, IUnsequencedMessage;

// From whoever clicks Leave session. Ends the session for everyone only when
// PeerId == Session.HostId; a departing peer is just dropped from the roster.
public sealed record SessionEndedMessage(Guid PeerId) : MpMessage, IPeerMessage;

// Peer -> host. The host resets its authoritative run, which reaches everyone via EndMessage.
public sealed record ResetRequestMessage(Guid PeerId) : MpMessage, IPeerMessage;

// Peer -> host: end the run for everyone; the session stays up. SessionEndedMessage instead
// disconnects the sender.
public sealed record LeaveRequestMessage(Guid PeerId) : MpMessage, IPeerMessage;

// The host's per-run rolls, the subset UmadP3BlackHoleAi reads (UmadP3BlackHoleState
// .FromNetworkReplay). ThunderSet1/2 carry the host's real plan so a debug-bot peer
// self-applies the right kit.
public sealed record AiReplayStateMessage(
    PartyRole[] Roles, PartyRole[] StackTargets, uint[] SlapAttacks,
    float[] KefkaPositionRadians, uint ImplosionAttack,
    ThunderIIIAssignment ThunderSet1, ThunderIIIAssignment ThunderSet2) : MpMessage, IScenarioReplayStateMessage;

// The whole P2 state surface: every field is a plain value and 7 Ai variants read different subsets.
public sealed record P2AiReplayStateMessage(
    EndAttack[] EndAttacks, float NewNorthRadians, int Rotation, Dictionary<PartyRole, uint> Lockons, bool FinalBaitBetweenTowers = false) : MpMessage, IScenarioReplayStateMessage;

// Lockons are reassigned mid-run by ReapplyLockons (host-only); a stale replay lookup would
// miss and throw inside EventScheduler.Tick, killing every later scheduled move.
public sealed record P2LockonsUpdateMessage(Dictionary<PartyRole, uint> Lockons) : MpMessage, IScenarioMidRunUpdateMessage;

// Replay of SimWorld.Announce: a scenario's own mid-run message to the party.
public sealed record AnnouncementMessage(string Text) : MpMessage, IHostOnlyMessage;

// The subset UmadP4KefkaSaysAi reads (UmadP4KefkaSaysState.FromNetworkReplay); MysteryCast
// reduced to its three scalars.
public sealed record P4AiReplayStateMessage(
    int[] MysteryBlizzardOffset, int[] MysteryLightningOffset, float[] MysteryLightningOrientation,
    bool Wave1First, PartyRole[] Wave1, bool Wave1True, PartyRole[] Wave2, bool Wave2True,
    bool InfernoIsTrue, bool TsunamiIsTrue, PartyRole[] Wave3, bool[] Wounds,
    bool Antilight0IsWhite, float NeoExdeathDirectionRadians) : MpMessage, IScenarioReplayStateMessage;

// LeftOrder/RightOrder is the whole meaningful state; Timeline/SpreadTick are rebuilt locally.
public sealed record P5AiReplayStateMessage(int[] LeftOrder, int[] RightOrder) : MpMessage, IScenarioReplayStateMessage;

// The whole UmadP3LimitCutState roll: first clone spot and walk direction, the eight numbers,
// who carries Headwind, the intercardinal the bosses are held at, and the Umbra Smash bait.
public sealed record UmadP3LimitCutAiReplayStateMessage(
    int StartSpot, bool Clockwise, PartyRole[] Numbers, PartyRole[] Headwinds, int BossSpot, PartyRole BaitRole,
    ThunderIIIAssignment ThunderPlan) : MpMessage, IScenarioReplayStateMessage;

// The whole UmadP1TeleTrouncingState roll, parallel arrays indexed by Roles. Spots derive from
// Debuffs on receipt.
public sealed record UmadP1TeleTrouncingAiReplayStateMessage(
    bool DpsGetsDifferent, bool DpsGetsConfused,
    PartyRole[] Roles, TelePortentDirection[] FirstDirections, TelePortentDirection[] SecondDirections, bool[] Polarity,
    PartyRole ConfettiStackSupport, PartyRole ConfettiStackDps,
    bool GazeInverted, bool FireIsStack, bool FireIsLie, PartyRole FireStackSupport, PartyRole FireStackDps,
    int ThunderRealOffset, bool ThunderOrientationFlipped, bool ThunderIsLie, KrLastMysteryMagic LastMysteryMagic) : MpMessage, IScenarioReplayStateMessage;

// The subset UmadP1OpeningAi reads. RealIce: whether each Blizzard set really hits NW and SE;
// Confetti: support and DPS of the first two pairs, flattened.
public sealed record UmadP1OpeningAiReplayStateMessage(
    bool TetheredAreDps, bool FireIsStack, bool[] RealIce, int ThunderRealOffset, bool ThunderOrientationFlipped,
    PartyRole[] LaserTargets, PartyRole[] Confetti, bool[] GravitasOnDps, bool[] WillEast) : MpMessage, IScenarioReplayStateMessage;

// The whole UmadP2TrinesState roll; Outer is the six outer trines in the order they land.
public sealed record UmadP2TrinesAiReplayStateMessage(bool CleaveWest, bool MiddleLoneEast, int[] Outer) : MpMessage, IScenarioReplayStateMessage;

// The subset UmadP3DecisiveBattleAi reads.
public sealed record UmadP3DecisiveBattleAiReplayStateMessage(
    int WindSpot, bool FireClockwiseOfWind, bool FireShort, bool Latitudinal, PartyRole EntropySupport, PartyRole EntropyDps) : MpMessage, IScenarioReplayStateMessage;

// The whole UmadP5FloodState roll; the stack target is rolled per tick on the host and never
// read by the Ai.
public sealed record UmadP5FloodAiReplayStateMessage(
    bool NeSwReversed, bool NwSeReversed, bool NeSwFirst, int StartQuadrant, bool RotationClockwise) : MpMessage, IScenarioReplayStateMessage;

// The set's travel direction plus the order its six lanes fire in; everything else about the
// pattern is derived from those two.
public sealed record UcobP5ExaflaresAiReplayStateMessage(
    float DirectionRadians, float[] LaneOrder) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP1TwintaniaAi reads; HatchTargets: one set per Generate.
public sealed record UcobP1TwintaniaAiReplayStateMessage(
    PartyRole FirstFireballTarget, PartyRole[][] HatchTargets, PartyRole LiquidHellTarget) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP2NaelAi reads; each quote is an index into its own choices in UcobP2NaelState.
// Doom and the cleansing circles it reads off its own screen.
public sealed record UcobP2NaelAiReplayStateMessage(
    int[] Quotes, PartyRole[] FireTargets, PartyRole[][] ThunderTargets, PartyRole[][] DoomTargets, PartyRole[][] WingsTargets, PartyRole RavenDiveTarget,
    int[] DragonSlots, NaelPush Push, int DivebombQuote, PartyRole[] DivebombTargets, PartyRole[] DivebombSpreads,
    PartyRole DivebombStackTarget, DivebombBaits DivebombBaits) : MpMessage, IScenarioReplayStateMessage;

// Nothing is rolled: it only starts a bot peer's strat.
public sealed record UcobP3SeventhUmbralEraAiReplayStateMessage : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3QuickmarchAi reads.
public sealed record UcobP3QuickmarchAiReplayStateMessage(float DiveFromRadians, PartyRole EarthShakerDps) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3BlackfireAi reads.
public sealed record UcobP3BlackfireAiReplayStateMessage(
    float NaelFromRadians, PartyRole LiquidHellTarget, PartyRole[] StackTargets) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3FellruinAi reads; Quote is an index into UcobP3FellruinState.QuoteChoices.
public sealed record UcobP3FellruinAiReplayStateMessage(int Quote, int BahamutSlot, bool NaelClockwiseOfBahamut) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3HeavensfallAi reads.
public sealed record UcobP3HeavensfallAiReplayStateMessage(
    HeavensfallFormation Formation, int NaelStep, int[] TowerSlots, PartyRole MegaflareDiveTarget, PartyRole TwistingDiveTarget,
    PartyRole[] TwisterTargets, PartyRole[] MegaflarePuddleTargets, bool BurstsClockwise) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3TenstrikeAi reads; the second Earth Shakers are the four left over.
public sealed record UcobP3TenstrikeAiReplayStateMessage(PartyRole[] HatchTargets, PartyRole[] FirstEarthShakers) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP3GrandOctetAi reads.
public sealed record UcobP3GrandOctetAiReplayStateMessage(
    int BahamutSlot, int NaelSlot, int TwintaniaSlot, PartyRole TwintaniaTarget, PartyRole[] StackTargets,
    PartyRole[] TwisterTargets) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP4AddsAi reads; Quotes: indices into UcobP4AddsState.QuoteChoices.
public sealed record UcobP4AddsAiReplayStateMessage(PartyRole TwintaniaTank, int[] Quotes, PartyRole[][] HatchTargets) : MpMessage, IScenarioReplayStateMessage;

// The subset UcobP5GoldenBahamutAi reads: each Exaflare set as in UcobP5ExaflaresAiReplayStateMessage.
public sealed record UcobP5GoldenBahamutAiReplayStateMessage(
    float[] DirectionsRadians, float[][] LaneOrders, PartyRole FirstInvulnTank) : MpMessage, IScenarioReplayStateMessage;

// Elements and the Catastrophic Choice travel as indices into UmadP5CelestriadState's own fixed
// orders; -1 is "free"/"none". Tower indices index AllTowers, which is fixed for a run.
// TowerElementOrder carries the NE/S/NW sector permutation; null is the legacy fixed layout.
public sealed record UmadP5CelestriadAiReplayStateMessage(
    int[] DoubleElement, Dictionary<PartyRole, int> PlayerDebuffElement,
    int[][] SetActiveTowers, int[] AeroVariant, int[]? TowerElementOrder = null) : MpMessage, IScenarioReplayStateMessage;

// The subset UmadP5OrchestraAi reads; the peer's own scenario knows which Orchestra it is.
public sealed record UmadP5OrchestraAiReplayStateMessage(PartyRole[] FirstHolies) : MpMessage, IScenarioReplayStateMessage;

// The strats read none of the rolls: it only starts a bot peer's.
public sealed record UmadP5ForsakenAiReplayStateMessage : MpMessage, IScenarioReplayStateMessage;

// Who has what. The state's other fields are live SimCharacter handles the peer resolves from
// its own party, and LightPillarPlacement is host-only (the Ai never reads it).
public sealed record UltimateSuppressionAiReplayStateMessage(
    PartyRole LightPillar, PartyRole[] MistralSongs, PartyRole[] Eruptions,
    PartyRole Gaol, PartyRole FlamingCrush, int[] SuppressionSpotOrder) : MpMessage, IScenarioReplayStateMessage;

// One step of a strat's LivePlan: a spot per seat in PartyRole order, null for a seat it leaves be.
public sealed record LivePlanStep(float At, float?[] X, float?[] Z, bool Sprint = false);

public sealed record LivePlanUpdateMessage(List<LivePlanStep> Steps) : MpMessage, IScenarioMidRunUpdateMessage;

// The subset UwuP1GarudaAi reads: each sister's cardinal clockwise from north, and who the first
// song picks. The steps read off the party follow in LivePlanUpdateMessage, as in the next three.
public sealed record UwuP1GarudaAiReplayStateMessage(int SuparnaSongCardinal, int ChiradaSongCardinal, PartyRole MistralSongTarget) : MpMessage, IScenarioReplayStateMessage;

// The subset UwuP2IfritAi reads; cardinals clockwise from north.
public sealed record UwuP2IfritAiReplayStateMessage(
    int OpenerSafeCardinal, int NailCardinal, PartyRole HowlFirst, PartyRole HowlSecond) : MpMessage, IScenarioReplayStateMessage;

// The subset UwuP3TitanAi reads; cardinals clockwise from north.
public sealed record UwuP3TitanAiReplayStateMessage(
    int FirstJumpCardinal, int SecondJumpCardinal, bool SafeSideRight, PartyRole[] GaolTargets, PartyRole JailedHealer) : MpMessage, IScenarioReplayStateMessage;

// The subset UltimateAnnihilationAi reads.
public sealed record UltimateAnnihilationAiReplayStateMessage(PartyRole SearingWindTarget, bool UltimaAboveHalf, bool IfritSouthWest) : MpMessage, IScenarioReplayStateMessage;

// The primals' order, as its index in PrimalRouletteState.Orders.
public sealed record PrimalRouletteAiReplayStateMessage(int Order) : MpMessage, IScenarioReplayStateMessage;

// Every roll; the Hand mechanics are decided live and the peer reads them off the Hand.
public sealed record TeaP1LivingLiquidAiReplayStateMessage(
    int FirstOpenSide, int SecondOpenSide, int FirstCalmTornado, int SecondCalmTornado,
    bool FirstHandOrbFromEarlier, bool SecondHandOrbFromEarlier, int UntetheredTornado, bool MainTankHoldsEarlierTether,
    PartyRole[] Throttled) : MpMessage, IScenarioReplayStateMessage;

// The numbers and the first Hawk Blaster axis; a dead number's retarget is the host's alone.
public sealed record TeaI1LimitCutAiReplayStateMessage(PartyRole[] Numbers, int FirstBlasterAxis, bool SixOnTheLamp = false) : MpMessage, IScenarioReplayStateMessage;

// Every roll; water's later holders are picked live and the peer reads them off its own screen.
// Nisi and Judgment: a letter per role in PartyRole order, -1 for none.
public sealed record TeaP2BjCcAiReplayStateMessage(
    bool NisiOnDps, int[] Nisi, int[] Judgment, PartyRole FirstWater, PartyRole FirstLightning, int ChakramAxis,
    PartyRole[] Enumerations, PartyRole IceTank, int BotPacing) : MpMessage, IScenarioReplayStateMessage;

// Debuffs: one per role in PartyRole order (StasisDebuff).
public sealed record TeaI2TemporalStasisAiReplayStateMessage(bool BruteJusticeEast, int[] Debuffs) : MpMessage, IScenarioReplayStateMessage;

// Every roll; the chakrams' and Incinerating Heat's targets are picked live and the peer reads them
// off its own screen. Aggravated Assault is the two DPS left over.
public sealed record TeaP3AlexanderPrimeAiReplayStateMessage(
    P3Practice Practice, PartyRole[] OrbHolders, PartyRole RestrainingOrderTank, PartyRole RestrainingOrderDps, PartyRole SharedSentence,
    bool AlexanderPrimeNorth, int SacramentSpot, bool BruteJusticeNorthWest, bool PuddlesMirrored, PartyRole[] Numbers,
    PartyRole[] Enumerations) : MpMessage, IScenarioReplayStateMessage;

// Every roll; the spreads a death leaves are re-aimed live and the peer reads them off its own
// screen. Clones are in projection-id order, BetaClones by BetaRole.
public sealed record TeaP4PerfectAlexanderAiReplayStateMessage(
    P4Practice Practice, PartyRole LightBeacon, PartyRole DarkBeacon, PartyRole[] LightFollowers, bool FinalWordMotionFirst,
    bool OpticalSpreadFirst, PartyRole[] OpticalStackTargets, PartyRole[] AlphaClones, bool AlphaFirstMotion, bool AlphaSecondMotion,
    int AlphaSafeClone, PartyRole[] BetaClones, bool BetaOpticalStack, int BetaOpticalClone, int BetaDonutClone, int[][] JudgmentOrders,
    PartyRole[] GraceTargets, int BotSeed) : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP1KnightsAi reads; Symbols is indexed by PartyRole.
public sealed record DsrP1KnightsAiReplayStateMessage(
    PartyRole[] FirstSlashTargets, PartyRole[] SecondSlashTargets, float AdelphelLandingBearing, float AdelphelFirstDashBearing,
    ChainSymbol[] Symbols, Dimension SecondDimension) : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP2ThordanAi reads, with the practiced part; the first Sanctity towers travel as
// parallel arrays. The steps read off the fight follow in LivePlanUpdateMessage.
public sealed record DsrP2ThordanAiReplayStateMessage(
    DsrP2Practice Practice, float ThordanBearing, float SafeLineBearing, float GuerriqueBearing, PartyRole[] Defamations,
    PartyRole[] ShieldBashTethers, KnightSide? MainTankKnight, bool SanctityClockwise, float DarkKnightBearing,
    float SanctityThordanBearing, float EyeBearing, PartyRole FirstPlungeTarget, PartyRole SecondPlungeTarget,
    PartyRole[] MeteorTargets, float[] FirstTowerBearings, float[] FirstTowerRadii, bool[] BroadSwingRightFirst)
    : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP3NidhoggAi reads; Lines and Arrows are indexed by PartyRole. The steps read off
// where the dives' towers land follow in LivePlanUpdateMessage.
public sealed record DsrP3NidhoggAiReplayStateMessage(
    int[] Lines, DiveArrow[] Arrows, bool[] LashFirst, int[] TowerSoakers) : MpMessage, IScenarioReplayStateMessage;

// DsrP4EyesAi reads no roll: who holds which tether and who was dived, it reads off the fight.
public sealed record DsrP4EyesAiReplayStateMessage : MpMessage, IScenarioReplayStateMessage;

// The whole DsrP4RewindState roll; Haurchefant himself is read off the fight.
public sealed record DsrP4RewindAiReplayStateMessage(PartyRole LimitBreakTank) : MpMessage, IScenarioReplayStateMessage;

// The whole DsrP5WrathState roll.
public sealed record DsrP5WrathAiReplayStateMessage(
    float DragonBearing, bool MageOnDragonSide, PartyRole[] Tethered, PartyRole Defamation, PartyRole Divebomb,
    PartyRole[] Lightning, PartyRole LiquidHeaven, PartyRole Eruptions) : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP5DeathAi reads; CongaSlots is indexed by PartyRole, -1 for the strat's own spot.
public sealed record DsrP5DeathAiReplayStateMessage(
    float WarriorBearing, PartyRole[] Dooms, float ThordanBearing, float EyeBearing, int[] CongaSlots) : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP6DoubleDragonsAi reads, for both halves of the phase.
public sealed record DsrP6DoubleDragonsAiReplayStateMessage(
    PartyRole[] NidhoggTethers, BreathGlow Glow, PartyRole VowTarget, bool WingsNorth, bool PlumesNear, bool NidhoggDivesEast,
    PartyRole[] Spreads, PartyRole[] Stacks, int HraesvelgrLane, int SecondSetCornerX, int SecondSetCornerZ, bool HotWing,
    PartyRole[] SecondNidhoggTethers, BreathGlow SecondGlow, bool SecondWingsNorth, bool SecondPlumesNear, bool SecondHotWing,
    bool NidhoggCauterizesWest, KrAkhMornRoute AkhMornRoute, KrSecondWyrmsbreath SecondWyrmsbreath) : MpMessage, IScenarioReplayStateMessage;

// The subset DsrP7DragonKingAi reads. Every spot turns with the way he faces as an Edge cast begins,
// which follows; the steps right after a cast follow in LivePlanUpdateMessage.
public sealed record DsrP7DragonKingAiReplayStateMessage(
    AscalonElement[] Elements, int[][] GigaflareOrder, PartyRole FirstInvulnTank) : MpMessage, IScenarioReplayStateMessage;

public sealed record DsrP7DragonKingFacingUpdateMessage(float Facing) : MpMessage, IScenarioMidRunUpdateMessage;

// InFirst is TopP6WaveCannon2Ai's entire read set.
public sealed record TopP6WaveCannon2AiReplayStateMessage(bool InFirst) : MpMessage, IScenarioReplayStateMessage;

// The opener rolls nothing: only starts the peer's bot.
public sealed record TopP2OpenerAiReplayStateMessage : MpMessage, IScenarioReplayStateMessage;

// What TopP2LimitlessSynergyAi reads; Beyond Defense's target is picked as it lands and follows in
// TopP2LimitlessSynergyBeyondDefenseUpdateMessage.
public sealed record TopP2LimitlessSynergyAiReplayStateMessage(BladeCorner Blades, int ArrowClock, int ShieldClock) : MpMessage, IScenarioReplayStateMessage;

public sealed record TopP2LimitlessSynergyBeyondDefenseUpdateMessage(PartyRole BeyondDefenseTarget) : MpMessage, IScenarioMidRunUpdateMessage;

// The whole state surface. GlitchType holds a Predicate (not JSON-friendly); it and
// OmegaAttack travel as a bool naming the static instance.
public sealed record TopP2PartySynergyAiReplayStateMessage(
    PartyRole[] Order, PartyRole[] Stacks, float NewNorthARadians, float NewNorthBRadians,
    float AttackDirRadians, bool GlitchIsFar, bool AttackMIsSword, bool AttackFIsStaff) : MpMessage, IScenarioReplayStateMessage;

// The subset TopP5SigmaAi reads; GlitchType/OmegaAttack/Rotation travel as bools naming the
// static instance (see TopP5SigmaState.FromNetworkReplay).
public sealed record TopP5SigmaAiReplayStateMessage(
    PartyRole[] Order, PartyRole[] DynamisTargets, PartyRole[] HelloWorldTargets, PartyRole[] HandBait,
    PartyRole[] HelloWorldJumpOrder,
    float NewNorthARadians, float NewNorthBRadians, bool TowerNorthFlipped, bool GlitchIsFar,
    bool SpinnerIsClockwise, bool OmegaFIsStaff, int FirstMissing, int SecondMissing) : MpMessage, IScenarioReplayStateMessage;

// The subset TopP5OmegaAi reads. MonitorSide travels as a bool; MonitorTargets is the host's
// already-resolved pick.
public sealed record TopP5OmegaAiReplayStateMessage(
    PartyRole[] HelloWorldTargets, PartyRole[] DoubleDynamicTargets, PartyRole[] MonitorTargets,
    PartyRole[] HelloWorld1JumpOrder, float[] AttackDirectionsRadians,
    OmegaAttack[] OmegaAttacks, float BettleSpawnDirectionRadians, bool FirstWaveCannonFront,
    bool MonitorIsLeft, bool DistantWorldNorth = false) : MpMessage, IScenarioReplayStateMessage;

// Resolved live at t=46s (a status-stack read + shuffle), so it follows the replay state.
public sealed record TopP5OmegaHelloWorld2UpdateMessage(PartyRole[] Roles) : MpMessage, IScenarioMidRunUpdateMessage;

// The subset TopP5DeltaAi reads; Side/NorthSouth/ArmRotation travel as bools. BeyondDefenseTarget is
// resolved at t=35.7s and follows in TopP5DeltaBeyondDefenseUpdateMessage.
public sealed record TopP5DeltaAiReplayStateMessage(
    PartyRole[] TetherOrder, uint[] FistColors, int PlayerMonitorIndex, bool PlayerMonitorSideIsLeft,
    bool OmegaMonitorSideIsLeft, bool EyeSpawnIsNorth, bool SwivelCannonSideIsLeft, bool[] ArmRotatesClockwise,
    PartyRole FarWorldRole, PartyRole NearWorldRole, int FarWorldTetherIndex,
    bool BeyondDefenseTowardFinalOmega = false) : MpMessage, IScenarioReplayStateMessage;

public sealed record TopP5DeltaBeyondDefenseUpdateMessage(PartyRole BeyondDefenseTarget) : MpMessage, IScenarioMidRunUpdateMessage;

// The four boss placements plus the three positions the Ai's live tie-break RNG resolved on
// the host, so a replayed Ai can't land on a different-but-valid safe spot.
public sealed record UltimatePredationAiReplayStateMessage(
    float GarudaX, float GarudaY, float GarudaZ, float GarudaRotation,
    float TitanX, float TitanY, float TitanZ, float TitanRotation,
    float IfritX, float IfritY, float IfritZ, float IfritRotation,
    float UltimaX, float UltimaY, float UltimaZ, float UltimaRotation,
    float SafeCardinalX, float SafeCardinalY, float SafeCardinalZ, float SafeCardinalRotation,
    float SafeFirstSetX, float SafeFirstSetY, float SafeFirstSetZ, float SafeFirstSetRotation,
    float SafeSecondSetX, float SafeSecondSetY, float SafeSecondSetZ, float SafeSecondSetRotation) : MpMessage, IScenarioReplayStateMessage;

// The FRU messages below are new with FRU's multiplayer: a client from before it can't read them
// and drops them as malformed. It never takes part in such a run, its build being another.

// What FruP2UsurperOfFrostAi reads, each mechanic's rolls null when the practice leaves it out.
// Practice is the P2Practice the host plays. Lightsteeped stacks the strat reads off the party as
// this client shows them.
public sealed record FruP2UsurperOfFrostAiReplayStateMessage(
    int Practice, FruP2DiamondDustRolls? DiamondDust, FruP2MirrorMirrorRolls? MirrorMirror, FruP2LightRampantRolls? LightRampant, int[]? IceVeilFallOrder = null) : MpMessage, IScenarioReplayStateMessage;

public sealed record FruP2DiamondDustRolls(int FirstIcicle, bool SupportsMarked, bool Axe, int MirrorOctant, bool Stillness, int GazeOctant);

public sealed record FruP2MirrorMirrorRolls(int BlueOctant, int FirstRedOctant, PartyRole RayTarget, bool Pairs);

// The conga's eight slots, which orbs go first and Banish's kind.
public sealed record FruP2LightRampantRolls(PartyRole[] Slots, bool NorthOrbsFirst, bool Pairs, bool PreFormation = false);

// What FruP3OracleOfDarknessAi reads, each mechanic's rolls null when the practice leaves it out.
// Practice is the FruP3Practice the host plays.
public sealed record FruP3OracleOfDarknessAiReplayStateMessage(
    int Practice, FruP3UltimateRelativityRolls? UltimateRelativity, FruP3ApocalypseRolls? Apocalypse) : MpMessage, IScenarioReplayStateMessage;

// Debuffs is indexed by PartyRole.
public sealed record FruP3UltimateRelativityRolls(RelativityDebuff[] Debuffs, bool DpsIce, int North, int ClockwiseMask);

// WaterDurations is indexed by PartyRole.
public sealed record FruP3ApocalypseRolls(int[] WaterDurations, int Rotation, bool Clockwise);

// What FruP4UsurperAndOracleAi reads, each mechanic's rolls null when the practice leaves it out.
// Practice is the FruP4Practice the host plays.
public sealed record FruP4UsurperAndOracleAiReplayStateMessage(
    int Practice, FruP4DarklitDragonsongRolls? DarklitDragonsong, FruP4CrystallizeTimeRolls? CrystallizeTime,
    bool UsurperNorth = false) : MpMessage, IScenarioReplayStateMessage;

// With the Somber Dance bait the host's strat picked.
public sealed record FruP4DarklitDragonsongRolls(PartyRole[] LineupOrder, int TetherWaterIndex, int FreeWaterIndex, bool EastWing, PartyRole SomberTank,
    bool LightPartyAkhMorn = false);

// Debuffs is indexed by PartyRole. The heads' puddles follow as they drop
// (FruP4CrystallizeTimeDragonPuddlesUpdateMessage).
public sealed record FruP4CrystallizeTimeRolls(CrystallizeDebuff[] Debuffs, bool SlowNorthwest, CrystallizeCorner Corner, bool LightPartyAkhMorn = false);

public sealed record DragonPuddleState(PartyRole Catcher, float X, float Y, float Z);

// Every puddle still down, by the player whose catch dropped it.
public sealed record FruP4CrystallizeTimeDragonPuddlesUpdateMessage(List<DragonPuddleState> Puddles) : MpMessage, IScenarioMidRunUpdateMessage;

// What FruP5PandoraAi reads of the run: the practice, and each pass and mechanic it plays (null when left out).
public sealed record FruP5PandoraAiReplayStateMessage(
    int Practice, FruP5FulgentBladeRolls?[] FulgentBlades, FruP5ParadiseRegainedRolls?[] ParadiseRegained, PartyRole? LimitBreakTank) : MpMessage, IScenarioReplayStateMessage;

// Where the pocket is.
public sealed record FruP5FulgentBladeRolls(int PositionIndex, int RotationIndex, bool Mirrored);

public sealed record FruP5ParadiseRegainedRolls(int Rotation, bool DarkFirst);

// For FRU's parts whose strats read no roll: only starts the peer's bot.
public sealed record FruNoRollsAiReplayStateMessage : MpMessage, IScenarioReplayStateMessage;

// What FruP1FatebreakerAi reads, each mechanic's rolls null when the practice leaves it out.
public sealed record FruP1FatebreakerAiReplayStateMessage(
    int Practice, FruP1UtopianSkyRolls? UtopianSky, FruP1TurnOfTheHeavensRolls? TurnOfTheHeavens, FruP1FallOfFaithRolls? FallOfFaith) : MpMessage, IScenarioReplayStateMessage;

// ActiveImages are octants, one per unsafe axis.
public sealed record FruP1UtopianSkyRolls(bool CyclonicFire, bool UtopianFire, int SafeAxis, int[] ActiveImages);

public sealed record FruP1TurnOfTheHeavensRolls(bool CyclonicFire, bool HeavensFire, bool FlameWest, PartyRole[] Tethered);

// Per tether its holder and element, the towers north to south.
public sealed record FruP1FallOfFaithRolls(PartyRole[] Tethered, bool[] FaithFire, bool TowersWest, bool TowersFire, int[] TowerSoakers);

// The subset M12sIdyllicDreamAi reads. CloneDirections is indexed by PartyRole; TowerKinds go west
// before east, inner before outer, north before south.
public sealed record M12sIdyllicDreamAiReplayStateMessage(
    int[] CloneDirections, bool CardinalClonesFirst, bool CardinalBossClonesDefa, bool EastWestConesNorth, bool TearTakesEastWestClone,
    int KickPlatform, bool SpreadOnSupports, TowerKind[] TowerKinds) : MpMessage, IScenarioReplayStateMessage;

// Peer -> host: an enemy debuff (Reprisal) applied locally; the peer's enemy doppels
// are cosmetic, so this is how the host's enemy gets the debuff. Enemies by host entity id.
public sealed record PeerAppliedEnemyStatusMessage(Guid PeerId, List<uint> Enemies, ushort StatusId, float Duration, ushort Param = 0) : MpMessage, IPeerMessage;

// Party counterpart, the peer's own role included: a peer's presses land only on its own
// client, and the host decides who lives from the statuses on its own copies.
public sealed record PeerAppliedRoleStatusMessage(Guid PeerId, List<PartyRole> Roles, ushort StatusId, float Duration, ushort Param = 0) : MpMessage, IPeerMessage;

// Peer -> host: a step of this player's own action (IUserActions.Acted), which the host shows on
// the peer's seat for the rest of the party. Target names an actor as a GamePacket does. ByBot:
// the debug bot's press (IUserActions.BotActed), which nobody is shown. Ground*: where a limit break
// aimed at the ground went, scenario-local.
public sealed record ActedMessage(Guid PeerId, PlayerActionStep Step, ActionType ActionType, uint ActionId, uint Target, float CastSeconds, bool ByBot = false,
    float? GroundX = null, float? GroundZ = null) : MpMessage, IPeerMessage;


// The whole state surface; tower sets travel flattened, two cardinals per set.
public sealed record TopP1ProgramLoopAiReplayStateMessage(
    PartyRole[] InLine, int[] TowerCardinals, int[] TowerShifts, PartyRole[] FirstTetherHolders) : MpMessage, IScenarioReplayStateMessage;

// The subset the Pantokrator strats read; the first Flame Thrower travels as its count of steps.
public sealed record TopP1PantokratorAiReplayStateMessage(PartyRole[] InLine, int FirstFlameThrowerStep, bool Clockwise) : MpMessage, IScenarioReplayStateMessage;

// The whole state surface; each CleaveSide travels as a bool naming the static instance.
public sealed record TopP3MonitorsAiReplayStateMessage(bool BossIsLeft, PartyRole[] Monitors, bool[] MonitorsAreLeft, int BotSeed) : MpMessage, IScenarioReplayStateMessage;

// The subset TopP3IntermissionAi reads: the debuff order (four spreads, two stacks, two without)
// and where the first arm units appear.
public sealed record TopP3IntermissionAiReplayStateMessage(PartyRole[] Debuffs, bool FirstHandsNorth, int BotSeed) : MpMessage, IScenarioReplayStateMessage;

// The whole state surface; tower layouts travel as parallel arrays, one entry per patch.
public sealed record TopP3HelloWorldAiReplayStateMessage(
    PartyRole[] Pairs, bool DefamationIsRed, bool[] Intercardinal, int[] RedStart, int BotSeed) : MpMessage, IScenarioReplayStateMessage;

// The whole state surface; the three Wave Cannons' stack targets travel flattened, two per set.
public sealed record TopP4BlueScreenAiReplayStateMessage(PartyRole[] StackTargets) : MpMessage, IScenarioReplayStateMessage;

// The same six once a target died before its marker and someone else took the stack.
public sealed record TopP4BlueScreenStacksUpdateMessage(PartyRole[] StackTargets) : MpMessage, IScenarioMidRunUpdateMessage;

// The subset TopP6AlphaOmegaAi reads; each exaflare sweep travels as its start octant and turn.
public sealed record TopP6AlphaOmegaAiReplayStateMessage(
    bool[] ArrowsInFirst, int[] ExaflareStarts, int[] ExaflareTurns, PartyRole[] WildChargeTargets,
    PartyRole[] FlareTargets, PartyRole StackTarget, PartyRole LeftDiveTank, PartyRole MeteorMiddleHealer,
    PartyRole FirstWaveCannonInvuln, AsuMech.Scenarios.Top.P6AlphaOmega.P6Practice Practice, int BotSeed)
    : MpMessage, IScenarioReplayStateMessage;

