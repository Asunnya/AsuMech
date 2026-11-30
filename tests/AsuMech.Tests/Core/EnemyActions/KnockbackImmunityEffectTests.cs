using System.Numerics;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.M11s;
using static AsuMech.Core.EnemyActions.EnemyActionEffects;

namespace AsuMech.Tests;

// A knockback that knockback immunity can stop says so; every other one pushes through it.
public class KnockbackImmunityEffectTests
{
    [TestCase(KnockbackImmunity.ArmsLength)]
    [TestCase(KnockbackImmunity.Surecast)]
    [TestCase(KnockbackImmunity.InnerStrength)]
    public void ImmunityStopsOnlyAKnockbackThatHonoursIt(ushort status)
    {
        var (world, caster) = World();
        var target = Spawn(world, new Vector3(0f, 0f, 5f), 0f);
        target.AddStatus(status, 6f);
        Assert.Multiple(() =>
        {
            Assert.That(Pushed(world, caster, target, Push(5f, 10f, ignoresKbi: false)), Is.False);
            Assert.That(Pushed(world, caster, target, Push(5f, 10f)), Is.True);
        });
    }

    [Test]
    public void AKnockbackThatHonoursImmunityPushesWhoeverLacksIt()
    {
        var (world, caster) = World();
        var target = Spawn(world, new Vector3(0f, 0f, 5f), 0f);
        Assert.That(Pushed(world, caster, target, Push(5f, 10f, ignoresKbi: false)), Is.True);
    }

    [Test]
    public void OnNotFacingCasterSparesWhoeverLooksAtIt()
    {
        var (world, caster) = World();
        var looking = Spawn(world, new Vector3(0f, 0f, 5f), MathF.PI);
        var away = Spawn(world, new Vector3(0f, 0f, -5f), MathF.PI);
        Assert.Multiple(() =>
        {
            Assert.That(Pushed(world, caster, looking, OnNotFacingCaster(Push(5f, 10f))), Is.False);
            Assert.That(Pushed(world, caster, away, OnNotFacingCaster(Push(5f, 10f))), Is.True);
        });
    }

    private static bool Pushed(SimWorld world, SimEnemy caster, SimCharacter target, IEnemyActionEffect effect)
    {
        var action = new EnemyAction(M11sConstants.ActionId.Impact) { Effects = [effect] };
        var ctx = new EnemyActionContext(action, caster, null, new Placement(caster.Position, 0f), world.Party, 0f, world.Events);
        effect.Apply(ctx, [target]);
        return ctx.Outcomes.Any(o => ReferenceEquals(o.Target, target) && o.Push is not null);
    }

    private static (SimWorld World, SimEnemy Caster) World()
    {
        FakeGame.Install();
        var world = new SimWorld(new EventScheduler());
        world.Tick(0.016f);
        return (world, Spawn(world, Vector3.Zero, 0f));
    }

    private static SimEnemy Spawn(SimWorld world, Vector3 at, float rotation)
        => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: M11sConstants.BNpcBaseId.Helper, Level: 1, Placement: new Placement(at, rotation)))!;
}
