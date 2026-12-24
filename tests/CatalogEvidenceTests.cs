using System.Text.Json;
using XaiverDraw.Core;
internal static class CatalogEvidenceTests
{
    public static void Run(Action<bool,string> check)
    {
        const string r="""{"Kind":0,"Id":123,"Name":"絕巴哈技能 %s","Icon":0}""";
        const string r2="""{"Kind":3,"Id":123,"Name":"不同種類","Icon":229999}""";
        string Doc(string entries,string ver="1",string zone="733")=>"{\"Version\":"+ver+",\"Zones\":[{\"Territory\":"+zone+",\"Entries\":["+entries+"]}]}";
        bool Valid(string? s)=>CatalogEvidence.TryImport(s,out _,out _);
        check(CatalogEvidence.TryImport(Doc(r+","+r+","+r2),out var c,out _)&&c!.Rows.Count==2&&c.DuplicateCount==1,"external evidence exact duplicate and different kind");
        check(c!.Rows[0].Name=="絕巴哈技能 %s"&&c.Rows[0].Territory==733&&c.Rows[0].Kind==0&&c.Rows[0].Id==123&&c.Rows[0].Icon==0,"raw external fields preserved");
        check(c.Filter(733,"巴哈").Count()==1&&c.Filter(734,"").Count()==0&&c.Filter(null,"123").Count()==2&&c.Filter(null,"229999").Count()==1,"evidence zone/name/id/icon filter");
        check(!Valid(Doc(r+","+r.Replace("絕巴哈技能 %s","另一名字"))),"conflicting identity rejected");
        check(!Valid(Doc(r,"2"))&&!Valid(Doc(r,"0"))&&!Valid(Doc(r,"\"1\"")),"unsupported or invalid version");
        check(!Valid(Doc(r.Replace("\"Kind\":0","\"Kind\":4")))&&!Valid(Doc(r.Replace("\"Kind\":0","\"Kind\":-1"))),"raw kind unknown values rejected, no guessed schema");
        check(!Valid(Doc(r.Replace("\"Id\":123","\"Id\":0")))&&!Valid(Doc(r.Replace("\"Id\":123","\"Id\":-1"))),"invalid ID");
        check(!Valid(Doc(r.Replace("\"Icon\":0","\"Icon\":-1")))&&!Valid(Doc(r,"1","-1")),"invalid icon or territory");
        check(!Valid(Doc(r.Replace("\"Icon\":0","\"Icon\":0,\"Shape\":\"Circle\""))),"geometry fields rejected");
        check(!Valid(Doc(r.Replace("\"Icon\":0","\"Icon\":0,\"Id\":123"))),"duplicate field rejected");
        check(!Valid(Doc(r.Replace("\"Icon\":0","\"Enabled\":true"))),"missing or executable field rejected");
        check(!Valid(Doc(r.Replace("絕巴哈技能 %s","\\u0001")))&&!Valid(Doc(r.Replace("絕巴哈技能 %s","\\u202E"))),"control/bidi override rejected");
        check(!Valid(Doc(r.Replace("絕巴哈技能 %s",new string('a',513)))),"name bound");
        check(!Valid(null)&&!Valid("")&&!Valid("[]")&&!Valid("{bad"),"malformed input");
        check(!Valid(new string(' ',CatalogEvidence.MaxBytes+1)),"byte bound");
        check(!Valid("{\"Version\":1,\"Zones\":["+string.Join(',',Enumerable.Repeat("{\"Territory\":1,\"Entries\":[]}",CatalogEvidence.MaxZones+1))+"]}"),"zone bound");
        check(!Valid(Doc(string.Join(',',Enumerable.Repeat(r,CatalogEvidence.MaxRows+1)))),"raw row count bound before dedup");
        var full=JsonSerializer.Serialize(new{Version=1,Zones=Enumerable.Range(1,317).Select(i=>new{Territory=i,Entries=Enumerable.Range(1,i==1?109:43).Select(j=>new{Kind=j%4,Id=j,Name=$"區域{i} 記錄{j}",Icon=j%2==0?0:222})})});
        check(CatalogEvidence.TryImport(full,out var sample,out _)&&sample!.Rows.Count==13697&&sample.Rows.Select(row=>row.Territory).Distinct().Count()==317,"synthetic shape and actual-size 13697 entries /317 zones");
        check(CatalogEvidence.PageSize==100&&sample!.Filter(1,"").Skip(100).Count()==9,"bounded page");
        check(typeof(CatalogEvidenceRow).GetProperties().Select(p=>p.Name).Order().SequenceEqual(new[]{"Icon","Id","Kind","Name","Territory"}),"evidence contains no geometry/activation");
    }
}
