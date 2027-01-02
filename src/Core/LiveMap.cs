using System.Numerics;

namespace XaiverDraw.Core;

public enum ActorKind { Self, Party, Hostile, OtherPlayer, FriendlyNpc }
public sealed record MapActor(ulong Id,ActorKind Kind,Vector3 Position,float Facing,bool Dead,bool Casting,uint Action=0,string Alias="",float Hp=-1)
{
    public bool Valid => Id!=0 && Enum.IsDefined(Kind) && DrawEngine.IsFinite(Position) && float.IsFinite(Facing);
}
public static class MapNpcLabels
{
    public static string Get(ActorKind kind,uint id,string? gameName,string? sheetName=null)
    {
        // A player name must never reach this display helper, even if called incorrectly.
        if(kind is not (ActorKind.Hostile or ActorKind.FriendlyNpc))return kind==ActorKind.Self?"自己":kind==ActorKind.Party?"隊友":"附近玩家";
        static string? Clean(string? input)
        {
            if(string.IsNullOrWhiteSpace(input))return null;
            var value=new string(input.Where(c=>!char.IsControl(c)).ToArray()).Trim();
            return value.Length==0?null:value[..Math.Min(80,value.Length)];
        }
        return Clean(gameName)??Clean(sheetName)??$"NPC #{id}";
    }
}
public sealed record MapIdentity(uint Territory,uint MapId);
public sealed record MapProjection(MapIdentity Identity,int SizeFactor,int OffsetX,int OffsetZ,string AssetId,uint DiscoveryFlag=0)
{
    public bool Valid => Identity is {Territory:>0,MapId:>0} && SizeFactor is >=1 and <=1000 &&
        AssetId is {Length:>0 and <=24} && AssetId.Split('/') is [var a,var b] &&
        a.Length is >=2 and <=16 && a.All(char.IsAsciiLetterOrDigit) && b.Length==2 && b.All(char.IsAsciiDigit) && a!="default";
    public string? TexturePath => Valid?$"ui/map/{AssetId}/{AssetId.Replace("/","")}_m.tex":null;
    // Use the exact current Map row, never a territory's guessed first/default sub-map.
    public static MapProjection? Resolve(MapIdentity request,uint mapRowId,uint rowTerritory,int sizeFactor,int offsetX,int offsetZ,string asset,uint discoveryFlag)
    {
        if(request.MapId!=mapRowId||request.Territory!=rowTerritory)return null;
        var projection=new MapProjection(request,sizeFactor,offsetX,offsetZ,asset,discoveryFlag);
        return projection.Valid?projection:null;
    }
    public bool IsCalibrated(Vector2 mapDisplayAtZero,Vector2 mapDisplayAtProbe)
    {
        Vector2 Normalize(Vector2 map)=>(map-Vector2.One)*(SizeFactor/4096f);
        static bool Finite(Vector2 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y);
        var zero=Normalize(mapDisplayAtZero);var probe=Normalize(mapDisplayAtProbe);
        return Valid&&Finite(zero)&&Finite(probe)&&Vector2.Distance(zero,WorldToUv(Vector2.Zero))<=.0001f&&
            Vector2.Distance(probe,WorldToUv(new(100,-100)))<=.0001f;
    }
    // API15 MapUtil display coordinate = 1 + 2048/sizeFactor + .02*(world + offset).
    // Display coordinate range across the logical 2048-pixel map is 4096/sizeFactor.
    public Vector2 WorldToUv(Vector2 world)
        => new(.5f+(world.X+OffsetX)*SizeFactor/204800f,.5f+(world.Y+OffsetZ)*SizeFactor/204800f);
    public Vector2 UvToWorld(Vector2 uv)
        => new((uv.X-.5f)*204800f/SizeFactor-OffsetX,(uv.Y-.5f)*204800f/SizeFactor-OffsetZ);
    public bool IsInMap(Vector2 world)
    {
        if(!Valid || !float.IsFinite(world.X)||!float.IsFinite(world.Y)) return false;
        var uv=WorldToUv(world);return uv.X>=0&&uv.X<=1&&uv.Y>=0&&uv.Y<=1;
    }
}
public sealed class MapView
{
    public const float MinZoom=.2f,MaxZoom=24,MaxCenter=10000;
    public float Zoom {get;private set;}=4;
    public Vector2 Center {get;private set;}
    public bool Follow {get;private set;}=true;
    public void SetFollow(bool follow,Vector2 player) {Follow=follow;if(follow)Track(player);}
    public void Track(Vector2 player){if(Follow&&Finite(player))Center=Clamp(player);}
    public void Recenter(Vector2 player){if(Finite(player))Center=Clamp(player);}
    public void SetZoom(float value){if(float.IsFinite(value))Zoom=Math.Clamp(value,MinZoom,MaxZoom);}
    public void Pan(Vector2 screenDelta){if(!Finite(screenDelta))return;Follow=false;Center=Clamp(Center-screenDelta/Zoom);}
    public void ZoomAt(float multiplier,Vector2 cursorOffset)
    {
        if(!float.IsFinite(multiplier)||multiplier<=0||!Finite(cursorOffset))return;
        float old=Zoom;SetZoom(old*multiplier);
        if(!Follow)Center=Clamp(Center+cursorOffset/old-cursorOffset/Zoom);
    }
    public bool Fit(IEnumerable<MapActor> actors,Vector2 viewport)
    {
        if(!Finite(viewport)||viewport.X<=48||viewport.Y<=48)return false;
        var values=actors.Where(a=>a.Valid).Select(a=>new Vector2(a.Position.X,a.Position.Z)).ToArray();
        if(values.Length<2)return false;
        var low=values.Aggregate(Vector2.Min);var high=values.Aggregate(Vector2.Max);
        var span=Vector2.Max(high-low,new Vector2(10));
        if(!Finite(span))return false;
        Follow=false;Center=Clamp((low+high)/2);
        SetZoom(Math.Min((viewport.X-40)/span.X,(viewport.Y-40)/span.Y));
        return true;
    }
    public Vector2 Screen(Vector2 world,Vector2 screenCenter)=>screenCenter+(world-Center)*Zoom;
    static Vector2 Clamp(Vector2 v)=>Vector2.Clamp(v,new(-MaxCenter),new(MaxCenter));
    static bool Finite(Vector2 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y);
}
public readonly record struct MapWaymark(int Slot,Vector3 Position)
{
    public string Label => Slot is >=0 and <4 ? ((char)('A'+Slot)).ToString() :
        Slot is >=4 and <8 ? (Slot-3).ToString(System.Globalization.CultureInfo.InvariantCulture):"";
    public bool Valid => Slot is >=0 and <8 && DrawEngine.IsFinite(Position) &&
        MathF.Abs(Position.X)<=MapView.MaxCenter && MathF.Abs(Position.Y)<=MapView.MaxCenter && MathF.Abs(Position.Z)<=MapView.MaxCenter;
}
public static class MapFieldWaymarks
{
    public const int Count=8;
    public const float DefaultSize=12,MinSize=8,MaxSize=24;
    public static float Size(float size)=>float.IsFinite(size)?Math.Clamp(size,MinSize,MaxSize):DefaultSize;
    // Typed integer fields are in thousandths of a world unit; inactive slots have no position.
    public static MapWaymark? FromNative(int slot,bool active,int x,int y,int z)
    {
        var mark=new MapWaymark(slot,new Vector3(x*.001f,y*.001f,z*.001f));
        return active&&mark.Valid?mark:null;
    }
    public static IReadOnlyList<MapWaymark> Normalize(IEnumerable<MapWaymark>? marks)
        => marks is null?[]:marks.Where(m=>m.Valid).GroupBy(m=>m.Slot)
            .Where(g=>g.Count()==1).Select(g=>g.Single()).OrderBy(m=>m.Slot).Take(Count).ToArray();
    // A complete observation is distinct from no data. Reject any corrupt or duplicate active slot,
    // rather than treating an unavailable marker as a genuine removal.
    public static IReadOnlyList<MapWaymark>? CompleteSnapshot(IReadOnlyList<MapWaymark>? marks)
    {
        if(marks is null||marks.Count>Count||marks.Any(m=>!m.Valid)||marks.Select(m=>m.Slot).Distinct().Count()!=marks.Count)return null;
        return marks.OrderBy(m=>m.Slot).ToArray();
    }
    public static bool SameContext(bool active,MapIdentity before,MapIdentity after)
        => active&&before.Territory>0&&before.MapId>0&&before==after;
}
public sealed record MapFrame(MapIdentity Identity,double Seconds,IReadOnlyList<MapActor> Actors,IReadOnlyList<Cast> Casts,IReadOnlyList<StyledSegment> Rules,
    IReadOnlyList<MapWaymark>? Waymarks=null,IReadOnlyList<MapTargetSign>? TargetSigns=null,bool RuleLayerOmitted=false);
public sealed class MapRecording
{
    public const int Capacity=900, MaxActors=80, MaxCasts=64, MaxReplaySegments=DrawEngine.MaxSegments;
    // Preserve the previous worst-case total storage (900*1024), but never truncate a
    // frame containing an already-rendered complete outline. Dense frames shorten history.
    public const int MaxStoredSegments=Capacity*1024;
    public int StoredSegments {get;private set;}
    public long BudgetEvictions {get;private set;}
    public const double Interval=.2;
    readonly List<MapFrame> frames=[];
    public IReadOnlyList<MapFrame> Frames=>frames;
    static int Priority(ActorKind kind)=>kind switch{ActorKind.Self=>0,ActorKind.Party=>1,ActorKind.Hostile=>2,_=>3};
    public static IReadOnlyList<MapActor> Normalize(IEnumerable<MapActor> actors)
    {
        var valid=actors.Where(a=>a.Valid).OrderBy(a=>Priority(a.Kind)).DistinctBy(a=>a.Id).ToArray();
        var origin=valid.FirstOrDefault(a=>a.Kind==ActorKind.Self)?.Position??Vector3.Zero;
        return valid.OrderBy(a=>Priority(a.Kind)).ThenBy(a=>Vector2.DistanceSquared(new(a.Position.X,a.Position.Z),new(origin.X,origin.Z)))
            .Take(MaxActors).ToArray();
    }
    public static bool Visible(MapActor actor,bool party,bool hostile,bool otherPlayers,bool friendlyNpc,bool dead)
        => actor.Valid && (!actor.Dead||dead||actor.Kind==ActorKind.Self) && (actor.Kind switch
        {ActorKind.Self=>true,ActorKind.Party=>party,ActorKind.Hostile=>hostile,ActorKind.OtherPlayer=>otherPlayers,ActorKind.FriendlyNpc=>friendlyNpc,_=>false});
    public void Clear(){frames.Clear();StoredSegments=0;BudgetEvictions=0;}
    public bool Capture(bool enabled,MapIdentity id,double now,IEnumerable<MapActor> actors,IEnumerable<Cast> casts,IEnumerable<StyledSegment> rules,IEnumerable<MapWaymark>? waymarks=null,IEnumerable<MapTargetSign>? targetSigns=null)
    {
        if(!enabled||id.Territory==0||id.MapId==0||!double.IsFinite(now)||now<0)return false;
        if(frames.Count>0)
        {
            var last=frames[^1];
            if(now<last.Seconds)return false;
            if(last.Identity==id&&now-last.Seconds<Interval-1e-6)return false;
        }
        var normalizedActors=Normalize(actors);
        // The live producers enforce the frame budget before adding complete geometry.
        // If a malformed/oversized layer reaches recording, its shape boundaries cannot
        // be reconstructed from flat lines; omit it entirely rather than inventing a fragment.
        var ruleLayer=rules.Take(MaxReplaySegments+1).ToArray();
        bool layerOmitted=ruleLayer.Length>MaxReplaySegments||
            ruleLayer.Any(r=>r is null||!DrawEngine.IsFinite(r.Segment.A)||!DrawEngine.IsFinite(r.Segment.B));
        if(layerOmitted)ruleLayer=[];
        frames.Add(new(id,now,normalizedActors,casts.Where(c=>c.Territory==id.Territory&&c.Casting&&c.NativeAction&&c.Enemy&&c.ObjectId!=0&&
            DrawEngine.IsFinite(c.Center)&&float.IsFinite(c.Facing)&&float.IsFinite(c.Current)&&float.IsFinite(c.Total)&&c.Current>=0&&c.Current<c.Total)
            .DistinctBy(c=>c.ObjectId).Take(MaxCasts).ToArray(),ruleLayer,MapFieldWaymarks.Normalize(waymarks),MapTargetSigns.NormalizeVisible(targetSigns,normalizedActors),layerOmitted));
        StoredSegments+=ruleLayer.Length;
        while(frames.Count>Capacity||StoredSegments>MaxStoredSegments)
        {
            if(frames.Count<=Capacity&&StoredSegments>MaxStoredSegments)BudgetEvictions++;
            StoredSegments-=frames[0].Rules.Count;
            frames.RemoveAt(0);
        }
        return true;
    }
    public MapFrame? At(int i)=>i>=0&&i<frames.Count?frames[i]:null;
}
