using System.Text.Json;

namespace XaiverDraw.Core;
public sealed record UltimatePhase(string Name,IReadOnlyList<Rule> Rules);
public sealed record UltimateFight(string Code,uint Territory,string Name,IReadOnlyList<UltimatePhase> Phases)
{
    public IEnumerable<Rule> Rules=>Phases.SelectMany(p=>p.Rules);
}
public sealed class UltimateCatalog
{
    public static readonly (string Code,uint Territory,string Name,int Count)[] Expected=
    [
        ("DMU",1363,"絕妖星亂舞",2),("FRU",1238,"絕伊甸",6),("DSR",968,"絕龍詩",2),
        ("TOP",1122,"絕歐米茄",2),("TEA",887,"絕亞歷山大",1),("UWU",777,"絕神兵",1),("UCOB",733,"絕巴哈姆特",1)
    ];
    public static readonly IReadOnlySet<(uint Territory,uint Action)> Partial = new HashSet<(uint,uint)>{(1363,47927),(887,18513),(733,9968)};
    public IReadOnlyList<UltimateFight> Fights {get;}
    public string? Error {get;}
    UltimateCatalog(IReadOnlyList<UltimateFight> fights,string? error=null){Fights=fights;Error=error;}
    public static string Key(Rule r)=>$"{r.Territory}:{r.Action}";
    public IEnumerable<Rule> Active(uint territory,bool global,IEnumerable<uint> duties,IEnumerable<string> enabled)
    {
        if(!global||Error is not null||!duties.Contains(territory))return [];
        var keys=enabled.ToHashSet(StringComparer.Ordinal);
        return Fights.Where(f=>f.Territory==territory).SelectMany(f=>f.Rules).Where(r=>keys.Contains(Key(r))).Select(r=>r with{Enabled=true});
    }
    public static UltimateCatalog Load()
    {
        string Read(string name)
        {
            using var stream=typeof(UltimateCatalog).Assembly.GetManifestResourceStream("UltimatePack."+name)??throw new InvalidDataException("pack resource missing");
            using var reader=new StreamReader(stream);return reader.ReadToEnd();
        }
        try
        {
            using var index=JsonDocument.Parse(Read("index.json"));
            var root=index.RootElement;
            if(root.GetProperty("format").GetString()!="xaiver-draw-ultimate-evidence-v1" || root.GetProperty("runtimeSchema").GetInt32()!=1 || root.GetProperty("defaultEnabled").GetBoolean())
                throw new InvalidDataException("pack schema");
            var rows=root.GetProperty("modules").EnumerateArray().ToArray();
            if(rows.Length!=Expected.Length)throw new InvalidDataException("pack count");
            var result=new List<UltimateFight>();
            foreach(var exp in Expected)
            {
                var row=rows.Single(x=>x.GetProperty("territory").GetUInt32()==exp.Territory);
                if(row.GetProperty("fight").GetString()!=exp.Name || row.GetProperty("rules").GetInt32()!=exp.Count ||
                    row.GetProperty("file").GetString()!=$"modules/{exp.Code}.json")throw new InvalidDataException("pack identity");
                if(!ModuleLibrary.TryImport(Read(exp.Code+".json"),out var parsed)||parsed is null ||
                    parsed.Territory!=exp.Territory || parsed.Name!=exp.Name || parsed.Rules.Length!=exp.Count ||
                    parsed.Rules.Any(r=>r.Enabled || r.Anchor!=Anchor.Caster || r.Shape is not (Shape.Circle or Shape.Ring) || r.Delay!=0||r.Duration!=0||r.Heading!=0)
                    || parsed.Rules.Select(r=>r.Action).Distinct().Count()!=exp.Count)throw new InvalidDataException("pack rules");
                var phases=new List<UltimatePhase>();
                foreach(var p in row.GetProperty("phaseCounts").EnumerateArray())
                {
                    var phase=p.GetProperty("phase").GetString()??throw new InvalidDataException("phase");
                    var rules=parsed.Rules.Where(r=>r.Label.StartsWith(phase+"｜",StringComparison.Ordinal)).ToArray();
                    if(rules.Length!=p.GetProperty("count").GetInt32() || phases.Any(x=>x.Name==phase))throw new InvalidDataException("phase count");
                    phases.Add(new(phase,rules));
                }
                if(phases.Sum(p=>p.Rules.Count)!=parsed.Rules.Length)throw new InvalidDataException("unassigned rule");
                result.Add(new(exp.Code,exp.Territory,exp.Name,phases));
            }
            if(result.SelectMany(f=>f.Rules).Count()!=15 || !Partial.All(p=>result.SelectMany(f=>f.Rules).Any(r=>(r.Territory,r.Action)==p)))throw new InvalidDataException("pack total");
            return new(result);
        }
        catch(Exception){return new([],"絕本資料包完整性檢查失敗，所有內建規則皆停用。");}
    }
}
