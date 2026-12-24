using System.Numerics;
using XaiverDraw.Core;
int passed=0;
void Check(bool x,string name) { if(!x) throw new Exception(name); Console.WriteLine("PASS "+name);passed++; }
var r=new Rule(42,123,Shape.Circle);
var c=new Cast(42,123,1,true,true,true,Vector3.Zero,0,1,3);
Check(DrawEngine.Matches(r,c),"territory and action match");
foreach(var bad in new[]{ c with {Territory=43},c with {Action=124},c with{Enemy=false},c with{Casting=false},c with{NativeAction=false},c with{ObjectId=0},c with {Current=3},c with {Total=0},c with{Facing=float.NaN},c with{Center=new(float.PositiveInfinity,0,0)}})
    Check(!DrawEngine.Matches(r,bad),"reject "+bad);
Check(!DrawEngine.Matches(r with{Enabled=false},c),"disabled rule");
Check(DrawEngine.Geometry(r,Vector3.Zero,0).Count==64,"circle closed");
Check(DrawEngine.Geometry(r,Vector3.Zero,0).All(l=>Math.Abs(new Vector2(l.A.X,l.A.Z).Length()-10)<.001),"circle radius");
Check(DrawEngine.Geometry(r with {Shape=Shape.Ring},Vector3.Zero,0).Count==128,"ring has inner and outer boundaries");
Check(DrawEngine.Geometry(r with {Shape=Shape.Cone},Vector3.Zero,0).Count==18,"cone has arc and radial edges");
Check(DrawEngine.Geometry(r with {Shape=Shape.Cone,Angle=360},Vector3.Zero,0).Count==64,"360 cone no radial seam");
var rect=DrawEngine.Geometry(r with {Shape=Shape.Rectangle},Vector3.Zero,MathF.PI/2);
Check(rect.Count==4 && rect.Max(l=>l.A.X)>14.99f && Math.Abs(rect.Min(l=>l.A.Z)+3)<.001,"rectangle follows heading");
foreach(var bad in new[]{r with {Shape=(Shape)99},r with{Radius=float.NaN},r with{Radius=101},r with{Shape=Shape.Ring,Inner=10},r with{Width=-1},r with{Length=0},r with{Angle=361}})
    Check(DrawEngine.Geometry(bad,Vector3.Zero,0).Count==0,"invalid geometry rejected");
Check(DrawEngine.Frame(true,42,[r],[c]).Count==64,"active draw frame");
Check(DrawEngine.Frame(true,42,[r],[c with {Casting=false}]).Count==0,"cast ends clears frame");
Check(DrawEngine.Frame(false,42,[r],[c],r,Vector3.Zero).Count==0,"inactive context clears cast and preview");
Check(DrawEngine.Frame(true,43,[r],[c]).Count==0,"territory change clears");
Check(DrawEngine.Frame(true,42,[],[],r,Vector3.Zero).Count==64,"manual preview works independently");
Check(DrawEngine.Frame(true,42,[],[]).Count==0,"closing preview clears");
Check(DrawEngine.Frame(true,42,[r,r],[c,c]).Count==64,"duplicate rule and actor capped");
Check(DrawEngine.Frame(true,42,[r],Enumerable.Range(1,100).Select(i=>c with{ObjectId=(ulong)i})).Count==64*DrawEngine.MaxActors,"actor limit");
Console.WriteLine($"{passed} PASS");
