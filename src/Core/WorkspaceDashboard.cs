namespace XaiverDraw.Core;

public sealed record WorkspaceShortcut(int Destination,string Title,string Detail);
public sealed record ModuleSelectionStatus(int DutiesTotal,int DutiesSelected,int RulesTotal,int RulesSelected,int RulesAllowedBySwitches,bool CatalogAvailable);
public static class WorkspaceDashboard
{
    // This order is identical to the seven native top tabs (home itself has no card).
    public static readonly IReadOnlyList<WorkspaceShortcut> Shortcuts=Array.AsReadOnly(new WorkspaceShortcut[]{
        new(1,"模組","依副本、階段及個別機制選擇已驗證規則。"),
        new(2,"快速繪圖","新增讀條規則、繪製及預覽手動圖形。"),
        new(4,"即時戰場","觀察本機已載入角色、地圖及回放微調。"),
        new(3,"戰鬥記錄","篩選觀察事件、戰鬥段落及本機匯出。"),
        new(5,"圖形資料庫","查閱已觀察技能、圖形範本和分享資料。"),
        new(6,"設定與說明","調整主題、玻璃濃度及閱讀文字大小。")
    });
    // Selection is not a live trigger, phase determination, or a guarantee of drawable geometry.
    public static ModuleSelectionStatus Summarize(UltimateCatalog catalog,bool global,IEnumerable<uint> enabledDuties,Func<UltimateOptionKind,List<string>> selection)
    {
        if(catalog.Error is not null)return new(0,0,0,0,0,false);
        var duties=enabledDuties.ToHashSet();
        int dutyCount=0,total=0,selected=0,allowed=0;
        foreach(var fight in catalog.Fights)
        {
            var options=UltimatePhaseSelection.Options(fight);
            int count=UltimatePhaseSelection.Count(options,selection);
            bool master=duties.Contains(fight.Territory);
            if(master)dutyCount++;
            total+=options.Count;selected+=count;
            if(master&&global)allowed+=count;
        }
        return new(catalog.Fights.Count,dutyCount,total,selected,allowed,true);
    }
    public static string FightRecord(bool enabled,bool paused,bool dutyOnly,bool active,bool inDuty)=>
        !enabled?"未啟用":paused?"已暫停":!active?"等待遊戲資料":dutyOnly&&!inDuty?"等待副本":"已啟用觀察";
    public static string MapRecord(bool capture,bool replay,bool active)=>
        replay?"回放模式":!capture?"未錄製":active?"已啟用錄製":"等待遊戲資料";
}
