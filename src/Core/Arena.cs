using System.Numerics;

namespace XaiverDraw.Core;

public sealed record ManualShape(string Label, Rule Geometry, float OffsetX=0, float OffsetZ=0, float Heading=0, bool Enabled=true)
{
    public bool Valid => Geometry is not null && Geometry.GeometryValid && ValidOffset(OffsetX) &&
        ValidOffset(OffsetZ) && float.IsFinite(Heading) && Math.Abs(Heading)<=360;
    static bool ValidOffset(float f) => float.IsFinite(f) && Math.Abs(f)<=100;
}
public static class Arena
{
    public const int MaxManual=64;
    public static IReadOnlyList<Segment> ManualFrame(bool active, IEnumerable<ManualShape> shapes, Vector3 anchor, float facing)
    {
        if(!active || !DrawEngine.IsFinite(anchor) || !float.IsFinite(facing)) return [];
        var lines=new List<Segment>();
        foreach(var s in shapes.Take(MaxManual))
            if(s is not null && s.Enabled && s.Valid)
            {
                var center=anchor+new Vector3(s.OffsetX,0,s.OffsetZ);
                DrawEngine.Append(lines,DrawEngine.Geometry(s.Geometry,center,facing+s.Heading*MathF.PI/180));
            }
        return lines;
    }
    public static Vector2 MapPoint(Vector3 world, Vector3 center, Vector2 screenCenter, float pixelsPerUnit)
        => screenCenter + new Vector2(world.X-center.X,world.Z-center.Z)*pixelsPerUnit;
}
public sealed record Observation(DateTimeOffset Time,uint Territory,uint Action,ulong Caster);
public sealed class ObservationBuffer
{
    public const int Capacity=128;
    readonly List<Observation> items=[];
    readonly Dictionary<ulong,Cast> previous=[];
    uint territory;
    public IReadOnlyList<Observation> Items=>items;
    public void Clear() { items.Clear(); previous.Clear(); territory=0; }
    public void Update(bool active, uint currentTerritory, IEnumerable<Cast> casts, DateTimeOffset now)
    {
        if(!active || currentTerritory==0) { previous.Clear(); territory=0; return; }
        if(territory!=currentTerritory) { previous.Clear(); territory=currentTerritory; }
        var recent = casts.Take(DrawEngine.MaxActors).Where(c=>c.Territory==currentTerritory &&
            DrawEngine.Matches(new(currentTerritory,c.Action,Shape.Circle),c)).DistinctBy(c=>c.ObjectId).ToArray();
        foreach(var c in recent)
        {
            if(!previous.TryGetValue(c.ObjectId,out var last) || last.Action!=c.Action || c.Current+.15f<last.Current)
            {
                items.Add(new(now,c.Territory,c.Action,c.ObjectId));
                if(items.Count>Capacity) items.RemoveAt(0);
            }
        }
        previous.Clear();
        foreach(var c in recent) previous.Add(c.ObjectId,c);
    }
}
