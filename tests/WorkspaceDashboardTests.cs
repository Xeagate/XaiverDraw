using XaiverDraw.Core;
public static class WorkspaceDashboardTests
{
    public static void Run(UltimateCatalog catalog,Action<bool,string> check)
    {
        check(WorkspaceDashboard.Shortcuts.Select(s=>s.Destination).SequenceEqual([1,2,4,3,5,6]),"dashboard card order matches tabs");
        check(WorkspaceDashboard.Shortcuts.All(s=>!string.IsNullOrWhiteSpace(s.Title)&&!string.IsNullOrWhiteSpace(s.Detail)),"all actual functional cards have labels and details");
        var lists=Enum.GetValues<UltimateOptionKind>().ToDictionary(k=>k,_=>new List<string>());
        List<string> Select(UltimateOptionKind k)=>lists[k];
        var empty=WorkspaceDashboard.Summarize(catalog,false,[],Select);
        check(empty==new ModuleSelectionStatus(7,0,62,0,0,true),"dashboard actual zero default, 62 visual items");
        var ucob=catalog.Fights.Single(f=>f.Code=="UCOB");
        var u=UltimatePhaseSelection.Options(ucob);
        UltimatePhaseSelection.Set(u,true,Select);
        check(WorkspaceDashboard.Summarize(catalog,false,[733u],Select)==new ModuleSelectionStatus(7,1,62,19,0,true),"master on but global off is not allowed");
        check(WorkspaceDashboard.Summarize(catalog,true,[],Select)==new ModuleSelectionStatus(7,0,62,19,0,true),"selected without master is not allowed");
        check(WorkspaceDashboard.Summarize(catalog,true,[733u,733u,99u],Select)==new ModuleSelectionStatus(7,1,62,19,19,true),"actual switches deduplicate known duty, no claim drawn");
        var fru=catalog.Fights.Single(f=>f.Code=="FRU");
        UltimatePhaseSelection.Set(UltimatePhaseSelection.Options(fru),true,Select);
        check(WorkspaceDashboard.Summarize(catalog,true,[733u],Select)==new ModuleSelectionStatus(7,1,62,33,19,true),"other fight selection not counted allowed");
        check(WorkspaceDashboard.Summarize(catalog,true,[733u,1238u],Select)==new ModuleSelectionStatus(7,2,62,33,33,true),"two selected duty switch counts");
        check(WorkspaceDashboard.FightRecord(false,true,true,true,true)=="未啟用","not recording when disabled");
        check(WorkspaceDashboard.FightRecord(true,true,true,true,true)=="已暫停","record paused");
        check(WorkspaceDashboard.FightRecord(true,false,true,false,false)=="等待遊戲資料","record no context");
        check(WorkspaceDashboard.FightRecord(true,false,true,true,false)=="等待副本","record duty gate");
        check(WorkspaceDashboard.FightRecord(true,false,false,true,false)=="已啟用觀察","record actual enabled flag");
        check(WorkspaceDashboard.MapRecord(true,true,true)=="回放模式"&&WorkspaceDashboard.MapRecord(false,false,true)=="未錄製","map replay and off");
        check(WorkspaceDashboard.MapRecord(true,false,false)=="等待遊戲資料"&&WorkspaceDashboard.MapRecord(true,false,true)=="已啟用錄製","map capture context");
    }
}
