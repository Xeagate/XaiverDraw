using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;

var root = args.Length == 1 ? args[0] : Directory.GetCurrentDirectory();
var modules = Directory.GetFiles(Path.Combine(root, "modules"), "*.json");
var all = new List<Rule>();
int assertions = 0;
void Require(bool ok, string message)
{
    ++assertions;
    if (!ok) throw new InvalidOperationException(message);
}
Require(modules.Length == 7, "seven playable modules");
foreach (var file in modules)
{
    Require(ModuleLibrary.TryImport(File.ReadAllText(file), out var share), $"schema import: {file}");
    Require(share is not null && ModuleLibrary.Valid(share), $"validated module: {file}");
    var m = share!;
    Require(ModuleLibrary.TryImport(ModuleLibrary.Export(m), out var roundtrip) &&
        roundtrip!.Rules.SequenceEqual(m.Rules), "exact schema roundtrip");
    Require(m.Rules.All(r => !r.Enabled && r.Anchor == Anchor.Caster && r.Delay == 0 && r.Duration == 0 &&
        r.Shape is Shape.Circle or Shape.Ring), "disabled self-centered observed-cast rules");
    all.AddRange(m.Rules);
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(file)} {m.Rules.Length} valid rules");
}
Require(all.Count == 15 && all.Select(r => (r.Territory,r.Action)).Distinct().Count() == 15 &&
    all.Select(r => r.Territory).Distinct().Count() == 7, "15 unique duty/AID keys");
using var evidence = JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"provenance.json")));
var provenance = evidence.RootElement.GetProperty("rules").EnumerateArray().ToDictionary(
    e => (e.GetProperty("territory").GetUInt32(),e.GetProperty("action").GetUInt32()));
Require(provenance.Count == all.Count, "every rule has exact evidence");
foreach (var rule in all)
{
    var ev = provenance[(rule.Territory,rule.Action)];
    Require(ev.GetProperty("radius").GetSingle() == rule.Radius && ev.GetProperty("inner").GetSingle() == rule.Inner &&
        rule.Label.StartsWith(ev.GetProperty("phase").GetString() + "｜"), "geometry and phase match evidence");
    Require(ev.GetProperty("bmr").GetProperty("commit").GetString() == "eeefd107636588a7d0918438088d45a226c3495d", "source pin");
    var center = new Vector3(100,4,110);
    var castSeconds = ev.GetProperty("game").GetProperty("Cast100ms").GetInt32()/10f;
    var cast = new Cast(rule.Territory,rule.Action,1,true,true,true,center,1.1f,.5f,castSeconds);
    var frames = new RuleFrames();
    var count = rule.Shape == Shape.Circle ? 64 : 128;
    Require(frames.Draw(true,rule.Territory,[rule],[cast],Vector3.Zero,0,1).Count == 0, "default disabled");
    var enabled = rule with { Enabled = true };
    var visible = frames.Draw(true,rule.Territory,[enabled],[cast],Vector3.Zero,0,2);
    Require(visible.Count == count, "actual RuleFrames shape");
    Require(visible.All(s => s.Color == rule.Color), "color");
    static float Horizontal(Vector3 p,Vector3 c) => new Vector2(p.X-c.X,p.Z-c.Z).Length();
    bool MatchRadius(Vector3 p)
    {
        var radius = Horizontal(p,center);
        return Math.Abs(radius-rule.Radius) < .001f ||
            rule.Shape == Shape.Ring && Math.Abs(radius-rule.Inner)<.001f;
    }
    Require(visible.All(s => MatchRadius(s.Segment.A) && MatchRadius(s.Segment.B)), "actual circle/ring radius");
    if(rule.Shape == Shape.Ring)
        Require(visible.Count(s => Math.Abs(Horizontal(s.Segment.A,center)-rule.Inner)<.001f)==64, "inner ring exact");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { Action=rule.Action+100000 }],default,0,3).Count==0, "wrong action");
    Require(frames.Draw(true,rule.Territory+1,[enabled],[cast with { Territory=rule.Territory+1 }],default,0,4).Count==0, "wrong territory");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { Enemy=false }],default,0,5).Count==0, "friendly");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { NativeAction=false }],default,0,6).Count==0, "non-native");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { Current=cast.Total }],default,0,7).Count==0, "completed cast");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { Casting=false }],default,0,8).Count==0, "noncast");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast with { Center=new Vector3(float.NaN,0,0) }],default,0,9).Count==0, "invalid center");
    Require(frames.Draw(true,rule.Territory,[enabled],[cast],default,0,10).Count==count, "rearm read event");
    Require(frames.Draw(false,rule.Territory,[enabled],[cast],default,0,11).Count==0, "context inactive");
    Require(frames.Draw(true,rule.Territory,[enabled],[],default,0,12).Count==0, "no lingering cast/partial aftermath");
    Require(frames.Draw(true,rule.Territory,all.Select(r=>r with{Enabled=r==rule}),[cast],default,0,13).Count==count, "individual enable only");
}
Console.WriteLine($"PASS: {modules.Length} modules, {all.Count} observed cast rules, {assertions} checks using actual DrawEngine/ModuleLibrary/RuleFrames");
