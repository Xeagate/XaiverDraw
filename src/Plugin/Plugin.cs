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
    public int Version { get; set; } = 0;
    public bool Enabled { get; set; }
    public List<Rule> Rules { get; set; } = [];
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
    bool window, preview, disposed;
    int territory, action, shape;
    float radius=10, inner=5, angle=90, width=6, length=15;
    string message="";
    static readonly string[] Shapes=["圓形","圓環","扇形","長方形"];
    public Plugin(IDalamudPluginInterface pi, IClientState client, IObjectTable objects, IGameGui gui, ICommandManager commands, ICondition condition)
    {
        this.pi=pi; this.client=client; this.objects=objects; this.gui=gui; this.commands=commands; this.condition=condition;
        config=pi.GetPluginConfig() as Config ?? new();
        config.Rules=(config.Rules ?? []).Where(r=>r is not null && r.Valid).Take(DrawEngine.MaxRules)
            .DistinctBy(r=>(r.Territory,r.Action)).ToList();
        commands.AddHandler("/xaiverdraw",new CommandInfo((_,_)=>Open()){HelpMessage="開啟 Xaiver Draw 設定"});
        pi.UiBuilder.Draw+=Draw;
        pi.UiBuilder.OpenConfigUi+=Open;
        pi.UiBuilder.OpenMainUi+=Open;
        client.TerritoryChanged+=TerritoryChanged;
    }
    void TerritoryChanged(uint _) => preview=false;
    void Open() { if (!disposed) window=true; }
    Rule Draft()=>new((uint)Math.Max(0,territory),(uint)Math.Max(0,action),(Shape)shape,radius,inner,angle,width,length);
    void Draw()
    {
        if(disposed) return;
        if(window) DrawSettings(); else preview=false;
        if(!client.IsLoggedIn || client.IsPvP || objects.LocalPlayer is not {} local || local.IsDead ||
            condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51] ||
            condition[ConditionFlag.WatchingCutscene] || condition[ConditionFlag.WatchingCutscene78]) { preview=false; return; }
        if(!config.Enabled && !preview) return;
        var casts = new List<Cast>();
        if(config.Enabled) foreach(var obj in objects)
        {
            if(obj is not IBattleNpc npc || (npc.StatusFlags & StatusFlags.Hostile) == 0 || npc.IsDead || !npc.IsCasting) continue;
            casts.Add(new(client.TerritoryType,npc.CastActionId,npc.GameObjectId,true,npc.IsCasting,
                npc.CastActionType==(byte)FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action,npc.Position,npc.Rotation,npc.CurrentCastTime,npc.TotalCastTime));
            if(casts.Count>=DrawEngine.MaxActors) break;
        }
        var lines=DrawEngine.Frame(true,client.TerritoryType,config.Enabled?config.Rules:[],casts,
            preview?Draft():null, local.Position,local.Rotation);
        var draw=ImGui.GetBackgroundDrawList();
        foreach(var l in lines)
        {
            var a=Vector2.Zero; var b=Vector2.Zero;
            if(gui.WorldToScreen(l.A,out a) && gui.WorldToScreen(l.B,out b) &&
                float.IsFinite(a.X) && float.IsFinite(a.Y) && float.IsFinite(b.X) && float.IsFinite(b.Y))
                draw.AddLine(a,b,0xDC4B89FFu,2.5f);
        }
    }
    void DrawSettings()
    {
        ImGui.SetNextWindowSize(new Vector2(560,520),ImGuiCond.FirstUseEver);
        if(ImGui.Begin("Xaiver Draw｜機制輪廓",ref window))
        {
            ImGui.TextWrapped("僅依自行設定的規則繪圖。不是官方判定範圍，不會自動移動或施放技能。");
            bool enabled=config.Enabled;
            if(ImGui.Checkbox("啟用敵方讀條輪廓",ref enabled)) { config.Enabled=enabled; Save(); }
            ImGui.Text($"目前區域 ID：{client.TerritoryType}");
            if(ImGui.Button("帶入目前區域")) territory=(int)Math.Min(client.TerritoryType,int.MaxValue);
            ImGui.InputInt("區域 ID",ref territory);
            ImGui.InputInt("敵方技能 ID",ref action);
            ImGui.Combo("形狀",ref shape,Shapes,Shapes.Length);
            if(shape!=3) ImGui.InputFloat("外半徑（遊戲距離）",ref radius);
            if(shape==1) ImGui.InputFloat("內半徑",ref inner);
            if(shape==2) ImGui.InputFloat("扇形角度",ref angle);
            if(shape==3) { ImGui.InputFloat("寬度",ref width); ImGui.InputFloat("向前長度",ref length); }
            ImGui.Checkbox("手動預覽（以自己位置及朝向）",ref preview);
            if(ImGui.Button("新增／更新規則"))
            {
                var r=Draft();
                if(!r.Valid) message="欄位超出有效範圍，未儲存。";
                else {
                    var i=config.Rules.FindIndex(x=>x.Territory==r.Territory && x.Action==r.Action);
                    if(i>=0) { config.Rules[i]=r; Save(); message="規則已更新。"; }
                    else if(config.Rules.Count>=DrawEngine.MaxRules) message="規則已達上限。";
                    else { config.Rules.Add(r); Save(); message="規則已新增。"; }
                }
            }
            ImGui.TextWrapped(message);
            ImGui.Separator();
            ImGui.Text($"規則：{config.Rules.Count}／{DrawEngine.MaxRules}");
            int remove=-1;
            for(int i=0;i<config.Rules.Count;i++)
            {
                var r=config.Rules[i]; ImGui.PushID(i);
                var on=r.Enabled;
                if(ImGui.Checkbox("##rule",ref on)) { config.Rules[i]=r with {Enabled=on}; Save(); }
                ImGui.SameLine();
                ImGui.Text($"{r.Territory} / {r.Action}　{Shapes[(int)r.Shape]}");
                ImGui.SameLine();
                if(ImGui.SmallButton("編輯")) { territory=(int)r.Territory; action=(int)Math.Min(r.Action,int.MaxValue); shape=(int)r.Shape;
                    radius=r.Radius;inner=r.Inner;angle=r.Angle;width=r.Width;length=r.Length; }
                ImGui.SameLine(); if(ImGui.SmallButton("刪除")) remove=i;
                ImGui.PopID();
            }
            if(remove>=0) { config.Rules.RemoveAt(remove); Save(); }
        }
        ImGui.End();
        if(!window) preview=false;
    }
    void Save()=>pi.SavePluginConfig(config);
    public void Dispose()
    {
        disposed=true; preview=false; window=false;
        client.TerritoryChanged-=TerritoryChanged;
        pi.UiBuilder.Draw-=Draw;
        pi.UiBuilder.OpenConfigUi-=Open;
        pi.UiBuilder.OpenMainUi-=Open;
        commands.RemoveHandler("/xaiverdraw");
    }
}
