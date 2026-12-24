using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;
var root=args.Length==1?args[0]:Directory.GetCurrentDirectory();
int checks=0;
void Check(bool value,string reason){checks++;if(!value)throw new Exception(reason);}
var all=new List<Rule>();
var old=new List<Rule>();
foreach(var f in Directory.GetFiles(Path.Combine(root,"modules"),"*.json"))
{
 Check(ModuleLibrary.TryImport(File.ReadAllText(f),out var m)&&m!=null&&ModuleLibrary.Valid(m),"module "+f);
 Check(ModuleLibrary.TryImport(ModuleLibrary.Export(m!),out var r)&&r!.Rules.SequenceEqual(m!.Rules),"roundtrip");
 Check(m!.Rules.All(x=>!x.Enabled && x.Duration==0 && x.Delay==0),"disabled no persistence");
 all.AddRange(m.Rules);
 var oldfile=Path.Combine(root,"legacy-v1/modules",Path.GetFileName(f));
 Check(ModuleLibrary.TryImport(File.ReadAllText(oldfile),out var legacy),"old import");old.AddRange(legacy!.Rules);
 Console.WriteLine(Path.GetFileName(f)+": "+m.Rules.Length);
}
Check(all.Count==47 && all.Select(x=>(x.Territory,x.Action)).Distinct().Count()==47&&all.Select(x=>x.Territory).Distinct().Count()==7,"unique IDs");
Check(old.Count==15&&old.All(all.Contains),"previous rules unchanged");
using var e=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"extension-evidence.json")));
var evidence=e.RootElement.GetProperty("rules").EnumerateArray().ToDictionary(x=>(x.GetProperty("territory").GetUInt32(),x.GetProperty("action").GetUInt32()));
Check(evidence.Count==32,"32 distinct new native rules");
foreach(var rule in all.Where(x=>x.Anchor is Anchor.NativeSelfCast or Anchor.NativeObservedTarget))
{
 var ev=evidence[(rule.Territory,rule.Action)];var geometry=ev.GetProperty("geometry");
 Check(rule.Label.StartsWith(ev.GetProperty("phase").GetString()+"｜"),"phase grouping");
 Check(rule.Radius==geometry.GetProperty("radius").GetSingle()&&rule.Width==geometry.GetProperty("width").GetSingle()&&rule.Length==geometry.GetProperty("length").GetSingle()&&rule.Angle==geometry.GetProperty("angle").GetSingle(),"literal geometry");
 float total=ev.GetProperty("game").GetProperty("Cast100ms").GetInt32()/10f;
 var target=rule.Anchor==Anchor.NativeObservedTarget?20ul:10ul;
 var c=new Cast(rule.Territory,rule.Action,10,true,true,true,new(100,1,100),1.5f,.05f,total,new(120,1,130));
 NativeCastSample Sample(Cast x)=>new(x,1,target,x.Total,true,true,1,x.Action,target,x.Current,x.Total,0,target,target==20);
 var tracker=new NativeCastTracker();tracker.BeginFrame(true,rule.Territory,1);
 var p=tracker.Observe(Sample(c));tracker.EndFrame();Check(p!=null,"native proof onset "+rule.Action);
 var proved=c with{NativeGeometry=p};
 var enabled=rule with{Enabled=true};
 var frame=new RuleFrames();
 IReadOnlyList<StyledSegment> Draw(Rule r,Cast x,double now)=>frame.Draw(true,r.Territory,[r],[x],default,0,now);
 int count=rule.Shape switch{Shape.Circle=>64,Shape.Rectangle=>4,Shape.Cone=>Math.Max(2,(int)Math.Ceiling(64*rule.Angle/360))+2,_=>0};
 Check(Draw(rule,proved,1).Count==0,"disabled");
 Check(Draw(enabled,c,2).Count==0,"reject no proof");
 var visible=Draw(enabled,proved,3);
 Check(visible.Count==count,"shape segments");
 var vertices=visible.SelectMany(x=>new[]{x.Segment.A,x.Segment.B}).ToArray();
 if(rule.Shape==Shape.Rectangle){Check(Math.Abs(vertices.Max(x=>x.X)-vertices.Min(x=>x.X)-rule.Width)<.001f&&Math.Abs(vertices.Max(x=>x.Z)-100-rule.Length)<.001f,"native north rectangle dimensions");}
 else if(rule.Shape==Shape.Cone){Check(Math.Abs(vertices.Max(x=>Vector2.Distance(new(x.X,x.Z),new(100,100)))-rule.Radius)<.001f,"native cone radius");}
 else{Check(vertices.All(x=>Math.Abs(Vector2.Distance(new(x.X,x.Z),new(120,130))-rule.Radius)<.001f),"target circle center");}
 Check(Draw(enabled,proved with{Action=rule.Action+100000},4).Count==0,"wrong AID/phase identity");
 Check(Draw(enabled,proved with{Territory=rule.Territory+1},5).Count==0,"wrong duty");
 Check(Draw(enabled,proved with{Casting=false},6).Count==0,"interrupted");
 Check(Draw(enabled,proved with{Current=total},7).Count==0,"finished");
 Check(frame.Draw(true,rule.Territory,[enabled],[],default,0,8).Count==0,"no linger");
 tracker.Reset();tracker.BeginFrame(true,rule.Territory,1);
 Check(tracker.Observe(Sample(c) with{CasterAlive=false})==null,"dead");
 tracker.Reset();tracker.BeginFrame(true,rule.Territory,1);
 Check(tracker.Observe(Sample(c) with{NativeAction=rule.Action+1})==null,"native mismatch");
 tracker.Reset();tracker.BeginFrame(true,rule.Territory,1);
 Check(tracker.Observe(Sample(c with{Current=total/2}))==null,"midcast not guessed");
 Check(DrawEngine.Frame(true,rule.Territory,[enabled],[c]).Count==0,"old frame no bypass");
 Check(frame.Draw(true,rule.Territory,all.Select(x=>x with{Enabled=x==rule}),[proved],default,0,9).Count==count,"individual rule only");
}
Console.WriteLine($"PASS {checks} assertions, 47 combined/32 native extensions, actual DrawCore");
