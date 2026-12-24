using System.Text.Json;

namespace XaiverDraw.Core;

// Local-only inspection of a deliberately tiny subset of external layout data.
// A draft is geometry only, not a translation of the original mechanic.
public sealed record SplatoonElementReference(string Name,bool SourceEnabled,int Type,uint[] ObservedCastIds,Rule? Sketch,string Note,Rule? NpcRule=null);
public sealed record SplatoonLayoutReference(uint Territory,string Group,string Name,bool SourceEnabled,IReadOnlyList<SplatoonElementReference> Elements,string Note);
public sealed class SplatoonLayoutInventory
{
    public const int MaxBytes=48*1024*1024,MaxLayouts=4096,MaxElements=8192;
    public static IReadOnlyList<uint> Territories {get;}=Array.AsReadOnly<uint>([733,887,968,1238,1363]);
    public IReadOnlyList<SplatoonLayoutReference> Layouts {get;}
    public int OtherOrUnsafeLayouts {get;}
    public int ElementCount=>Layouts.Sum(l=>l.Elements.Count);
    public int NpcRuleCount=>Layouts.Sum(l=>l.Elements.Count(e=>e.NpcRule is not null));
    public int NativeNpcRuleCount=>Layouts.Sum(l=>l.Elements.Count(e=>e.NpcRule is {RequiredNativeNpcId:>0}));
    public int OffsetRuleCount=>Layouts.Sum(l=>l.Elements.Count(e=>e.NpcRule is {HasNpcOffset:true}));
    public int SketchCount=>Layouts.Sum(l=>l.Elements.Count(e=>e.Sketch is not null));
    private SplatoonLayoutInventory(List<SplatoonLayoutReference> layouts,int other){Layouts=layouts.AsReadOnly();OtherOrUnsafeLayouts=other;}
    static bool ReadUnique(JsonElement e)
    {
        if(e.ValueKind==JsonValueKind.Object)
        {
            var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in e.EnumerateObject())if(!keys.Add(p.Name)||!ReadUnique(p.Value))return false;
        }
        else if(e.ValueKind==JsonValueKind.Array) foreach(var child in e.EnumerateArray())if(!ReadUnique(child))return false;
        return true;
    }
    static bool TryBool(JsonElement e,string k,out bool value)
    {
        value=false;
        if(!e.TryGetProperty(k,out var p))return false;
        if(p.ValueKind is not(JsonValueKind.False or JsonValueKind.True))return false;
        value=p.GetBoolean();return true;
    }
    static bool Off(JsonElement e,string k)=>!e.TryGetProperty(k,out var p)||p.ValueKind==JsonValueKind.False;
    static int Number(JsonElement e,string k,int missing=-1)=>e.TryGetProperty(k,out var p)&&p.ValueKind==JsonValueKind.Number&&p.TryGetInt32(out var n)?n:missing;
    static float Scalar(JsonElement e,string k,float missing=float.NaN)=>e.TryGetProperty(k,out var p)&&p.ValueKind==JsonValueKind.Number&&p.TryGetSingle(out float n)&&float.IsFinite(n)?n:missing;
    static string Display(JsonElement e,string key)
    {
        if(!e.TryGetProperty(key,out var p)||p.ValueKind!=JsonValueKind.String)return "";
        var s=p.GetString()??"";
        return new string(s.Where(c=>!char.IsControl(c)).Take(160).ToArray()).Replace("##","＃＃");
    }
    static uint[] CastIds(JsonElement e)
    {
        if(!e.TryGetProperty("refActorCastId",out var ids)||ids.ValueKind!=JsonValueKind.Array||ids.GetArrayLength()>32)return [];
        var result=new List<uint>();
        foreach(var item in ids.EnumerateArray())
        {
            if(item.ValueKind!=JsonValueKind.Number||!item.TryGetUInt32(out var i)||i==0||i>int.MaxValue)return [];
            result.Add(i);
        }
        return result.Distinct().ToArray();
    }
    static SplatoonElementReference Element(JsonElement e,uint zone,bool layoutSafe)
    {
        var name=Display(e,"Name");bool enabled=TryBool(e,"Enabled",out bool on)&&on;
        int type=Number(e,"type");float radius=Scalar(e,"radius");var ids=CastIds(e);
        Rule? sketch=null;
        // Types 0/1 are circle families; type 4 is actor-centred cone. Import only
        // shape dimensions, deliberately not anchoring, color, original event or offsets.
        bool radiusOk=radius is >=.5f and <=100;
        bool noHitbox=Off(e,"includeHitbox")&&Off(e,"includeOwnHitbox")&&Off(e,"UseHitboxRadius");
        bool noDonut=!e.TryGetProperty("Donut",out _)||Scalar(e,"Donut")==0;
        if(radiusOk&&noHitbox&&noDonut&&type is 0 or 1)
            sketch=new(0,0,Shape.Circle,Radius:radius,Enabled:false,Label:"Splatoon 圖形草稿");
        else if(radiusOk&&noHitbox&&noDonut&&type==4)
        {
            float min=Scalar(e,"coneAngleMin"),max=Scalar(e,"coneAngleMax");
            // Only symmetric sectors are directly expressible without imposing a new heading.
            if(min>=-180&&max<=180&&Math.Abs(min+max)<.0001f&&max-min is >=1 and <=360)
                sketch=new(0,0,Shape.Cone,Radius:radius,Angle:max-min,Enabled:false,Label:"Splatoon 圖形草稿");
        }
        return new(name,enabled,type,ids,sketch,sketch is null?"尺寸／類型無法安全轉換，只列參考。":"可複製幾何尺寸；原始位置與條件不轉換。",layoutSafe?SplatoonNpcRule.TryDraft(e,zone,ids,sketch):null);
    }
    public static bool TryRead(Stream source,out SplatoonLayoutInventory? inventory,out string error)
    {
        inventory=null;error="格式、大小或欄位無效。";
        try
        {
            if(!source.CanRead||!source.CanSeek||source.Length<1||source.Length>MaxBytes)return false;
            var buffer=new byte[(int)source.Length];source.ReadExactly(buffer);
            if(source.ReadByte()!=-1)return false; // Changed during read, do not use.
            var offset=buffer.AsSpan().StartsWith(new byte[]{239,187,191})?3:0;
            using var json=JsonDocument.Parse(buffer.AsMemory(offset),new JsonDocumentOptions{MaxDepth=64});
            var root=json.RootElement;
            if(root.ValueKind!=JsonValueKind.Object||root.EnumerateObject().Select(p=>p.Name).Distinct(StringComparer.Ordinal).Count()!=root.EnumerateObject().Count()||
                !root.TryGetProperty("LayoutsL",out var layouts)||layouts.ValueKind!=JsonValueKind.Array||layouts.GetArrayLength()>MaxLayouts)return false;
            var result=new List<SplatoonLayoutReference>();int other=0, count=0;
            foreach(var l in layouts.EnumerateArray())
            {
                if(l.ValueKind!=JsonValueKind.Object||!l.TryGetProperty("ZoneLockH",out var zones)||zones.ValueKind!=JsonValueKind.Array||
                    zones.GetArrayLength()!=1||zones[0].ValueKind!=JsonValueKind.Number||!zones[0].TryGetUInt32(out uint zone)||!Territories.Contains(zone)||
                    !TryBool(l,"IsZoneBlacklist",out bool blacklist)||blacklist){other++;continue;}
                if(!ReadUnique(l)||!TryBool(l,"Enabled",out bool enabled)||!l.TryGetProperty("ElementsL",out var elements)||
                    elements.ValueKind!=JsonValueKind.Array||elements.GetArrayLength()>MaxElements-count)return false;
                var rows=new List<SplatoonElementReference>();
                bool layoutSafe=SplatoonNpcRule.LayoutSafe(l,elements);
                foreach(var e in elements.EnumerateArray())
                {
                    if(e.ValueKind!=JsonValueKind.Object)return false;
                    rows.Add(Element(e,zone,layoutSafe));count++;
                }
                var notes=new List<string>();
                if(!Off(l,"UseTriggers"))notes.Add("觸發");
                if(!Off(l,"Freezing"))notes.Add("凍結");
                if(!Off(l,"UseDistanceLimit"))notes.Add("距離");
                if(Number(l,"Phase",0)!=0||l.TryGetProperty("Scenes",out _))notes.Add("階段");
                if(l.TryGetProperty("Subconfigurations",out _))notes.Add("子配置");
                result.Add(new(zone,Display(l,"Group"),Display(l,"Name"),enabled,rows.AsReadOnly(),
                    notes.Count>0?"原始限制："+string.Join("／",notes)+"（均未轉換）":"原始條件仍需確認，僅列參考。"));
            }
            inventory=new(result,other);error="";return true;
        }
        catch(Exception ex) when(ex is IOException or JsonException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException or ArgumentException){return false;}
    }
}
