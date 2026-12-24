using System.Text.Json;
using XaiverDraw.Core;
Console.WriteLine(JsonSerializer.Serialize(GlassCatalog.Families.SelectMany(f=>new []{GlassCatalog.Resolve(f.Id,false,65),GlassCatalog.Resolve(f.Id,true,65)}),new JsonSerializerOptions{WriteIndented=true}));
