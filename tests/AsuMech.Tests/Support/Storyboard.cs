using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Party;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;

namespace AsuMech.Tests;

// A headless run drawn from above as one HTML page: the party, the enemies, tethers and the arena
// every tenth of a second, each area as it resolves with who it caught, and the deaths. A panel per
// resolve lays the run out like a storyboard.
internal static class Storyboard
{
    private const float SampleEvery = 0.1f;
    private const float ArenaEvery = 1f;
    private const int ArenaReach = 40;

    private sealed record Frame(float T, List<object[]> Party, List<object[]> Enemies, List<float[]> Tethers, int Arena);
    private sealed record Area(float T, string Name, uint Id, string Kind, float X, float Z, float Rot, float A, float B, float C, List<string> Hit);

    public static string Render(Type scenarioType, int strat, int seed, PartyRole role)
    {
        new DalamudServices().InstallNullServices();
        var frames = new List<Frame>();
        var areas = new List<Area>();
        var arenas = new List<string>();
        var nextSample = 0f;
        var nextArena = 0f;
        ScenarioProbe? probe = null;

        void OnQuery(AoeQuery q)
        {
            if (probe is null || Outline(q) is not { } shape) return;
            var hit = PerRole.All.Where(r => probe.Member(r) is { } m && m.IsAlive() && q.SignedDistance(m.Position) is < 0f).Select(r => r.ToString()).ToList();
            areas.Add(shape with { T = probe.Time + ScenarioRun.FrameSeconds, Hit = hit });
        }

        AoeQuery.Evaluated += OnQuery;
        ScenarioRun run;
        try
        {
            run = ScenarioRun.Execute(scenarioType, strat, seed, new ScenarioRunOptions
            {
                PlayerRole = role, WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    probe = p;
                    if (p.Time >= nextArena)
                    {
                        nextArena = p.Time + ArenaEvery;
                        var grid = ArenaGrid(p.World);
                        if (arenas.Count == 0 || arenas[^1] != grid) arenas.Add(grid);
                    }
                    if (p.Time < nextSample) return;
                    nextSample = p.Time + SampleEvery;
                    frames.Add(Sample(p, arenas.Count - 1));
                },
            });
        }
        finally { AoeQuery.Evaluated -= OnQuery; }

        var scenario = ScenarioCatalog.Create().Scenarios.First(s => s.GetType() == scenarioType);
        var data = new
        {
            title = scenario.GetType().Name,
            strat = scenario.AiStrats.Count > strat ? scenario.AiStrats[strat].Name : "",
            seed, role = role.ToString(), reach = ArenaReach,
            result = run.Failure ?? (run.Passed ? "cleared" : "failed"),
            arenas,
            frames = frames.Select(f => new { t = R(f.T), p = f.Party, e = f.Enemies, l = f.Tethers, a = f.Arena }),
            areas = areas.Select(a => new { t = R(a.T), name = a.Name, id = a.Id, kind = a.Kind, x = R(a.X), z = R(a.Z), rot = R(a.Rot), a = R(a.A), b = R(a.B), c = R(a.C), hit = a.Hit }),
            deaths = run.Deaths.Select(d => new { t = R(d.Time), role = d.Role.ToString(), cause = d.Cause }),
        };
        return Page.Replace("/*DATA*/null", JsonSerializer.Serialize(data));
    }

    private static float R(float v) => MathF.Round(v, 2);

    private static Frame Sample(ScenarioProbe p, int arena)
    {
        var world = p.World;
        var party = new List<object[]>();
        foreach (var role in PerRole.All)
            if (p.Member(role) is { } m)
                party.Add([role.ToString(), R(m.Position.X), R(m.Position.Z), R(m.Rotation), m.IsAlive() ? 1 : 0]);
        var enemies = new List<object[]>();
        foreach (var e in world.Children.OfType<SimEnemy>().Where(e => e.IsActive && e.SpawnConfig.Visibility == SpawnVisibility.Visible))
            enemies.Add([e.DisplayName, R(e.Position.X), R(e.Position.Z), R(e.Rotation), R(e.HitboxRadius),
                e.IsCasting ? Natives.Data.ActionName(e.CastActionId) : "", e.IsCasting ? R(e.CastProgress) : 0f]);
        var tethers = world.Children.OfType<SimTether>().Where(t => t is { IsActive: true, A: not null, B: not null })
            .Select(t => new[] { R(t.A!.Position.X), R(t.A.Position.Z), R(t.B!.Position.X), R(t.B.Position.Z) }).ToList();
        return new Frame(p.Time, party, enemies, tethers, arena);
    }

    // One character per yalm, row by row from the north-west: '1' inside the arena.
    private static string ArenaGrid(SimWorld world)
    {
        var text = new StringBuilder();
        for (var z = -ArenaReach; z < ArenaReach; z++)
            for (var x = -ArenaReach; x < ArenaReach; x++)
                text.Append(world.IsOutsideArena(new Vector3(x + 0.5f, 0f, z + 0.5f)) ? '0' : '1');
        return text.ToString();
    }

    // The area as the sim checks it: rotation 0 faces south (+Z), forward is (sin, cos).
    private static Area? Outline(AoeQuery q)
    {
        if (Natives.Data.Action(q.ActionId) is not { } action) return null;
        var castType = q.CastTypeOverride ?? action.CastType;
        var halfWidth = action.XAxisModifier > 0 ? action.XAxisModifier * 0.5f : action.EffectRange;
        var range = action.EffectRange + (castType.AddsCasterHitbox() ? q.CasterHitboxRadius : 0f);
        var (x, z, rot) = (q.Source.Position.X, q.Source.Position.Z, q.Source.Rotation + q.OmenRotate);
        var name = Natives.Data.ActionName(q.ActionId);
        return castType switch
        {
            CastType.Circle or CastType.Circle2 or CastType.Custom => new(0, name, q.ActionId, "circle", x, z, rot, range, 0, 0, []),
            CastType.Cone or CastType.Cone2 => new(0, name, q.ActionId, "cone", x, z, rot, range, q.Size ?? MathF.PI / 6f, 0, []),
            CastType.Charge => new(0, name, q.ActionId, "rect", x, z, rot, q.Size ?? 100f, halfWidth, 0, []),
            CastType.Rectangle or CastType.Rectangle2 => new(0, name, q.ActionId, "rect", x, z, rot, range, halfWidth, 0, []),
            CastType.Donut => new(0, name, q.ActionId, "donut", x, z, rot, range, q.Size ?? 0f, 0, []),
            CastType.Cross => new(0, name, q.ActionId, "cross", x, z, rot, range, halfWidth, 0, []),
            _ => null,
        };
    }

    private const string Page = """
<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Scenario storyboard</title>
<style>
:root{--bg:#f6f5f2;--fg:#1d1d1f;--muted:#6b6b70;--line:#d9d7d2;--arena:#fff;--out:#ecebe7;--area:rgba(214,64,52,.28);--areaEdge:#c23b30;--hit:#c23b30;--enemy:#6b4fbb;--tether:#d08a00;--panel:#fff}
@media (prefers-color-scheme:dark){:root{--bg:#141416;--fg:#ececee;--muted:#9a9aa2;--line:#2e2e33;--arena:#1f1f23;--out:#17171a;--area:rgba(255,99,85,.30);--areaEdge:#ff6a5c;--hit:#ff6a5c;--enemy:#a98bff;--tether:#f2b440;--panel:#1b1b1e}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--fg);font:14px/1.4 system-ui,sans-serif}
header{padding:16px}h1{font-size:18px;margin:0 0 4px}.meta{color:var(--muted)}
main{display:grid;grid-template-columns:minmax(0,1fr) 300px;gap:16px;padding:0 16px 16px}
@media (max-width:820px){main{grid-template-columns:1fr}}
.stage{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:8px}
svg{width:100%;height:auto;display:block}
.controls{display:flex;gap:8px;align-items:center;margin-top:8px;flex-wrap:wrap}
input[type=range]{flex:1;min-width:160px}button,select{font:inherit;padding:4px 10px;border-radius:6px;border:1px solid var(--line);background:var(--panel);color:var(--fg)}
.side{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:8px 12px;max-height:80vh;overflow:auto}
.side h2,.board h2{font-size:14px;margin:8px 0}.ev{padding:4px 0;border-bottom:1px solid var(--line);cursor:pointer}.ev .t{color:var(--muted);font-variant-numeric:tabular-nums;margin-right:6px}.death{color:var(--hit)}
.board{padding:0 16px 24px}.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(220px,1fr));gap:12px}
.card{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:6px;cursor:pointer}.card p{margin:4px 2px;font-size:12px}
</style></head><body>
<header><h1 id="title"></h1><div class="meta" id="meta"></div></header>
<main><div class="stage"><svg id="view"></svg>
<div class="controls"><button id="play">Play</button><select id="speed"><option value="0.5">0.5×</option><option value="1" selected>1×</option><option value="2">2×</option><option value="4">4×</option></select>
<input id="time" type="range" min="0" step="0.1"><span id="clock"></span></div></div>
<aside class="side"><h2>Areas and deaths</h2><div id="events"></div></aside></main>
<section class="board"><h2>Storyboard — one panel per resolve</h2><div class="grid" id="grid"></div></section>
<script>
const D=/*DATA*/null;
const NS="http://www.w3.org/2000/svg",css=n=>getComputedStyle(document.documentElement).getPropertyValue(n).trim();
const short={MainTank:"MT",OffTank:"OT",RegenHealer:"H1",ShieldHealer:"H2",MeleeDpsA:"M1",MeleeDpsB:"M2",PhysRangedDps:"R1",CasterDps:"R2"};
const roleColor=r=>r.endsWith("Tank")?"#3a78d8":r.endsWith("Healer")?"#2f9e57":"#d0453a";
document.getElementById("title").textContent=D.title;
document.getElementById("meta").textContent=`${D.strat} · seed ${D.seed} · player seat ${D.role} · ${D.result}`;
const el=(n,a,p)=>{const e=document.createElementNS(NS,n);for(const k in a)e.setAttribute(k,a[k]);p&&p.appendChild(e);return e};
const fwd=(r,d)=>[Math.sin(r)*d,Math.cos(r)*d];
function areaPath(a){const{x,z,rot}=a;
 if(a.kind==="circle")return `M${x-a.a},${z}a${a.a},${a.a} 0 1,0 ${2*a.a},0a${a.a},${a.a} 0 1,0 ${-2*a.a},0`;
 if(a.kind==="donut")return areaPath({...a,kind:"circle"})+`M${x-a.b},${z}a${a.b},${a.b} 0 1,1 ${2*a.b},0a${a.b},${a.b} 0 1,1 ${-2*a.b},0`;
 if(a.kind==="cone"){if(a.b>=Math.PI-1e-3)return areaPath({...a,kind:"circle"});const[l1,l2]=fwd(rot-a.b,a.a),[r1,r2]=fwd(rot+a.b,a.a);return `M${x},${z}L${x+l1},${z+l2}A${a.a},${a.a} 0 ${a.b>Math.PI/2?1:0},0 ${x+r1},${z+r2}Z`}
 const box=(len,hw,back)=>{const[f1,f2]=fwd(rot,1),s1=f2,s2=-f1;const p=[[back,-hw],[len,-hw],[len,hw],[back,hw]].map(([u,v])=>[x+f1*u+s1*v,z+f2*u+s2*v]);return "M"+p.map(q=>q.join(",")).join("L")+"Z"};
 if(a.kind==="rect")return box(a.a,a.b,0);
 if(a.kind==="cross")return box(a.a,a.b,-a.a)+areaPath({...a,rot:rot+Math.PI/2,kind:"rect2"});
 if(a.kind==="rect2"){const[f1,f2]=fwd(rot,1),s1=f2,s2=-f1;const p=[[-a.a,-a.b],[a.a,-a.b],[a.a,a.b],[-a.a,a.b]].map(([u,v])=>[x+f1*u+s1*v,z+f2*u+s2*v]);return "M"+p.map(q=>q.join(",")).join("L")+"Z"}
 return ""}
const arenaPaths=D.arenas.map(g=>{let d="",n=2*D.reach;for(let z=0;z<n;z++){let x=0;while(x<n){if(g[z*n+x]==="1"){let s=x;while(x<n&&g[z*n+x]==="1")x++;d+=`M${s-D.reach},${z-D.reach}h${x-s}v1h${s-x}z`}else x++}}return d});
const box=(()=>{let x0=1e9,z0=1e9,x1=-1e9,z1=-1e9,n=2*D.reach;for(const g of D.arenas)for(let i=0;i<g.length;i++)if(g[i]==="1"){const x=i%n-D.reach,z=Math.floor(i/n)-D.reach;x0=Math.min(x0,x);x1=Math.max(x1,x+1);z0=Math.min(z0,z);z1=Math.max(z1,z+1)}
 if(x0>x1){x0=-25;x1=25;z0=-25;z1=25}const c=[(x0+x1)/2,(z0+z1)/2],h=Math.max(x1-x0,z1-z0)/2+4;return {x:c[0]-h,y:c[1]-h,s:2*h}})();
const VB=`${box.x} ${box.y} ${box.s} ${box.s}`,K=box.s/80;
function frameAt(t){let lo=0,hi=D.frames.length-1;while(lo<hi){const m=(lo+hi+1)>>1;if(D.frames[m].t<=t)lo=m;else hi=m-1}return D.frames[lo]}
function draw(svg,t,window){svg.innerHTML="";const f=frameAt(t);if(!f)return;
 el("rect",{x:box.x,y:box.y,width:box.s,height:box.s,fill:css("--out")},svg);
 if(f.a>=0)el("path",{d:arenaPaths[f.a],fill:css("--arena")},svg);
 for(const a of D.areas)if(a.t<=t&&a.t>t-window)el("path",{d:areaPath(a),fill:css("--area"),stroke:css("--areaEdge"),"stroke-width":.15,"fill-rule":"evenodd"},svg);
 for(const l of f.l)el("line",{x1:l[0],y1:l[1],x2:l[2],y2:l[3],stroke:css("--tether"),"stroke-width":.3},svg);
 for(const e of f.e){const g=el("g",{},svg);el("circle",{cx:e[1],cy:e[2],r:Math.max(e[4],.8),fill:"none",stroke:css("--enemy"),"stroke-width":.3},g);const[a1,a2]=fwd(e[3],Math.max(e[4],.8)+1);el("line",{x1:e[1],y1:e[2],x2:e[1]+a1,y2:e[2]+a2,stroke:css("--enemy"),"stroke-width":.3},g);const tx=el("text",{x:e[1],y:e[2]-Math.max(e[4],.8)-.6,"font-size":1.4*K,"text-anchor":"middle",fill:css("--enemy")},g);tx.textContent=e[0]+(e[5]?` · ${e[5]} ${Math.round(e[6]*100)}%`:"")}
 for(const p of f.p){const g=el("g",{opacity:p[4]?1:.35},svg);const[a1,a2]=fwd(p[3],1.4*K);el("line",{x1:p[1],y1:p[2],x2:p[1]+a1,y2:p[2]+a2,stroke:roleColor(p[0]),"stroke-width":.3},g);el("circle",{cx:p[1],cy:p[2],r:.8*K,fill:roleColor(p[0]),stroke:p[0]===D.role?css("--fg"):"none","stroke-width":.25*K},g);const tx=el("text",{x:p[1],y:p[2]+.4*K,"font-size":1.1*K,"text-anchor":"middle",fill:"#fff","font-weight":700},g);tx.textContent=p[4]?short[p[0]]:"✕"}}
const view=document.getElementById("view");view.setAttribute("viewBox",VB);const slider=document.getElementById("time"),clock=document.getElementById("clock");
const end=D.frames.length?D.frames[D.frames.length-1].t:0;slider.max=end;
function show(t){slider.value=t;clock.textContent=`${(+t).toFixed(1)} s`;draw(view,+t,.8)}
let playing=false,last=0;document.getElementById("play").onclick=e=>{playing=!playing;e.target.textContent=playing?"Pause":"Play";last=performance.now();if(playing)requestAnimationFrame(tick)};
function tick(now){if(!playing)return;const sp=+document.getElementById("speed").value;let t=+slider.value+(now-last)/1000*sp;last=now;if(t>=end){t=end;playing=false;document.getElementById("play").textContent="Play"}show(t);requestAnimationFrame(tick)}
slider.oninput=()=>show(slider.value);
const merged=[];for(const a of D.areas){const m=merged.find(x=>x.t===a.t&&x.id===a.id);if(m){m.n++;m.hit=[...new Set([...m.hit,...a.hit])]}else merged.push({...a,n:1})}
const evs=[...merged.map(a=>({t:a.t,text:`${a.name} (${a.id})${a.n>1?" ×"+a.n:""}${a.hit.length?" — hit "+a.hit.map(r=>short[r]).join(", "):""}`})),...D.deaths.map(d=>({t:d.t,text:`${short[d.role]} died: ${d.cause}`,death:true}))].sort((a,b)=>a.t-b.t);
const list=document.getElementById("events");
for(const ev of evs){const div=document.createElement("div");div.className="ev"+(ev.death?" death":"");const t=document.createElement("span");t.className="t";t.textContent=ev.t.toFixed(2);div.append(t,document.createTextNode(ev.text));div.onclick=()=>show(ev.t);list.append(div)}
const grid=document.getElementById("grid");const groups=[];for(const a of D.areas){const g=groups[groups.length-1];if(g&&a.t-g.t<.1)g.items.push(a);else groups.push({t:a.t,items:[a]})}
for(const g of groups){const card=document.createElement("div");card.className="card";const svg=el("svg",{viewBox:VB});card.append(svg);draw(svg,g.t+.01,.12);const names=[...new Set(g.items.map(a=>a.name))].join(", ");const hit=[...new Set(g.items.flatMap(a=>a.hit))];const p=document.createElement("p");p.textContent=`${g.t.toFixed(2)} s · ${names}${hit.length?" · hit "+hit.map(r=>short[r]).join(" "):""}`;card.append(p);card.onclick=()=>{show(g.t);window.scrollTo({top:0,behavior:"smooth"})};grid.append(card)}
show(+(location.hash.slice(1)||0));
</script></body></html>
""";
}
