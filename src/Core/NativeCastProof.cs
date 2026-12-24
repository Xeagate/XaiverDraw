using System.Numerics;

namespace XaiverDraw.Core;

/// <summary>Public and typed native snapshots captured in the same framework draw. No inference from actor yaw or ground markers.</summary>
public sealed record NativeCastSample(Cast Public, byte PublicType, ulong PublicTarget, float PublicBase,
    bool CasterAlive, bool NativeCasting, byte NativeType, uint NativeAction, ulong NativeTarget,
    float NativeElapsed, float NativeBase, float NativeRotation, ulong ResolvedTarget,
    bool ResolvedLivingPartyPlayer);

public sealed record NativeCastGeometry(uint Territory, uint Action, ulong Actor, ulong Target,
    Vector3 SelfCenter, float Rotation, Vector3? TargetCenter, bool LivingPartyPlayer, float Current, float Total)
{
    public bool TryAnchor(Rule rule, Cast cast, out Vector3 center, out float facing)
    {
        center=default; facing=0;
        if (!rule.Valid || !cast.Enemy || !cast.Casting || !cast.NativeAction || cast.ObjectId==0 ||
            Territory!=cast.Territory || Action!=cast.Action || Actor!=cast.ObjectId ||
            Territory!=rule.Territory || Action!=rule.Action || Current!=cast.Current || Total!=cast.Total ||
            !float.IsFinite(Current) || !float.IsFinite(Total) || Current<0 || Current>=Total ||
            !float.IsFinite(Rotation) || Math.Abs(Rotation)>MathF.PI*2 ||
            !DrawEngine.IsFinite(SelfCenter)) return false;
        if(rule.Anchor==Anchor.NativeSelfCast && Target==Actor)
        {
            center=SelfCenter; facing=Rotation; return true;
        }
        if(rule.Anchor==Anchor.NativeObservedTarget && Target!=Actor && Target!=0 && LivingPartyPlayer &&
            TargetCenter is {} observed && cast.TargetCenter==observed && DrawEngine.IsFinite(observed))
        {
            center=observed; return true; // direction irrelevant for permitted target circles/rings
        }
        return false;
    }
}

/// <summary>Proves an observed cast onset; never invents a point or direction for a mid-cast/missing sample.</summary>
public sealed class NativeCastTracker
{
    const float OnsetMax=.20f, TimingTolerance=.05f, RotationTolerance=.025f;
    readonly Dictionary<ulong,Entry> active=[];
    readonly HashSet<ulong> seen=[];
    readonly Dictionary<ulong,(uint Action,float Elapsed)> invalid=[];
    uint territory; bool context;
    double lastTime=-1;
    sealed record Entry(uint Action,ulong Target,float Base,float Elapsed,Vector3 Center,float Rotation);

    public void Reset(){active.Clear();seen.Clear();invalid.Clear();territory=0;context=false;lastTime=-1;}
    public void BeginFrame(bool enabled,uint zone,double now)
    {
        if(!enabled || zone==0 || !double.IsFinite(now) || now<lastTime) {Reset();return;}
        if (zone!=territory || !context){Reset();territory=zone;context=true;}
        lastTime=now;seen.Clear();
    }
    public void EndFrame()
    {
        foreach(var id in active.Keys.Where(id=>!seen.Contains(id)).ToArray())active.Remove(id);
    }

    // Adapter-level recheck failures are also sticky for this observed cast.
    public void Invalidate(Cast cast)
    {
        active.Remove(cast.ObjectId);
        if(cast.ObjectId!=0&&cast.Action!=0&&float.IsFinite(cast.Current)&&invalid.Count<256)
            invalid[cast.ObjectId]=(cast.Action,cast.Current);
    }
    public void ObserveIdle(ulong actor)
    {
        active.Remove(actor);invalid.Remove(actor);
    }
    public NativeCastGeometry? Observe(NativeCastSample s)
    {
        var c=s.Public;
        if(!context || c.Territory!=territory || c.ObjectId==0 || !seen.Add(c.ObjectId)) return null;
        if(invalid.TryGetValue(c.ObjectId,out var rejected))
        {
            // A mismatch must not be reinterpreted as a new onset a few frames later.
            if(rejected.Action==c.Action && c.Current+TimingTolerance>=rejected.Elapsed)return null;
            invalid.Remove(c.ObjectId);
        }
        NativeCastGeometry? Reject()
        {
            active.Remove(c.ObjectId);
            if(c.Action!=0 && float.IsFinite(c.Current) && invalid.Count<256)
                invalid[c.ObjectId]=(c.Action,c.Current);
            return null;
        }
        if(invalid.Count>=256)return null;
        if(!s.CasterAlive || !DrawEngine.Matches(new(c.Territory,c.Action,Shape.Circle),c) ||
            !s.NativeCasting || s.PublicType!=1 || s.NativeType!=s.PublicType || s.NativeAction!=c.Action ||
            s.PublicTarget==0 || s.NativeTarget!=s.PublicTarget ||
            !float.IsFinite(s.NativeElapsed) || !float.IsFinite(s.NativeBase) || !float.IsFinite(s.PublicBase) ||
            s.NativeBase<=0 || s.PublicBase<=0 || Math.Abs(s.NativeElapsed-c.Current)>TimingTolerance ||
            Math.Abs(s.NativeBase-s.PublicBase)>TimingTolerance ||
            !float.IsFinite(s.NativeRotation) || Math.Abs(s.NativeRotation)>MathF.PI*2 ||
            !DrawEngine.IsFinite(c.Center)) return Reject();
        // Only an exact self target or a resolved living player from this party is supported.
        // Native ground coordinates are deliberately not consumed.
        bool self=s.PublicTarget==c.ObjectId;
        if(!self && (!s.ResolvedLivingPartyPlayer || s.ResolvedTarget!=s.PublicTarget ||
            c.TargetCenter is not {} target || !DrawEngine.IsFinite(target)))return Reject();
        bool known=active.TryGetValue(c.ObjectId,out var previous);
        bool newCast=!known || previous!.Action!=c.Action || c.Current+TimingTolerance<previous.Elapsed;
        if(!newCast && (previous!.Target!=s.PublicTarget || Math.Abs(previous.Base-s.PublicBase)>TimingTolerance))return Reject();
        if(newCast)
        {
            if(c.Current>OnsetMax)return Reject();
            previous=new(c.Action,s.PublicTarget,s.PublicBase,c.Current,c.Center,s.NativeRotation);
        }
        else
        {
            // A changed rotation without a new cast is ambiguous; no tracing changing yaw.
            float diff=MathF.IEEERemainder(s.NativeRotation-previous!.Rotation,MathF.Tau);
            if(self && Math.Abs(diff)>RotationTolerance)return Reject();
            previous=previous with{Elapsed=c.Current};
        }
        active[c.ObjectId]=previous!;
        return new(c.Territory,c.Action,c.ObjectId,s.PublicTarget,previous!.Center,previous.Rotation,
            self?null:c.TargetCenter,!self&&s.ResolvedLivingPartyPlayer,c.Current,c.Total);
    }
}
