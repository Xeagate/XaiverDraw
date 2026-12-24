using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using XaiverDraw.Core;

namespace XaiverDraw;
public sealed class Config : IPluginConfiguration
{
    public int Version { get; set; } = 2;
    public List<ModuleKey> DisabledModules { get; set; }=[];
    public bool Enabled { get; set; }
    public List<Rule> Rules { get; set; } = [];
    public List<ManualShape> Manual { get; set; } = [];
    public float Zoom { get; set; } = 4;
}
public sealed class Plugin : IDalamudPlugin
{
    readonly IDalamudPluginInterface pi;
    readonly IClientState client;
    readonly IObjectTable objects;
    readonly IGameGui gui;
    readonly ICommandManager commands;
    readonly ICondition condition;
    readonly Config config;
    readonly ObservationBuffer observation=new();
    readonly RuleFrames frames=new();
    readonly System.Diagnostics.Stopwatch elapsed=System.Diagnostics.Stopwatch.StartNew();
    bool window, preview, manualWorld, record, disposed, toRules, manualDraftActive, quickManual;
    string moduleName="自訂",shareText="";
    int anchorType;
    float fixedX,fixedY,fixedZ,ruleHeading,delay,duration;
    Vector4 color=new(1,.64f,.4f,1);
    ModuleKey? shareModule;
    Rule ruleDraft=new(0,0,Shape.Circle);
    ManualShape manualDraft=new("",new(0,0,Shape.Circle));
    int territory, action, shape, editRule=-1, editManual=-1;
    float radius=10, inner=5, angle=90, width=6, length=15, dx, dz, heading;
    string label="", message="";
    ulong selected;
    static readonly string[] Shapes=["圓形","圓環","扇形","長方形","線段","塔形標記","雷射示意","擊退方向示意"];
    static readonly string[] Anchors=["施法者","自己","已觀察讀條目標","固定世界座標"];
    const uint RuleColor=0xFF67A4FF, PreviewColor=0xFFE4D77A, ManualColor=0xFFFFA875;
    public Plugin(IDalamudPluginInterface pi, IClientState client, IObjectTable objects, IGameGui gui, ICommandManager commands, ICondition condition)
    {
        this.pi=pi; this.client=client; this.objects=objects; this.gui=gui; this.commands=commands; this.condition=condition;
        config=pi.GetPluginConfig() as Config ?? new();
        var oldVersion=config.Version;
        config.Version=2;
        config.DisabledModules=(config.DisabledModules??[]).Where(k=>k is not null && k.Territory>0 && k.Name is {Length:>0 and <=48}).Distinct().Take(256).ToList();
        config.Rules=(config.Rules ?? []).Where(r=>r is not null).Select(r=>oldVersion<2?r with{Module="自訂",Label=r.Label??"",Color=RuleColor}:r).Where(r=>r.Valid).Take(DrawEngine.MaxRules).Distinct().ToList();
        config.Manual=(config.Manual ?? []).Where(s=>s is not null && s.Valid).Select(s=>oldVersion<2?s with{Geometry=s.Geometry with{Color=ManualColor}}:s).Take(Arena.MaxManual).ToList();
        config.Zoom=float.IsFinite(config.Zoom)?Math.Clamp(config.Zoom,1,12):4;
        commands.AddHandler("/xaiverdraw",new CommandInfo((_,_)=>Open()){HelpMessage="開啟 Xaiver Draw 機制工作台"});
        pi.UiBuilder.Draw+=Draw;
        pi.UiBuilder.OpenConfigUi+=Open;
        pi.UiBuilder.OpenMainUi+=Open;
        client.TerritoryChanged+=TerritoryChanged;
    }
    void TerritoryChanged(uint _) { preview=false;manualWorld=false;selected=0;frames.Reset(); }
    void Open() { if (!disposed) window=true; }
    static string CleanLabel(string? s) => string.IsNullOrWhiteSpace(s)?"未命名":s.Trim()[..Math.Min(48,s.Trim().Length)];
    Rule Draft()=>new((uint)Math.Max(0,territory),(uint)Math.Max(0,action),(Shape)shape,radius,inner,angle,width,length,true,CleanLabel(label),CleanLabel(moduleName),ImGui.ColorConvertFloat4ToU32(color),(Anchor)anchorType,fixedX,fixedY,fixedZ,ruleHeading,delay,duration);
    ManualShape ManualDraft()=>new(CleanLabel(label),Draft(),dx,dz,heading);
    void Draw()
    {
        if(disposed) return;
        var local=objects.LocalPlayer;
        bool active=client.IsLoggedIn && !client.IsPvP && local is not null && !local.IsDead &&
            !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51] &&
            !condition[ConditionFlag.WatchingCutscene] && !condition[ConditionFlag.WatchingCutscene78];
        var actors=new List<Cast>();
        var idle=new List<Cast>();
        if(active && (window || config.Enabled)) foreach(var obj in objects)
        {
            if(obj is not IBattleNpc npc || (npc.StatusFlags & StatusFlags.Hostile) == 0 || npc.IsDead) continue;
            var list=npc.IsCasting?actors:idle;
            if(list.Count>=DrawEngine.MaxActors) continue;
            var target=npc.IsCasting && npc.CastTargetObjectId!=0?objects.SearchById(npc.CastTargetObjectId):null;
            list.Add(new(client.TerritoryType,npc.CastActionId,npc.GameObjectId,true,npc.IsCasting,
                npc.CastActionType==(byte)FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action,npc.Position,npc.Rotation,npc.CurrentCastTime,npc.TotalCastTime,target?.Position,target?.Rotation));
            if(actors.Count>=DrawEngine.MaxActors) break;
        }
        actors.AddRange(idle.Take(DrawEngine.MaxActors-actors.Count));
        observation.Update(active && window && record,client.TerritoryType,actors,DateTimeOffset.Now);
        var center=active?local!.Position:Vector3.Zero;
        var facing=active?local!.Rotation:0;
        var anchor=actors.Find(a=>a.ObjectId==selected);
        if(selected!=0 && anchor is null) selected=0;
        var manualCenter=anchor?.Center??center;
        var manualFacing=anchor?.Facing??facing;
        var enabledRules=config.Rules.Where(r=>!config.DisabledModules.Contains(new(r.Territory,r.Module)));
        var ruleLines=frames.Draw(active && config.Enabled,client.TerritoryType,enabledRules,actors,center,facing,elapsed.Elapsed.TotalSeconds);
        var manualLines=ManualLines(config.Manual,manualCenter,manualFacing);
        var draftLines=preview?ManualLines([manualDraftActive?ManualDraft():manualDraft],manualCenter,manualFacing):[];
        if(window) DrawSettings(active,center,actors,ruleLines,manualLines,draftLines);
        if(!window) {preview=false;manualWorld=false;}
        if(!active) manualWorld=false;
        if(!window) record=false;
        if(!active) return;
        WorldLines(ruleLines);
        if(window && manualWorld) WorldLines(manualLines);
        if(window && preview) WorldLines(draftLines);
    }
    static IReadOnlyList<StyledSegment> ManualLines(IEnumerable<ManualShape> shapes,Vector3 center,float facing)
    {
        var result=new List<StyledSegment>();
        foreach(var s in shapes.Take(Arena.MaxManual))
        { var lines=Arena.ManualFrame(true,[s],center,facing);if(result.Count+lines.Count<=DrawEngine.MaxSegments)result.AddRange(lines.Select(l=>new StyledSegment(l,s.Geometry.Color))); }
        return result;
    }
    void WorldLines(IReadOnlyList<StyledSegment> lines)
    {
        var draw=ImGui.GetBackgroundDrawList();
        foreach(var l in lines)
        {
            if(gui.WorldToScreen(l.Segment.A,out var a) && gui.WorldToScreen(l.Segment.B,out var b) &&
                float.IsFinite(a.X) && float.IsFinite(a.Y) && float.IsFinite(b.X) && float.IsFinite(b.Y))
                draw.AddLine(a,b,l.Color,2.5f);
        }
    }
    void DrawSettings(bool active,Vector3 center,List<Cast> actors,IReadOnlyList<StyledSegment> rules,IReadOnlyList<StyledSegment> manual,IReadOnlyList<StyledSegment> draft)
    {
        ImGui.SetNextWindowSize(new Vector2(850,700),ImGuiCond.FirstUseEver);
        if(ImGui.Begin("Xaiver Draw｜機制工作台",ref window))
        {
            ImGui.TextColored(new Vector4(.65f,.9f,1,1),"Xaiver Draw  •  視覺化工作台");
            ImGui.TextWrapped("輪廓是自訂預覽，不是正式傷害判定；無自動操作。");
            bool enabled=config.Enabled;
            if(ImGui.Checkbox("啟用讀條規則",ref enabled)){config.Enabled=enabled;Save();}
            ImGui.SameLine(); ImGui.Text(active?$"區域 ID：{client.TerritoryType}　敵方 NPC：{actors.Count}":"未連線／轉區：離線設計預覽");
            ImGui.Separator();
            if(ImGui.Button("設定與說明"))ImGui.OpenPopup("設定");
            if(ImGui.BeginPopupModal("設定")){DrawHelp();if(ImGui.Button("關閉"))ImGui.CloseCurrentPopup();ImGui.EndPopup();}
            if(ImGui.BeginTabBar("工作台"))
            {
                if(ImGui.BeginTabItem("模組 Modules")) { DrawModules(); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("快速繪圖 Quick Draw",toRules?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None))
                {
                    toRules=false;
                    if(ImGui.RadioButton("讀條規則",!quickManual))quickManual=false;ImGui.SameLine();
                    if(ImGui.RadioButton("手動圖形",quickManual))quickManual=true;
                    ActivateDraft(quickManual);
                    if(quickManual)DrawManual();else DrawRules();
                    ImGui.EndTabItem();
                }
                if(ImGui.BeginTabItem("即時戰場 Live Map")) { DrawMap(active,center,actors,rules,manual,draft); DrawActors(actors); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("戰鬥記錄 Fight Log")) { DrawObservations(); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("圖形資料庫 Library")) { DrawLibrary(); ImGui.EndTabItem(); }
                ImGui.EndTabBar();
            }
            ImGui.TextColored(new Vector4(1,.85f,.48f,1),message);
        }
        ImGui.End();
    }
    void DrawMap(bool active,Vector3 center,List<Cast> actors,IReadOnlyList<StyledSegment> rules,IReadOnlyList<StyledSegment> manual,IReadOnlyList<StyledSegment> draft)
    {
        float zoom=config.Zoom;
        if(ImGui.SliderFloat("縮放（像素／距離）",ref zoom,1,12,"%.1f")) {config.Zoom=zoom;Save();}
        ImGui.SameLine(); if(ImGui.Button("重設")){config.Zoom=4;Save();}
        ImGui.TextWrapped("上方為 -Z（固定方向），中央為自己。示意座標，不含地形、牆壁或安全區判定。");
        var size=new Vector2(Math.Max(160,ImGui.GetContentRegionAvail().X),320);
        var pos=ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##arena",size);
        var dl=ImGui.GetWindowDrawList(); var end=pos+size; var mid=pos+size/2;
        dl.AddRectFilled(pos,end,0xFF202025);
        dl.PushClipRect(pos,end,true);
        for(float i=-100;i<=100;i+=10) {
            dl.AddLine(mid+new Vector2(i*zoom,-100*zoom),mid+new Vector2(i*zoom,100*zoom),0xFF383840,1);
            dl.AddLine(mid+new Vector2(-100*zoom,i*zoom),mid+new Vector2(100*zoom,i*zoom),0xFF383840,1);
        }
        void Lines(IReadOnlyList<StyledSegment> lines) {
            foreach(var l in lines) dl.AddLine(Arena.MapPoint(l.Segment.A,center,mid,zoom),Arena.MapPoint(l.Segment.B,center,mid,zoom),l.Color,2);
        }
        Lines(rules); Lines(manual); Lines(draft);
        dl.AddCircleFilled(mid,5,0xFFB1F6A8,20);
        foreach(var actor in actors.Where(a=>DrawEngine.IsFinite(a.Center)))
        {
            var p=Arena.MapPoint(actor.Center,center,mid,zoom);
            if(p.X<pos.X || p.X>end.X || p.Y<pos.Y || p.Y>end.Y) continue;
            dl.AddCircleFilled(p,actor.ObjectId==selected?7:4,actor.Casting?0xFF678FFF:0xFFC4B4AE,20);
            if(actor.ObjectId==selected) dl.AddCircle(p,10,0xFFFFFFFF,20,1.5f);
        }
        dl.PopClipRect();
        ImGui.Text("圖形顏色與透明度由各自設定決定。");
    }
    void DrawActors(List<Cast> actors)
    {
        if(ImGui.Button("回到自己")) selected=0;
        ImGui.Text("選擇觀察對象（僅畫布，不改變遊戲目標）");
        foreach(var a in actors)
        {
            ImGui.PushID(a.ObjectId.ToString());
            if(ImGui.Selectable($"NPC {a.ObjectId:X}　{(a.Casting?$"讀條 {a.Action}　{Math.Max(0,a.Total-a.Current):F1} 秒":"未讀條")}",selected==a.ObjectId)) selected=a.ObjectId;
            if(a.Casting && a.NativeAction && a.Action>0) { ImGui.SameLine(); if(ImGui.SmallButton("帶入規則")) Populate(a.Territory,a.Action); }
            ImGui.PopID();
        }
    }
    void Populate(uint t,uint a) { quickManual=false;ActivateDraft(false); territory=(int)Math.Min(t,int.MaxValue);action=(int)Math.Min(a,int.MaxValue);editRule=-1;label=$"技能 {a}";toRules=true;message="已帶入規則草稿，確認形狀和尺寸後手動儲存。"; }
    void ActivateDraft(bool manual)
    {
        if(manualDraftActive==manual) return;
        if(manualDraftActive) manualDraft=ManualDraft(); else ruleDraft=Draft();
        manualDraftActive=manual;
        if(manual) { Load(manualDraft.Geometry);label=manualDraft.Label;dx=manualDraft.OffsetX;dz=manualDraft.OffsetZ;heading=manualDraft.Heading; }
        else Load(ruleDraft);
    }
    void ShapeInputs()
    {
        ImGui.InputText("標籤",ref label,128);
        ImGui.Combo("形狀",ref shape,Shapes,Shapes.Length);
        if(shape is 0 or 1 or 2 or 5 or 7) ImGui.InputFloat("外半徑（遊戲距離）",ref radius);
        if(shape==1) ImGui.InputFloat("內半徑",ref inner);
        if(shape==2) ImGui.InputFloat("扇形角度",ref angle);
        if(shape is 3 or 6) ImGui.InputFloat("寬度",ref width);
        if(shape is 3 or 4 or 6 or 7) ImGui.InputFloat("向前長度",ref length);
        ImGui.ColorEdit4("顏色與透明度",ref color);
    }
    void Load(Rule r)
    {
        territory=(int)r.Territory;action=(int)r.Action;shape=(int)r.Shape;radius=r.Radius;inner=r.Inner;
        angle=r.Angle;width=r.Width;length=r.Length;label=r.Label??"";moduleName=r.Module;
        color=ImGui.ColorConvertU32ToFloat4(r.Color);anchorType=(int)r.Anchor;fixedX=r.FixedX;fixedY=r.FixedY;fixedZ=r.FixedZ;ruleHeading=r.Heading;delay=r.Delay;duration=r.Duration;
    }
    void DrawManual()
    {
        ImGui.TextWrapped("可同時建立多個圖形；與讀條規則獨立。預覽與遊戲輪廓只在本視窗開啟時顯示。");
        ShapeInputs();
        ImGui.InputFloat("X 位移",ref dx);ImGui.InputFloat("Z 位移",ref dz);ImGui.InputFloat("旋轉角度",ref heading);
        ImGui.Checkbox("顯示草稿預覽",ref preview);ImGui.Checkbox("在遊戲畫面也顯示手動圖形",ref manualWorld);
        if(ImGui.Button(editManual>=0?"儲存編輯":"新增手動圖形"))
        {
            var s=ManualDraft();
            if(!s.Valid) message="尺寸或位移無效。";
            else if(editManual>=0 && editManual<config.Manual.Count){config.Manual[editManual]=s;editManual=-1;Save();message="已更新。";}
            else if(config.Manual.Count<Arena.MaxManual){config.Manual.Add(s);Save();message="已新增。";}
            else message="已達手動圖形上限。";
        }
        ImGui.SameLine(); if(ImGui.Button("新增草稿")){editManual=-1;label="";message="可繼續建立圖形。";}
        ImGui.SameLine();if(ImGui.Button("清空手動圖形")){ImGui.OpenPopup("確認清空");}
        if(ImGui.BeginPopupModal("確認清空")) {
            ImGui.Text("只清除手動圖形，保留讀條規則。");
            if(ImGui.Button("確定清空")){config.Manual.Clear();editManual=-1;Save();ImGui.CloseCurrentPopup();}
            ImGui.SameLine();if(ImGui.Button("取消"))ImGui.CloseCurrentPopup();ImGui.EndPopup();
        }
        ImGui.Separator();
        int remove=-1;
        for(int i=0;i<config.Manual.Count;i++)
        {
            var s=config.Manual[i];ImGui.PushID(i);
            bool enabled=s.Enabled;if(ImGui.Checkbox("##manual",ref enabled)){config.Manual[i]=s with{Enabled=enabled};Save();}
            ImGui.SameLine();ImGui.Text($"{CleanLabel(s.Label)}　{Shapes[(int)s.Geometry.Shape]}");
            ImGui.SameLine();if(ImGui.SmallButton("編輯")){editManual=i;Load(s.Geometry);label=s.Label;dx=s.OffsetX;dz=s.OffsetZ;heading=s.Heading;}
            ImGui.SameLine();if(ImGui.SmallButton("刪除"))remove=i;ImGui.PopID();
        }
        if(remove>=0){config.Manual.RemoveAt(remove);editManual=-1;Save();}
    }
    void DrawRules()
    {
        if(ImGui.Button("帶入目前區域"))territory=(int)Math.Min(client.TerritoryType,int.MaxValue);
        ImGui.InputInt("區域 ID",ref territory);ImGui.InputText("模組名稱",ref moduleName,128);ImGui.InputInt("敵方技能 ID",ref action);ShapeInputs();
        ImGui.Combo("定位方式",ref anchorType,Anchors,Anchors.Length);
        if(anchorType==3){ImGui.InputFloat("固定 X",ref fixedX);ImGui.InputFloat("固定 Y",ref fixedY);ImGui.InputFloat("固定 Z",ref fixedZ);}
        ImGui.InputFloat("朝向偏移（度）",ref ruleHeading);ImGui.InputFloat("觀察後延遲（秒）",ref delay);ImGui.InputFloat("顯示時間（0＝讀條中）",ref duration);
        ImGui.TextWrapped("延遲與時間以首次觀察到讀條為起點，位置保留首次觀察座標，不是命中時刻。");
        if(ImGui.Button(editRule>=0?"儲存規則編輯":"新增規則"))
        {
            var r=Draft();
            if(!r.Valid)message="區域、技能或幾何無效。";
            else if(config.Rules.Where((v,i)=>i!=editRule).Count(v=>v.Territory==r.Territory && v.Action==r.Action)>=8)message="每個區域技能最多八種圖形。";
            else if(editRule>=0 && editRule<config.Rules.Count){config.Rules[editRule]=r with{Enabled=config.Rules[editRule].Enabled};editRule=-1;Save();message="已更新。";}
            else if(config.Rules.Count<DrawEngine.MaxRules){config.Rules.Add(r);Save();message="已新增。";}
            else message="規則已達上限。";
        }
        ImGui.SameLine();if(ImGui.Button("新增草稿")){editRule=-1;label="";}
        ImGui.Separator();ImGui.Text($"規則：{config.Rules.Count}／{DrawEngine.MaxRules}");
        int remove=-1;
        for(int i=0;i<config.Rules.Count;i++)
        {
            var r=config.Rules[i];ImGui.PushID(i);
            bool enabled=r.Enabled;if(ImGui.Checkbox("##rule",ref enabled)){config.Rules[i]=r with{Enabled=enabled};Save();}
            ImGui.SameLine();ImGui.Text($"{CleanLabel(r.Label)}　{r.Territory} / {r.Action}　{Shapes[(int)r.Shape]}");
            ImGui.SameLine();if(ImGui.SmallButton("編輯")){editRule=i;Load(r);}
            ImGui.SameLine();if(ImGui.SmallButton("刪除"))remove=i;ImGui.PopID();
        }
        if(remove>=0){config.Rules.RemoveAt(remove);editRule=-1;Save();}
    }
    void DrawObservations()
    {
        ImGui.TextWrapped("預設不記錄。啟用後僅在工作台開啟時，將敵方有效讀條記錄在記憶體（最多128筆）；不讀人物名稱、不寫檔、不傳送。");
        ImGui.Checkbox("開始觀察本機敵方讀條",ref record);
        ImGui.SameLine();if(ImGui.Button("清空記錄"))observation.Clear();
        foreach(var o in observation.Items.Reverse())
        {
            ImGui.PushID($"{o.Caster:X}-{o.Time.Ticks}-{o.Action}");
            ImGui.Text($"{o.Time:HH:mm:ss}　區域 {o.Territory}　技能 {o.Action}　NPC {o.Caster:X}");
            ImGui.SameLine();if(ImGui.SmallButton("帶入規則"))Populate(o.Territory,o.Action);ImGui.PopID();
        }
    }
    void DrawModules()
    {
        ImGui.TextWrapped("模組依區域和名稱分組。原有規則保留在自訂模組；沒有內建副本技能 ID。");
        foreach(var group in config.Rules.GroupBy(r=>new ModuleKey(r.Territory,r.Module)).ToArray())
        {
            var key=group.Key;ImGui.PushID($"{key.Territory}/{key.Name}");
            bool enabled=!config.DisabledModules.Contains(key);
            if(ImGui.Checkbox("##module",ref enabled)){if(enabled)config.DisabledModules.Remove(key);else config.DisabledModules.Add(key);Save();}
            ImGui.SameLine();ImGui.Text($"{key.Territory}｜{key.Name}　{group.Count()} 條");
            ImGui.SameLine();if(ImGui.SmallButton("分享")){shareModule=key;message="已選擇模組，請在資料庫產生分享 JSON。";}
            foreach(var r in group)
            {
                int i=config.Rules.IndexOf(r);ImGui.PushID(i);
                bool on=r.Enabled;if(ImGui.Checkbox("##rule",ref on)){config.Rules[i]=r with{Enabled=on};Save();}
                ImGui.SameLine();ImGui.Text($"技能 {r.Action}　{CleanLabel(r.Label)}");
                ImGui.SameLine();if(ImGui.SmallButton("編輯")){quickManual=false;ActivateDraft(false);editRule=i;Load(r);toRules=true;}
                ImGui.PopID();
            }
            ImGui.PopID();
        }
    }
    void DrawLibrary()
    {
        ImGui.TextWrapped("內建只有幾何範本，未提供任何未核實的副本技能 ID。");
        foreach(var template in ModuleLibrary.Templates)
        {
            ImGui.PushID((int)template.Shape);
            if(ImGui.Button(Shapes[(int)template.Shape])){quickManual=true;ActivateDraft(true);editManual=-1;Load(template);label=Shapes[(int)template.Shape];toRules=true;}
            ImGui.PopID();if((int)template.Shape%4!=3)ImGui.SameLine();
        }
        ImGui.Separator();
        if(shareModule is {} key)
        {
            ImGui.Text($"分享模組：{key.Territory} / {key.Name}");
            if(ImGui.Button("產生分享 JSON"))
            {
                var data=new ModuleShare(1,key.Territory,key.Name,config.Rules.Where(r=>r.Territory==key.Territory&&r.Module==key.Name).ToArray());
                if(ModuleLibrary.Valid(data))shareText=ModuleLibrary.Export(data);else message="模組不符合分享限制（最多64條）。";
            }
            ImGui.SameLine();if(ImGui.Button("複製 JSON"))ImGui.SetClipboardText(shareText);
        }
        ImGui.InputTextMultiline("模組分享 JSON",ref shareText,ModuleLibrary.MaxShareBytes,new Vector2(-1,240));
        if(ImGui.Button("驗證並匯入（保持停用）"))
        {
            if(!ModuleLibrary.TryImport(shareText,out var m)||m is null){message="分享內容格式、大小或資料無效。";return;}
            var key2=new ModuleKey(m.Territory,m.Name);
            if(config.Rules.Any(r=>r.Territory==m.Territory&&r.Module==m.Name)||config.Rules.Count+m.Rules.Length>DrawEngine.MaxRules || config.Rules.Concat(m.Rules).GroupBy(r=>(r.Territory,r.Action)).Any(g=>g.Count()>8)){message="同名模組已存在或規則超出上限，沒有覆蓋。";return;}
            config.Rules.AddRange(m.Rules.Select(r=>r with{Enabled=false}));if(!config.DisabledModules.Contains(key2))config.DisabledModules.Add(key2);
            Save();message="已匯入停用的自訂模組，請逐項確認規則後再啟用。";
        }
    }
    void DrawHelp()
    {
        ImGui.TextWrapped("手動畫布以自己或選定的敵方 NPC 為基準。讀條規則支援施法者、自己、原生讀條目標及固定座標。延遲為本機首次觀察後計時，不是命中訊號；不支援地面指定點或複雜多段機制。離線僅為示意設計。");
        ImGui.TextWrapped("資料只存在本機，遊戲外掛不會修改遊戲目標、移動、施放技能或聯網。");
    }
    void Save()=>pi.SavePluginConfig(config);
    public void Dispose()
    {
        disposed=true;preview=false;manualWorld=false;record=false;window=false;observation.Clear();frames.Reset();
        client.TerritoryChanged-=TerritoryChanged;
        pi.UiBuilder.Draw-=Draw;
        pi.UiBuilder.OpenConfigUi-=Open;
        pi.UiBuilder.OpenMainUi-=Open;
        commands.RemoveHandler("/xaiverdraw");
    }
}
