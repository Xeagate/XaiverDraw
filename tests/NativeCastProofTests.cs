using System.Numerics;
using XaiverDraw.Core;

internal static class NativeCastProofTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint territory=733, dive=9906, megaflare=9953, akh=9962;
        var t=new NativeCastTracker();
        var c=new Cast(territory,dive,100,true,true,true,new(100,1,100),1.5f,.05f,4);
        NativeCastSample Sample(Cast cast,ulong target=100,float rotation=0, bool living=false,ulong resolved=0) =>
            new(cast,1,target,cast.Total,true,true,1,cast.Action,target,cast.Current,cast.Total,rotation,resolved,living);
        var r=new Rule(territory,dive,Shape.Rectangle,Width:8,Length:63.96f,Anchor:Anchor.NativeSelfCast);
        var frames=new RuleFrames();
        IReadOnlyList<StyledSegment> Frame(Rule rule,Cast cast,double now)=>frames.Draw(true,territory,[rule],[cast],default,0,now);
        check(Frame(r,c,1).Count==0,"native rule rejects actor yaw-only");
        check(DrawEngine.Frame(true,territory,[r],[c]).Count==0,"legacy frame cannot bypass native proof");
        t.BeginFrame(true,territory,1);
        var proof=t.Observe(Sample(c)); t.EndFrame();
        check(proof is not null,"self cast exact onset");
        var proved=c with{NativeGeometry=proof};
        var path=Frame(r,proved,2);
        check(path.Count==4 && Math.Abs(path[0].Segment.A.X-96)<.001f && Math.Abs(path[0].Segment.A.Z-100)<.001f &&
            path.Any(x=>Math.Abs(x.Segment.B.Z-163.96f)<.001f),"north native direction, not actor yaw");
        check(DrawEngine.Frame(true,territory,[r],[proved]).Count==4,"legacy frame honors native proof");
        var move=c with{Center=new(105,1,106),Facing=-2,Current=.7f};
        t.BeginFrame(true,territory,2);
        proof=t.Observe(Sample(move));t.EndFrame();
        check(proof is not null && proof.SelfCenter==c.Center && proof.Rotation==0,"pinned cast origin and direction");
        check(Frame(r,move with{NativeGeometry=proof},3).Count==4,"continuing cast");
        check(Frame(r,move with{NativeGeometry=proof,Action=megaflare},4).Count==0,"different AID wrong phase/context");
        check(Frame(r,move with{NativeGeometry=proof,ObjectId=101},5).Count==0,"different caster");
        check(Frame(r,move with{NativeGeometry=proof,Territory=887},6).Count==0,"different territory");
        check(Frame(r,move with{NativeGeometry=proof,Current=1},7).Count==0,"stale proof");
        check(Frame(r,move with{NativeGeometry=proof,Casting=false},8).Count==0,"interrupted cast");
        check(Frame(r,move with{NativeGeometry=proof,Current=4},9).Count==0,"finished cast");
        check(Frame(r with{Duration=1},move with{NativeGeometry=proof},10).Count==0,"native rules cannot linger");
        check(!ModuleLibrary.Valid(new(1,territory,"自訂",[r with{Heading=10}])),"native arbitrary offset rejected");
        t.BeginFrame(true,territory,3);
        check(t.Observe(Sample(move with{Current=.9f},rotation:1)) is null,"changed native rotation midcast rejected");
        t.EndFrame();
        t.BeginFrame(true,territory,4);
        check(t.Observe(Sample(move with{Current=1.1f})) is null,"mismatch cannot resume midcast");t.EndFrame();
        t.ObserveIdle(c.ObjectId);t.BeginFrame(true,territory,5);
        check(t.Observe(Sample(c with{Current=.07f},rotation:MathF.PI/2)) is not null,"fresh cast after explicit idle");t.EndFrame();
        t.BeginFrame(true,887,6);
        check(t.Observe(Sample(c)) is null,"territory mismatch");t.EndFrame();
        t.BeginFrame(true,territory,7);
        check(t.Observe(Sample(c with{Current=2})) is null,"joined mid-cast, no guessed onset");t.EndFrame();
        foreach(var fake in new Func<NativeCastSample,NativeCastSample>[] {
            s=>s with{CasterAlive=false}, s=>s with{NativeCasting=false}, s=>s with{NativeType=2},
            s=>s with{NativeAction=megaflare}, s=>s with{NativeTarget=101},
            s=>s with{NativeElapsed=1}, s=>s with{NativeBase=5}, s=>s with{NativeRotation=float.NaN},
            s=>s with{Public=s.Public with{Enemy=false}}, s=>s with{Public=s.Public with{NativeAction=false}},
            s=>s with{PublicTarget=0,NativeTarget=0}
        }) {
            t.Reset();t.BeginFrame(true,territory,1);
            check(t.Observe(fake(Sample(c))) is null,"mismatched/dead/non-native snapshot fails closed");t.EndFrame();
            t.BeginFrame(true,territory,2);
            check(t.Observe(Sample(c with{Current=.1f})) is null,"invalid onset cannot resume");t.EndFrame();
        }
        // First-hit target-centered geometry only, never a guessed target or a safe assignment.
        t.Reset();t.BeginFrame(true,territory,1);
        var tc=c with{Action=akh,TargetCenter=new(120,1,130),Facing=3};
        var tr=new Rule(territory,akh,Shape.Circle,Radius:4,Anchor:Anchor.NativeObservedTarget);
        var ts=Sample(tc,200,0,true,200);
        var tp=t.Observe(ts);t.EndFrame();
        check(tp is not null && Frame(tr,tc with{NativeGeometry=tp},11).Count==64,"verified living party target circle");
        check(Frame(tr,tc with{NativeGeometry=tp},12).All(l=>Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(120,130))-4)<.001f),"radius at actual target");
        var tc2=tc with{Current=.9f,TargetCenter=new(123,1,132)};
        t.BeginFrame(true,territory,2);tp=t.Observe(Sample(tc2,200,0,true,200));t.EndFrame();
        check(tp?.TargetCenter==tc2.TargetCenter,"current verified target position follows same target");
        t.BeginFrame(true,territory,3);
        check(t.Observe(Sample(tc2 with{Current=1.2f},201,0,true,201)) is null,"target changed midcast rejected");t.EndFrame();
        t.Reset();t.BeginFrame(true,territory,1);
        check(t.Observe(Sample(tc,200,0,false,200)) is null,"dead/nonparty target rejected");t.EndFrame();
        t.Reset();t.BeginFrame(true,territory,1);
        check(t.Observe(Sample(tc,200,0,true,201)) is null,"mismatched resolved target rejected");t.EndFrame();
        t.Reset();t.BeginFrame(false,territory,1);
        check(t.Observe(Sample(tc,200,0,true,200)) is null,"disabled context");
        check(!ModuleLibrary.Valid(new(1,territory,"自訂",[tr with{Shape=Shape.Rectangle}])),"target directional shape unsupported");
        t.Reset();t.BeginFrame(true,territory,1);t.Invalidate(c);
        check(t.Observe(Sample(c with{Current=.12f})) is null,"adapter recheck mismatch cannot reacquire same onset");t.EndFrame();
        t.ObserveIdle(c.ObjectId);t.BeginFrame(true,territory,2);
        check(t.Observe(Sample(c with{Current=.04f})) is not null,"explicit idle after adapter mismatch allows fresh cast");t.EndFrame();
        t.Reset();t.BeginFrame(true,territory,3);var targetProof=t.Observe(Sample(tc,200,0,true,200));t.EndFrame();
        check(Frame(tr,tc with{NativeGeometry=targetProof,TargetCenter=new(999,0,999)},13).Count==0,"stale target position proof rejected");
        Console.WriteLine("PASS: native cast proof, onset, exact native rotation, target identity, wrong AID, lifecycle and no fallback");
    }
}
