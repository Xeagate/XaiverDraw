using System.Globalization;
using System.Text;
using System.Text.Json;

namespace XaiverDraw.Core;

// Evidence records deliberately have no Rule conversion, activation, geometry or trigger semantics.
public sealed record CatalogEvidenceRow(uint Territory,int Kind,uint Id,string Name,uint Icon);
public sealed record CatalogEvidence(int Version,IReadOnlyList<CatalogEvidenceRow> Rows,int DuplicateCount)
{
    public static readonly int MaxBytes=8*1024*1024, MaxZones=1024, MaxRows=50_000, PageSize=100;
    public static bool TryImport(string? json,out CatalogEvidence? catalog,out string error)
    {
        catalog=null;error="格式不符或超出安全限制。";
        if(string.IsNullOrWhiteSpace(json)||json.Length>MaxBytes||Encoding.UTF8.GetByteCount(json)>MaxBytes)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=8});
            var root=doc.RootElement;
            if(!Exact(root,"Version","Zones")||!root.GetProperty("Version").TryGetInt32(out int version)||version!=1)return false;
            var zones=root.GetProperty("Zones");
            if(zones.ValueKind!=JsonValueKind.Array||zones.GetArrayLength()>MaxZones)return false;
            var rows=new Dictionary<(uint,int,uint),CatalogEvidenceRow>();
            int count=0,duplicates=0;
            foreach(var zone in zones.EnumerateArray())
            {
                if(!Exact(zone,"Territory","Entries")||!zone.GetProperty("Territory").TryGetUInt32(out uint territory))return false;
                var entries=zone.GetProperty("Entries");
                if(entries.ValueKind!=JsonValueKind.Array||entries.GetArrayLength()>MaxRows-count)return false;
                foreach(var entry in entries.EnumerateArray())
                {
                    count++;
                    if(!Exact(entry,"Kind","Id","Name","Icon")||!entry.GetProperty("Kind").TryGetInt32(out int kind)||
                        kind<0||kind>3||!entry.GetProperty("Id").TryGetUInt32(out uint id)||id==0||!entry.GetProperty("Icon").TryGetUInt32(out uint icon)||
                        entry.GetProperty("Name").ValueKind!=JsonValueKind.String)return false;
                    var name=entry.GetProperty("Name").GetString()!;
                    // Reject control/display-direction overrides and very long text; names are displayed only.
                    if(name.Length>512||name.Any(c=>char.IsControl(c)||c is '\u202A' or '\u202B' or '\u202C' or '\u202D' or '\u202E' or '\u2066' or '\u2067' or '\u2068' or '\u2069'))return false;
                    var row=new CatalogEvidenceRow(territory,kind,id,name,icon);
                    if(rows.TryGetValue((territory,kind,id),out var prior))
                    {
                        if(prior==row){duplicates++;continue;}
                        error="相同區域、種類及 ID 有互相矛盾的資料，未匯入。";return false;
                    }
                    rows.Add((territory,kind,id),row);
                }
            }
            catalog=new(version,Array.AsReadOnly(rows.Values.OrderBy(r=>r.Territory).ThenBy(r=>r.Kind).ThenBy(r=>r.Id).ToArray()),duplicates);
            error="";return true;
        }
        catch(Exception ex) when(ex is JsonException or InvalidOperationException or ArgumentException or FormatException or OverflowException){return false;}
    }
    static bool Exact(JsonElement obj,params string[] names)
    {
        if(obj.ValueKind!=JsonValueKind.Object)return false;
        var seen=new HashSet<string>(StringComparer.Ordinal);
        return obj.EnumerateObject().All(p=>names.Contains(p.Name,StringComparer.Ordinal)&&seen.Add(p.Name))&&seen.Count==names.Length;
    }
    public IEnumerable<CatalogEvidenceRow> Filter(uint? territory,string? query)
    {
        string q=(query??"").Trim();
        return Rows.Where(r=>(territory is null||r.Territory==territory)&&
            (q.Length==0||r.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||r.Id.ToString(CultureInfo.InvariantCulture)==q||
             r.Kind.ToString(CultureInfo.InvariantCulture)==q||r.Icon.ToString(CultureInfo.InvariantCulture)==q));
    }
}
