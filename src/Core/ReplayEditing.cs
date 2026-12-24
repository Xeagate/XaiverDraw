using System.Numerics;

namespace XaiverDraw.Core;

// Re-evaluate only one explicitly chosen draft against recorded snapshots. Scrubbing is stateless,
// original frames/recorded lines are untouched. Gaps/map changes are reset boundaries.
public static class ReplayEditing
{
    public static IReadOnlyList<StyledSegment> Preview(IReadOnlyList<MapFrame> frames,int index,Rule draft)
    {
        if(index<0||index>=frames.Count||!draft.Valid||frames[index].Identity.Territory!=draft.Territory)return [];
        int start=index;
        while(start>0&&frames[start-1].Identity==frames[index].Identity&&
              frames[start].Seconds>=frames[start-1].Seconds&&frames[start].Seconds-frames[start-1].Seconds<=.65)
            start--;
        var engine=new RuleFrames();
        IReadOnlyList<StyledSegment> result=[];
        var rule=draft with{Enabled=true};
        for(int i=start;i<=index;i++)
        {
            var f=frames[i];
            var player=f.Actors.FirstOrDefault(a=>a.Kind==ActorKind.Self&&a.Valid);
            if(player is null){engine.Reset();result=[];continue;}
            result=engine.Draw(true,f.Identity.Territory,[rule],f.Casts,player.Position,player.Facing,f.Seconds);
        }
        return result;
    }
    // Only geometry is adopted after the exact single source cast ID and territory match.
    // Replay draft retains its current anchor/condition/label/color, not any external triggers.
    public static Rule? CopyGeometry(Rule draft,uint zone,uint[] ids,Rule sketch)
    {
        if(!draft.Valid||zone!=draft.Territory||ids.Length!=1||ids[0]!=draft.Action||
            sketch.Shape is not (Shape.Circle or Shape.Cone)||!sketch.GeometryValid||(draft.HasNpcOffset&&draft.Shape!=sketch.Shape))return null;
        var copy=draft with{Shape=sketch.Shape,Radius=sketch.Radius,Angle=sketch.Angle};
        return copy.Valid?copy:null;
    }
    public static Rule? CopyForSave(Rule draft,IReadOnlyList<Rule> existing)
    {
        // No overwrite or automatic activation. Keep original modules and native presets unchanged.
        if(!draft.Valid||existing.Count>=DrawEngine.MaxRules||existing.Count(r=>r.Territory==draft.Territory&&r.Action==draft.Action)>=8)return null;
        var copy=draft with{Enabled=false,Module="回放編輯"};
        return existing.Contains(copy)?null:copy;
    }
}
public static class LiveActorLabels
{
    // Only a separate, ephemeral UI name map; never part of MapActor, MapFrame or FightEvent.
    public static string? Clean(string? name)
    {
        if(string.IsNullOrWhiteSpace(name))return null;
        string clean=new(name.Where(c=>!char.IsControl(c)).Take(80).ToArray());
        clean=clean.Trim();return clean.Length>0?clean:null;
    }
    public static string Display(MapActor actor,IReadOnlyDictionary<ulong,string> names,bool replay)
    {
        if(replay||actor.Kind is not (ActorKind.Self or ActorKind.Party or ActorKind.OtherPlayer))return actor.Alias;
        return names.TryGetValue(actor.Id,out var name)&&Clean(name) is {} clean?clean:$"#{actor.Id:X}";
    }
}
