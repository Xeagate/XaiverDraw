using Dalamud.Bindings.ImGui;
using XaiverDraw.Core;
namespace XaiverDraw;

internal sealed class SplatoonReferenceUi
{
    SplatoonLayoutInventory? inventory;string message="",search="";uint zone;
    int page,selected=-1,elementPage;
    static string ZoneName(uint z)=>z switch{733=>"絕巴哈姆特（733）",887=>"絕亞歷山大（887）",968=>"絕龍詩（968）",1238=>"絕伊甸（1238）",1363=>"絕妖星亂舞（1363）",_=>"五絕"};
    public void Draw(Action<Rule> beginSketch,Func<uint,uint[],Rule,bool> canApplyReplay,Action<uint,uint[],Rule> applyReplay,Action<Rule> saveNpcCandidate)
    {
        if(!ImGui.CollapsingHeader("Splatoon 本機五絕佈局（唯讀）"))return;
        ImGui.TextWrapped("只在你按下讀取時開啟本機 Splatoon DefaultConfig.json。只列五絕單區佈局，不讀腳本、不執行原始條件、不儲存、不上傳。原始開關只供參考，不會開啟 Xaiver 規則。");
        if(ImGui.Button("唯讀載入本機 Splatoon"))
        {
            try
            {
                var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XIVLauncher","pluginConfigs","Splatoon","DefaultConfig.json");
                using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                if(SplatoonLayoutInventory.TryRead(file,out var next,out var error)){inventory=next;page=0;selected=-1;elementPage=0;message="載入成功。";}
                else message=error+" 保留原預覽。";
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){message="無法讀取本機設定檔，保留原預覽。";}
        }
        ImGui.SameLine();if(ImGui.Button("清除佈局預覽")){inventory=null;selected=-1;page=0;elementPage=0;search="";zone=0;message="已清除。";}
        if(message.Length>0)ImGui.TextWrapped(message);
        if(inventory is not {} data)return;
        ImGui.TextWrapped($"{data.Layouts.Count} 佈局｜{data.ElementCount} 元素｜{data.SketchCount} 可複製幾何尺寸（不是已完成機制）｜{data.NpcRuleCount} NPC+讀條候選（尚未實機驗證；含原生比對 {data.NativeNpcRuleCount}／偏移 {data.OffsetRuleCount}）｜{data.ElementCount-data.NpcRuleCount} 元素不能直接轉為讀條規則｜排除其他／跨區 {data.OtherOrUnsafeLayouts}");
        foreach(var duty in SplatoonLayoutInventory.Territories)
        {
            var rows=data.Layouts.Where(l=>l.Territory==duty).ToArray();
            int count=rows.Sum(l=>l.Elements.Count),supported=rows.Sum(l=>l.Elements.Count(e=>e.NpcRule is not null));
            ImGui.TextWrapped($"{ZoneName(duty)}：{supported}/{count} 讀條候選；其餘僅參考");
        }
        if(ImGui.BeginCombo("區域##splatoon",ZoneName(zone)))
        {
            foreach(uint z in SplatoonLayoutInventory.Territories.Prepend(0u))
                if(ImGui.Selectable(ZoneName(z),zone==z)){zone=z;page=0;selected=-1;}
            ImGui.EndCombo();
        }
        if(ImGui.InputText("搜尋群組或佈局##splatoon",ref search,128)){page=0;selected=-1;}
        var filtered=data.Layouts.Select((l,i)=>(l,i)).Where(x=>(zone==0||x.l.Territory==zone)&&(x.l.Group.Contains(search,StringComparison.OrdinalIgnoreCase)||x.l.Name.Contains(search,StringComparison.OrdinalIgnoreCase))).ToArray();
        var pages=Math.Max(1,(filtered.Length+19)/20);page=Math.Clamp(page,0,pages-1);
        if(ImGui.Button("上一頁##splatoon")&&page>0)page--;ImGui.SameLine();if(ImGui.Button("下一頁##splatoon")&&page+1<pages)page++;
        ImGui.TextWrapped($"{page+1}/{pages} 頁");
        foreach(var item in filtered.Skip(page*20).Take(20))
        {
            ImGui.PushID(item.i);
            ImGui.TextUnformatted($"{ZoneName(item.l.Territory)}｜{item.l.Group}｜{item.l.Name}");
            if(ImGui.Selectable($"原始 {(item.l.SourceEnabled?"啟用":"停用")}｜{item.l.Elements.Count} 元素##layout",selected==item.i)){selected=item.i;elementPage=0;}
            ImGui.PopID();
        }
        if(selected<0||selected>=data.Layouts.Count)return;
        var layout=data.Layouts[selected];
        ImGui.Separator();ImGui.TextUnformatted(layout.Name);ImGui.TextWrapped(layout.Note);
        int ep=Math.Max(1,(layout.Elements.Count+19)/20);elementPage=Math.Clamp(elementPage,0,ep-1);
        if(ImGui.Button("上一頁##splatoon-element")&&elementPage>0)elementPage--;ImGui.SameLine();if(ImGui.Button("下一頁##splatoon-element")&&elementPage+1<ep)elementPage++;
        ImGui.TextWrapped($"元素 {elementPage+1}/{ep} 頁");
        foreach(var item in layout.Elements.Select((e,i)=>(e,i)).Skip(elementPage*20).Take(20))
        {
            ImGui.PushID(item.i);
            ImGui.TextUnformatted($"{item.e.Name}｜Type {item.e.Type}｜原始 {(item.e.SourceEnabled?"啟用":"停用")}");
            if(item.e.ObservedCastIds.Length>0)ImGui.TextWrapped("原始讀條 ID（未驗證）："+string.Join(", ",item.e.ObservedCastIds));
            ImGui.TextWrapped(item.e.Note);
            if(item.e.Sketch is {} sketch)
            {
                if(ImGui.Button("複製尺寸到手動畫布草稿"))beginSketch(sketch);
                if(canApplyReplay(layout.Territory,item.e.ObservedCastIds,sketch)&&ImGui.Button("套用尺寸到相符回放草稿"))
                    applyReplay(layout.Territory,item.e.ObservedCastIds,sketch);
            }
            if(item.e.NpcRule is {} candidate)
            {
                ImGui.TextWrapped(candidate.RequiredNativeNpcId!=0?$"原生 NPC ID {candidate.RequiredNativeNpcId}＋讀條 {candidate.Action}；另存需相符的本機錄製。":$"本機限定 NPC 名稱 ID {candidate.RequiredNpcNameId}＋讀條 {candidate.Action}；尚未核對戰鬥。");
                if(candidate.HasNpcOffset)ImGui.TextWrapped($"原圖偏移 X {candidate.NpcOffX:F1}／水平 Y {candidate.NpcOffY:F1}／高度 Z {candidate.NpcOffZ:F1}，旋轉 {candidate.NpcExtraRadians:F3} 弧度；可在回放微調。");
                if(ImGui.Button("另存停用的 NPC 讀條規則"))ImGui.OpenPopup("確認本機規則");
                if(ImGui.BeginPopupModal("確認本機規則"))
                {
                    ImGui.TextWrapped("只新增本機停用規則；請先用回放核對再啟用。不匯入原始腳本、顏色或其他條件。");
                    if(ImGui.Button("確認另存")){saveNpcCandidate(candidate);ImGui.CloseCurrentPopup();}
                    ImGui.SameLine();if(ImGui.Button("取消"))ImGui.CloseCurrentPopup();
                    ImGui.EndPopup();
                }
            }
            ImGui.PopID();
        }
    }
}
