using System.Numerics;
using System.Text.Json.Serialization;

namespace XaiverDraw.Core;
public enum Shape { Circle, Ring, Cone, Rectangle, Line, Tower, Laser, Knockback }
public enum Anchor { Caster, Local, ObservedTarget, Fixed, NativeSelfCast, NativeObservedTarget }
public sealed record Rule(uint Territory, uint Action, Shape Shape, float Radius = 10, float Inner = 5,
    float Angle = 90, float Width = 6, float Length = 15, bool Enabled = true, string Label = "", string Module = "自訂", uint Color = 0xFF67A4FF,
    Anchor Anchor = Anchor.Caster, float FixedX=0,float FixedY=0,float FixedZ=0,float Heading=0, float Delay=0,float Duration=0, [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] uint RequiredNpcNameId=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] uint RequiredNativeNpcId=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] float NpcOffX=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] float NpcOffY=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] float NpcOffZ=0,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] bool NpcRotateOffset=false,
    [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] float NpcExtraRadians=0)
{
    [JsonIgnore] public bool Valid => Territory is > 0 and <= int.MaxValue && Action is > 0 and <= int.MaxValue && GeometryValid && Module is { Length: >0 and <=48 } && Label is { Length: <=48 } &&
        Enum.IsDefined(Anchor) && NativeAnchorValid && NpcMatcherValid && Finite(FixedX,-10000,10000) && Finite(FixedY,-10000,10000) && Finite(FixedZ,-10000,10000) &&
        Finite(Heading,-360,360) && Finite(Delay,0,30) && Finite(Duration,0,30) && (Delay==0 || Duration>0);
    // Separate distinct native GameObject.GetNameId() and public IBattleNpc.NameId namespaces.
    [JsonIgnore] public bool HasNpcMatcher=>RequiredNpcNameId!=0||RequiredNativeNpcId!=0;
    [JsonIgnore] public bool HasNpcOffset=>NpcOffX!=0||NpcOffY!=0||NpcOffZ!=0||NpcExtraRadians!=0||NpcRotateOffset;
    [JsonIgnore] public bool NpcMatcherValid => !HasNpcMatcher ? !HasNpcOffset :
        ((RequiredNpcNameId==0||RequiredNativeNpcId==0)&&RequiredNpcNameId<=int.MaxValue&&RequiredNativeNpcId<=int.MaxValue&&
         SplatoonLayoutInventory.Territories.Contains(Territory)&&Shape is Shape.Circle or Shape.Cone&&Anchor==Anchor.Caster&&
         Heading==0&&Delay==0&&Duration==0&&FixedX==0&&FixedY==0&&FixedZ==0&&
         Finite(NpcOffX,-100,100)&&Finite(NpcOffY,-100,100)&&Finite(NpcOffZ,-100,100)&&Finite(NpcExtraRadians,-MathF.Tau,MathF.Tau)&&
         (NpcRotateOffset||NpcExtraRadians==0)&&(Shape!=Shape.Cone||NpcRotateOffset||!HasNpcOffset));
    public bool NpcMatches(Cast c)=>(RequiredNpcNameId==0||c.NpcNameId==RequiredNpcNameId)&&
        (RequiredNativeNpcId==0||c.NativeNpcId==RequiredNativeNpcId);
    [JsonIgnore] public bool NativeAnchorValid => Anchor switch
    {
        Anchor.NativeSelfCast => Shape is Shape.Circle or Shape.Ring or Shape.Cone or Shape.Rectangle && Heading==0 && Delay==0 && Duration==0 && FixedX==0 && FixedY==0 && FixedZ==0,
        Anchor.NativeObservedTarget => Shape is Shape.Circle or Shape.Ring && Heading==0 && Delay==0 && Duration==0 && FixedX==0 && FixedY==0 && FixedZ==0,
        _=>true
    };
    [JsonIgnore] public bool GeometryValid => Enum.IsDefined(Shape) && Finite(Radius, .5f, 100) &&
        Finite(Inner, 0, 100) && (Shape != Shape.Ring || Inner >= .5f && Inner < Radius) &&
        Finite(Angle, 1, 360) && Finite(Width, .5f, 100) && Finite(Length, .5f, 100);
    static bool Finite(float x, float min, float max) => float.IsFinite(x) && x >= min && x <= max;
}
public record Cast(uint Territory, uint Action, ulong ObjectId, bool Enemy, bool Casting, bool NativeAction,
    Vector3 Center, float Facing, float Current, float Total, Vector3? TargetCenter=null,float? TargetFacing=null,ulong TargetId=0,NativeCastGeometry? NativeGeometry=null,uint NpcNameId=0,uint NativeNpcId=0);
public record Segment(Vector3 A, Vector3 B);
public static class DrawEngine
{
    public const int MaxRules = 256, MaxActors = 64, MaxSegments = 8192;
    public static bool IsFinite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);
    public static bool Matches(Rule r, Cast c) => r.Enabled && r.Valid && c.Enemy && c.Casting && c.NativeAction &&
        c.ObjectId != 0 && c.Territory == r.Territory && c.Action == r.Action &&
        r.NpcMatches(c) &&
        IsFinite(c.Center) && float.IsFinite(c.Facing) && float.IsFinite(c.Current) && float.IsFinite(c.Total) &&
        c.Current >= 0 && c.Total > 0 && c.Current < c.Total &&
        (r.Anchor is not (Anchor.NativeSelfCast or Anchor.NativeObservedTarget) ||
         c.NativeGeometry?.TryAnchor(r,c,out _,out _)==true);
    public static IReadOnlyList<Segment> Geometry(Rule r, Vector3 center, float facing)
    {
        if (!r.GeometryValid || !IsFinite(center) || !float.IsFinite(facing)) return [];
        // FFXIV world yaw zero points +Z; positive yaw turns toward +X.
        Vector3 P(float side, float forward) => center + new Vector3(
            MathF.Cos(facing) * side + MathF.Sin(facing) * forward, .04f,
            -MathF.Sin(facing) * side + MathF.Cos(facing) * forward);
        Vector3 At(float radius, float angle) => P(MathF.Sin(angle)*radius, MathF.Cos(angle)*radius);
        var lines = new List<Segment>();
        void Arc(float radius, float start, float span, int n) {
            for(int i=0;i<n;i++) lines.Add(new(At(radius,start+span*i/n),At(radius,start+span*(i+1)/n)));
        }
        switch(r.Shape) {
            case Shape.Circle: Arc(r.Radius,0,MathF.Tau,64); break;
            case Shape.Ring: Arc(r.Radius,0,MathF.Tau,64); Arc(r.Inner,0,MathF.Tau,64); break;
            case Shape.Cone:
                float span=r.Angle*MathF.PI/180;
                Arc(r.Radius,-span/2,span,Math.Max(2,(int)Math.Ceiling(64*r.Angle/360)));
                if(r.Angle<360) { lines.Add(new(P(0,0),At(r.Radius,-span/2))); lines.Add(new(P(0,0),At(r.Radius,span/2))); }
                break;
            case Shape.Rectangle:
            case Shape.Laser:
                var corners = new[]{P(-r.Width/2,0),P(r.Width/2,0),P(r.Width/2,r.Length),P(-r.Width/2,r.Length)};
                for(int i=0;i<4;i++) lines.Add(new(corners[i],corners[(i+1)%4]));
                if(r.Shape==Shape.Laser) lines.Add(new(P(0,0),P(0,r.Length)));
                break;
            case Shape.Line: lines.Add(new(P(0,0),P(0,r.Length))); break;
            case Shape.Tower:
                Arc(r.Radius,0,MathF.Tau,64); lines.Add(new(P(-r.Radius/2,0),P(r.Radius/2,0)));
                lines.Add(new(P(0,-r.Radius/2),P(0,r.Radius/2))); break;
            case Shape.Knockback:
                Arc(r.Radius,0,MathF.Tau,64);
                // Outward arrows are directional illustrations, not a predicted endpoint.
                for(int i=0;i<8;i++) {
                    float a=MathF.Tau*i/8; var tip=At(r.Radius+r.Length,a);
                    lines.Add(new(At(r.Radius,a),tip));
                    lines.Add(new(tip,At(r.Radius+r.Length-Math.Min(r.Length/3,3),a-.12f)));
                    lines.Add(new(tip,At(r.Radius+r.Length-Math.Min(r.Length/3,3),a+.12f)));
                }
                break;
        }
        return lines;
    }
    // A fresh snapshot every draw: no lingering cast or preview after context disappears.
    public static void Append(List<Segment> lines, IEnumerable<Segment> added)
    {
        lines.AddRange(added.Take(Math.Max(0,MaxSegments-lines.Count)));
    }
    public static IReadOnlyList<Segment> Frame(bool active, uint territory, IEnumerable<Rule> rules, IEnumerable<Cast> casts,
        Rule? preview = null, Vector3? previewCenter = null, float previewFacing = 0)
    {
        if (!active || territory==0) return [];
        var result = new List<Segment>();
        var selected = rules.Take(MaxRules).Where(r=>r.Valid && r.Enabled && r.Territory==territory)
            .GroupBy(r=>r.Action).ToDictionary(g=>g.Key,g=>g.Distinct().Take(8).ToArray());
        foreach(var cast in casts.Take(MaxActors).DistinctBy(c=>c.ObjectId))
            if(cast.Territory==territory && selected.TryGetValue(cast.Action,out var matching))
                foreach (var r in matching)
                    if (Matches(r,cast))
                    {
                        if(r.Anchor is Anchor.NativeSelfCast or Anchor.NativeObservedTarget)
                        {
                            if(cast.NativeGeometry?.TryAnchor(r,cast,out var nativeCenter,out var nativeFacing)==true)
                                Append(result,Geometry(r,nativeCenter,nativeFacing));
                        }
                        else if(r.HasNpcMatcher)
                        {
                            if(NpcLocalPose.TryApply(r,cast.Center,cast.Facing,out var p,out var yaw))Append(result,Geometry(r,p,yaw));
                        }
                        else Append(result,Geometry(r,cast.Center,cast.Facing));
                    }
        if(preview is not null && previewCenter.HasValue) Append(result,Geometry(preview,previewCenter.Value,previewFacing));
        return result;
    }
}
