using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Textures;
using Dalamud.Utility;
using Lumina.Excel.Sheets;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
using NativeGameObject=FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using NativeCharacter=FFXIVClientStructs.FFXIV.Client.Game.Character.Character;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using XaiverDraw.Core;

namespace XaiverDraw;
public sealed class Config : IPluginConfiguration
{
    public int Version { get; set; } = 2;
    public List<ModuleKey> DisabledModules { get; set; }=[];
    public List<uint> EnabledUltimateDuties {get;set;}=[];
    public List<string> EnabledUltimateRules {get;set;}=[];
    public List<string> EnabledUcobHazards {get;set;}=[];
    public List<string> EnabledUcobObjectives {get;set;}=[];
    public List<string> EnabledUcobPositionMarks {get;set;}=[];
    public List<string> EnabledUcobPartyShared {get;set;}=[];
    public Dictionary<string,uint> UltimateColors {get;set;}=new(StringComparer.Ordinal);
    public bool Enabled { get; set; }
    public bool BmrReferenceEnabled {get;set;} // existing UCoB V1 switch
    public List<uint> EnabledBmrReferenceDuties {get;set;}=[]; // separate V2 opt-in, default off
    public List<uint> EnabledBmrTargetDuties {get;set;}=[]; // target circles, independent opt-in
    public List<uint> EnabledBmrTowerDuties {get;set;}=[];
    public List<uint> EnabledBmrBaitDuties {get;set;}=[];
    public List<uint> EnabledBmrKnockbackDuties {get;set;}=[];
    public List<uint> EnabledBmrTetherDuties {get;set;}=[];
    public List<uint> EnabledBmrBaitShapeDuties {get;set;}=[];
    public List<Rule> Rules { get; set; } = [];
    public List<ManualShape> Manual { get; set; } = [];
    public float Zoom { get; set; } = 4;
    public bool ShowFieldWaymarks {get;set;}
    public bool RecordFieldWaymarks {get;set;}
    public bool ShowTargetSigns {get;set;}
    public bool RecordTargetSigns {get;set;}
    public float FieldWaymarkSize {get;set;}=MapFieldWaymarks.DefaultSize;
    public int Theme { get; set; } = 0; // legacy 0.1.5–0.1.7 palette index
    public string? GlassFamily {get;set;}
    public bool GlassDay {get;set;}
    public int GlassDensity {get;set;}=GlassCatalog.DefaultDensity;
    public float ReadingScale {get;set;}=ReadingLayout.DefaultScale;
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
    readonly ICallGateSubscriber<uint,ulong,string> bmrReference;
    readonly ICallGateSubscriber<uint,ulong,string> bmrReferenceV2;
    readonly ICallGateSubscriber<uint,ulong,string> bmrTargetReference;
    readonly ICallGateSubscriber<uint,ulong,string> bmrCircleReference;
    readonly ICallGateSubscriber<uint,ulong,string> bmrEventReference;
    readonly ICallGateSubscriber<uint,ulong,string> bmrBaitShapeReference;
    string bmrEventStatus="尚未啟用";
    string bmrBaitShapeStatus="尚未啟用";
    string bmrCircleStatus="尚未啟用";
    string bmrTargetStatus="尚未啟用";
    string bmrReferenceStatus="尚未啟用";
    string? ownBudgetWarning;
    readonly WorkspaceNavigation navigation=new();
    float workspaceFontSize=16;
    IFontHandle readingFont=null!;
    IFontHandle? pendingReadingFont;
    float requestedReadingPixels;
    GlassLook glass=null!;
    ThemePalette Palette=>glass.Palette;
    static readonly GlassLook[] NightSwatches=GlassCatalog.Families.Select(f=>GlassCatalog.Resolve(f.Id,false,GlassCatalog.DefaultDensity)).ToArray();
    static readonly GlassLook[] DaySwatches=GlassCatalog.Families.Select(f=>GlassCatalog.Resolve(f.Id,true,GlassCatalog.DefaultDensity)).ToArray();
    readonly IDataManager data;
    readonly ITextureProvider textures;
    readonly IPartyList party;
    readonly MapView mapView=new();
    readonly MapRecording mapRecording=new();
    readonly FightRecorder fight=new();
    readonly Dictionary<uint,string> enemyAliases=[];
    ISharedImmediateTexture? homeIcon;
    bool fightEnabled,fightPaused,dutyOnly=true,autoScroll=true,jumpLatest;
    int pullFilter=-1,kindFilter=-1,categoryFilter=-1,nav=-1,libraryZone=-1;
    FightEvent? lastLogEvent;
    string actorSearch="",fightSearch="",librarySearch="";
    CatalogEvidence? catalogEvidence;
    readonly SplatoonReferenceUi splatoonReference = new();
    uint? catalogZone;
    string catalogSearch="",catalogMessage="";
    int catalogPage;
    CatalogEvidenceRow[] catalogFiltered=[];
    bool catalogFilterDirty=true;
    IReadOnlyList<MapActor> displayMarkers=[];
    readonly Dictionary<ulong,string> livePlayerNames=[];
    Rule? replayDraft;
    Rule? cachedReplayDraft;
    MapFrame? cachedReplayLast;
    int cachedReplayIndex=-1;
    IReadOnlyList<StyledSegment> cachedReplayPreview=[];
    bool replayEdit, replayOriginal=true;
    IReadOnlyList<Cast> displayCasts=[];

    MapIdentity? mapIdentity, loadedIdentity;
    MapProjection? mapProjection;
    ISharedImmediateTexture? mapTexture;
    string mapNote="";
    bool mapCapture, replay, showParty=true,showHostile=true,showNearbyPlayers=true,showFriendlyNpc=true,showDead,showLabels=true,showFacing=true,showMapTexture=true;
    int replayIndex,mapSourceCount;
    bool fitObserved;

    readonly ObservationBuffer observation=new();
    readonly RuleFrames frames=new();
    readonly RuleFrames ultimateFrames=new();
    readonly NativeCastTracker nativeCasts=new();
    readonly UltimateCatalog ultimate=UltimateCatalog.Load();
    readonly System.Diagnostics.Stopwatch elapsed=System.Diagnostics.Stopwatch.StartNew();
    bool window, preview, manualWorld, record, disposed, toRules, manualDraftActive, quickManual;
    string moduleName="自訂",shareText="";
    int anchorType;
    uint draftNpcNameId,draftNativeNpcId;
    float npcOffX,npcOffY,npcOffZ,npcExtraRadians;
    bool npcRotateOffset;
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
    static readonly string[] Anchors=["施法者","自己","已觀察讀條目標","固定世界座標","驗證原生自體讀條","驗證原生隊友目標讀條"];
    const uint RuleColor=0xFF67A4FF, PreviewColor=0xFFE4D77A, ManualColor=0xFFFFA875;
    public Plugin(IDalamudPluginInterface pi, IClientState client, IObjectTable objects, IGameGui gui, ICommandManager commands, ICondition condition,IDataManager data,ITextureProvider textures,IPartyList party)
    {
        this.pi=pi; this.client=client; this.objects=objects; this.gui=gui; this.commands=commands; this.condition=condition;this.data=data;this.textures=textures;this.party=party;
        var savedConfig=pi.GetPluginConfig() as Config;
        config=savedConfig??new();
        bmrReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.ReferenceV1");
        bmrReferenceV2=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.ReferenceV2");
        bmrTargetReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.TargetReferenceV1");
        bmrCircleReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.CircleReferenceV1");
        bmrEventReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.EventReferenceV1");
        bmrBaitShapeReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.BaitShapeReferenceV1");
        homeIcon=textures.GetFromManifestResource(typeof(Plugin).Assembly,"XaiverDraw.Icon.png");
        var oldVersion=config.Version;
        config.Version=2;config.GlassFamily=GlassCatalog.Migrate(config.GlassFamily,config.Theme,savedConfig is null);config.GlassDensity=GlassCatalog.Density(config.GlassDensity);
        glass=GlassCatalog.Resolve(config.GlassFamily,config.GlassDay,config.GlassDensity);config.ReadingScale=ReadingLayout.Scale(config.ReadingScale);
        requestedReadingPixels=ReadingLayout.FontPixels(UiBuilder.DefaultFontSizePx,config.ReadingScale);
        readingFont=CreateReadingFont(requestedReadingPixels);
        config.UltimateColors=UltimateVisualStyle.Normalize(ultimate,config.UltimateColors);
        config.EnabledUltimateDuties=(config.EnabledUltimateDuties??[]).Where(id=>ultimate.Fights.Any(f=>f.Territory==id)).Distinct().ToList();
        config.EnabledBmrReferenceDuties=BmrReferenceV2.Normalize(config.EnabledBmrReferenceDuties);
        config.EnabledBmrTargetDuties=BmrTargetReference.Normalize(config.EnabledBmrTargetDuties);
        config.EnabledBmrTowerDuties=BmrCircleReference.NormalizeTowers(config.EnabledBmrTowerDuties);
        config.EnabledBmrBaitDuties=BmrCircleReference.NormalizeBaits(config.EnabledBmrBaitDuties);
        config.EnabledBmrKnockbackDuties=BmrEventReference.NormalizeKnockbacks(config.EnabledBmrKnockbackDuties);
        config.EnabledBmrTetherDuties=BmrEventReference.NormalizeTethers(config.EnabledBmrTetherDuties);
        config.EnabledBmrBaitShapeDuties=BmrBaitShapeReference.Normalize(config.EnabledBmrBaitShapeDuties);
        config.EnabledUltimateRules=(config.EnabledUltimateRules??[]).Where(key=>ultimate.Fights.SelectMany(f=>f.Rules).Any(r=>UltimateCatalog.Key(r)==key)).Distinct().ToList();
        config.EnabledUcobHazards=(config.EnabledUcobHazards??[]).Where(key=>UcobHazards.Catalog.Any(h=>h.Key==key)).Distinct().ToList();
        config.EnabledUcobObjectives=(config.EnabledUcobObjectives??[]).Where(key=>UcobObjectives.Catalog.Any(h=>h.Key==key)).Distinct().ToList();
        config.EnabledUcobPositionMarks=(config.EnabledUcobPositionMarks??[]).Where(key=>UcobPositionMarks.Catalog.Any(h=>h.Key==key)).Distinct().ToList();
        config.EnabledUcobPartyShared=(config.EnabledUcobPartyShared??[]).Where(key=>UcobPartyShared.Catalog.Any(h=>h.Key==key)).Distinct().ToList();
        config.DisabledModules=(config.DisabledModules??[]).Where(k=>k is not null && k.Territory>0 && k.Name is {Length:>0 and <=48}).Distinct().Take(256).ToList();
        config.Rules=(config.Rules ?? []).Where(r=>r is not null).Select(r=>oldVersion<2?r with{Module="自訂",Label=r.Label??"",Color=RuleColor}:r).Where(r=>r.Valid).Take(DrawEngine.MaxRules).Distinct().ToList();
        config.Manual=(config.Manual ?? []).Where(s=>s is not null && s.Valid).Select(s=>oldVersion<2?s with{Geometry=s.Geometry with{Color=ManualColor}}:s).Take(Arena.MaxManual).ToList();
        config.Zoom=float.IsFinite(config.Zoom)?Math.Clamp(config.Zoom,MapView.MinZoom,MapView.MaxZoom):4;mapView.SetZoom(config.Zoom);config.FieldWaymarkSize=MapFieldWaymarks.Size(config.FieldWaymarkSize);
        commands.AddHandler("/xaiverdraw",new CommandInfo((_,_)=>Open()){HelpMessage="開啟 Xaiver Draw 機制工作台"});
        pi.UiBuilder.Draw+=Draw;
        pi.UiBuilder.OpenConfigUi+=OpenSettingsPage;
        pi.UiBuilder.OpenMainUi+=Open;
        client.TerritoryChanged+=TerritoryChanged;
        client.MapIdChanged+=MapChanged;
    }
    void TerritoryChanged(uint _) { livePlayerNames.Clear();actorSearch="";preview=false;manualWorld=false;selected=0;frames.Reset();ultimateFrames.Reset();nativeCasts.Reset();mapIdentity=null;loadedIdentity=null;mapTexture=null;mapProjection=null; }
    void MapChanged(uint _) => TerritoryChanged(0);
    void Open() { if (!disposed) window=true; }
    void OpenSettingsPage(){if(disposed)return;window=true;nav=WorkspaceNavigation.Settings;toRules=false;}
    static string CleanLabel(string? s) => string.IsNullOrWhiteSpace(s)?"未命名":s.Trim()[..Math.Min(48,s.Trim().Length)];
    Rule Draft()=>new((uint)Math.Max(0,territory),(uint)Math.Max(0,action),(Shape)shape,radius,inner,angle,width,length,true,CleanLabel(label),CleanLabel(moduleName),ImGui.ColorConvertFloat4ToU32(color),(Anchor)anchorType,fixedX,fixedY,fixedZ,ruleHeading,delay,duration,draftNpcNameId,draftNativeNpcId,npcOffX,npcOffY,npcOffZ,npcRotateOffset,npcExtraRadians);
    ManualShape ManualDraft()=>new(CleanLabel(label),Draft() with{RequiredNpcNameId=0,RequiredNativeNpcId=0,NpcOffX=0,NpcOffY=0,NpcOffZ=0,NpcRotateOffset=false,NpcExtraRadians=0},dx,dz,heading);
    void Draw()
    {
        if(disposed) return;
        livePlayerNames.Clear();
        var local=objects.LocalPlayer;
        bool mapActive=client.IsLoggedIn && !client.IsPvP && local is not null &&
            !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51] &&
            !condition[ConditionFlag.WatchingCutscene] && !condition[ConditionFlag.WatchingCutscene78];
        bool active=mapActive && !local!.IsDead;
        var actors=new List<Cast>();
        var markers=new List<MapActor>();
        var observed=new List<(IGameObject Obj,string Alias,ActorKind Kind)>();
        var mapIds=new HashSet<ulong>();
        if(mapActive && window)
        {
            ReadLivePlayerName(local!);markers.Add(Marker(local!,ActorKind.Self,PlayerAlias(local!,true,0)));mapIds.Add(local!.GameObjectId);
            observed.Add((local!,PlayerAlias(local!,true,0),ActorKind.Self));
            int slot=0;
            foreach(var member in party.Take(8))
            {
                slot++;
                if(member.GameObject is {} obj && obj.GameObjectId!=local!.GameObjectId&&!mapIds.Contains(obj.GameObjectId))
                {ReadLivePlayerName(obj);string alias=PlayerAlias(obj,false,slot);markers.Add(Marker(obj,ActorKind.Party,alias));mapIds.Add(obj.GameObjectId);observed.Add((obj,alias,ActorKind.Party));}
            }
        }
        // Independent map-only enumeration; no changes to the actual hostile cast rule scanner.
        if(mapActive && window)
        {
            int nearbyPlayer=0;
            foreach(var obj in objects)
            {
                if(obj.GameObjectId==0||mapIds.Contains(obj.GameObjectId)||!DrawEngine.IsFinite(obj.Position)||!float.IsFinite(obj.Rotation))continue;
                MapActor? marker=null;
                if(obj is IBattleNpc npc && (npc.StatusFlags&StatusFlags.Hostile)!=0)
                    marker=Marker(npc,ActorKind.Hostile,MapNpcAlias(npc,ActorKind.Hostile));
                else if(obj is IPlayerCharacter && obj.IsTargetable)
                    {ReadLivePlayerName(obj);marker=Marker(obj,ActorKind.OtherPlayer,$"附近玩家 {++nearbyPlayer}");}
                else if(obj.IsTargetable && (obj.ObjectKind==ObjectKind.EventNpc ||
                    obj is IBattleNpc { BattleNpcKind: BattleNpcSubKind.Combatant or BattleNpcSubKind.NpcPartyMember }))
                    marker=Marker(obj,ActorKind.FriendlyNpc,MapNpcAlias(obj,ActorKind.FriendlyNpc));
                if(marker is not null && marker.Valid){markers.Add(marker);mapIds.Add(marker.Id);}
            }
        }
        mapSourceCount=markers.Count(m=>m.Valid);
        var idle=new List<Cast>();
        var enabledRules=config.Rules.Where(r=>!config.DisabledModules.Contains(new(r.Territory,r.Module))).ToArray();
        var builtinRules=ultimate.Active(client.TerritoryType,config.Enabled,config.EnabledUltimateDuties,config.EnabledUltimateRules).Select(r=>UltimateVisualStyle.Tint(r,config.UltimateColors)).ToArray();
        bool inDuty=condition[ConditionFlag.BoundByDuty]||condition[ConditionFlag.BoundByDuty56]||condition[ConditionFlag.BoundByDuty95];
        var extraRules=UcobPartyShared.Active(active&&config.Enabled&&ultimate.Error is null,client.TerritoryType,inDuty,
            condition[ConditionFlag.InCombat],config.EnabledUltimateDuties,config.EnabledUcobPartyShared).ToArray();
        var extraCastRules=extraRules.Where(r=>r.Trigger!=UcobTrigger.Status).ToArray();
        var extraCasts=new List<UcobCastObservation>();
        var nativeNpcActions=enabledRules.Where(r=>r.Enabled&&r.Valid&&r.Territory==client.TerritoryType&&r.RequiredNativeNpcId!=0).Select(r=>r.Action).ToHashSet();
        var nativeActions=enabledRules.Concat(builtinRules).Concat(extraCastRules.Select(r=>r.Geometry)).Where(r=>r.Enabled&&r.Valid&&r.Territory==client.TerritoryType&&
            r.Anchor is Anchor.NativeSelfCast or Anchor.NativeObservedTarget).Select(r=>r.Action).ToHashSet();
        bool needsNative=active&&config.Enabled&&nativeActions.Count>0;
        nativeCasts.BeginFrame(needsNative,client.TerritoryType,elapsed.Elapsed.TotalSeconds);
        if(mapActive && (window || config.Enabled)) foreach(var obj in objects)
        {
            if(obj is not IBattleNpc npc || (npc.StatusFlags & StatusFlags.Hostile) == 0) continue;
            if(window && observed.Count<MapRecording.MaxActors){string alias=EnemyAlias(npc);observed.Add((npc,alias,ActorKind.Hostile));}
            if(npc.IsDead||!npc.IsCasting)nativeCasts.ObserveIdle(npc.GameObjectId);
            if(npc.IsDead || !active)continue;
            var list=npc.IsCasting?actors:idle;
            if(list.Count>=DrawEngine.MaxActors) continue;
            var castTargetId=npc.IsCasting?npc.CastTargetObjectId:0;
            var target=castTargetId!=0?objects.SearchById(castTargetId):null;
            var oid=npc.BaseId;
            uint npcNameId=npc.NameId;
            var snapshot=new Cast(client.TerritoryType,npc.CastActionId,npc.GameObjectId,true,npc.IsCasting,
                npc.CastActionType==(byte)FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action,npc.Position,npc.Rotation,npc.CurrentCastTime,npc.TotalCastTime,target?.Position,target?.Rotation,castTargetId);
            if(npcNameId!=0&&npc.NameId==npcNameId&&npc.GameObjectId==snapshot.ObjectId&&!npc.IsDead&&npc.IsCasting&&npc.CastActionId==snapshot.Action)
                snapshot=snapshot with{NpcNameId=npcNameId};
            if(SplatoonLayoutInventory.Territories.Contains(snapshot.Territory)&&snapshot.Casting&&snapshot.NativeAction&&
                ((window&&mapCapture&&!replay)||config.Enabled&&nativeNpcActions.Contains(snapshot.Action)))
                snapshot=snapshot with{NativeNpcId=ReadNativeNpcId(npc,snapshot)};
            if(needsNative&&snapshot.Casting&&snapshot.NativeAction&&nativeActions.Contains(snapshot.Action))
                snapshot=snapshot with{NativeGeometry=ReadNativeCast(npc,snapshot,target)};
            if(extraCastRules.Any(r=>r.Id==snapshot.Action&&r.CasterOid==oid))
                extraCasts.Add(new(snapshot,oid,npc.BaseId==oid&&npc.GameObjectId==snapshot.ObjectId&&!npc.IsDead&&npc.IsCasting&&
                    npc.CastActionId==snapshot.Action&&npc.CastTargetObjectId==snapshot.TargetId));
            list.Add(snapshot);
            if(actors.Count>=DrawEngine.MaxActors && (!window || observed.Count>=MapRecording.MaxActors)) break;
        }
        nativeCasts.EndFrame();
        actors.AddRange(idle.Take(DrawEngine.MaxActors-actors.Count));
        observation.Update(active && window && record,client.TerritoryType,actors,DateTimeOffset.Now);
        var center=mapActive?local!.Position:Vector3.Zero;
        var facing=active?local!.Rotation:0;
        var anchor=actors.Find(a=>a.ObjectId==selected);
        if(selected!=0 && anchor is null) selected=0;
        var manualCenter=anchor?.Center??center;
        var manualFacing=anchor?.Facing??facing;
        var ownBudget=new OutlineBudget();
        var customLines=frames.Draw(active && config.Enabled,client.TerritoryType,enabledRules,actors,center,facing,elapsed.Elapsed.TotalSeconds,ownBudget);
        var builtinLines=ultimateFrames.Draw(active && config.Enabled,client.TerritoryType,builtinRules,actors,center,facing,elapsed.Elapsed.TotalSeconds,ownBudget);
        var hazardRules=UcobHazards.Active(active&&config.Enabled&&ultimate.Error is null,client.TerritoryType,inDuty,
            condition[ConditionFlag.InCombat],config.EnabledUltimateDuties,config.EnabledUcobHazards).ToArray();
        var objectiveRules=UcobObjectives.Active(active&&config.Enabled&&ultimate.Error is null,client.TerritoryType,inDuty,
            condition[ConditionFlag.InCombat],config.EnabledUltimateDuties,config.EnabledUcobObjectives).ToArray();
        var positionRules=UcobPositionMarks.Active(active&&config.Enabled&&ultimate.Error is null,client.TerritoryType,inDuty,
            condition[ConditionFlag.InCombat],config.EnabledUltimateDuties,config.EnabledUcobPositionMarks).ToArray();
        var eventOids=hazardRules.Select(h=>h.Oid).Concat(objectiveRules.Select(o=>o.Oid)).Concat(positionRules.Select(m=>m.Oid)).ToHashSet();
        var hazardSamples=new List<UcobEventSample>();
        if(eventOids.Count>0)
        {
            foreach(var obj in objects.EventObjects)
            {
                if(hazardSamples.Count>=UcobHazards.MaxObjects)break;
                if(obj is not IEventObj ev||!eventOids.Contains(ev.BaseId))continue;
                try{if(ReadUcobEvent(ev,client.TerritoryType) is {} sample)hazardSamples.Add(sample);}catch(Exception){}
            }
        }
        var hazardLines=UcobHazards.Frame(hazardRules.Length>0,client.TerritoryType,hazardRules,hazardSamples,config.UltimateColors,ownBudget);
        var extraParty=extraRules.Any(r=>r.Trigger!=UcobTrigger.SharedSelfCast)?
            ReadUcobParty(extraRules.Any(r=>r.Trigger==UcobTrigger.Status),local!.GameObjectId):[];
        var extraLines=UcobPartyShared.Frame(extraRules.Length>0,client.TerritoryType,extraRules,extraCasts,extraParty,local?.GameObjectId??0,config.UltimateColors,ownBudget);
        var objectiveLines=UcobObjectives.Frame(objectiveRules.Length>0,client.TerritoryType,objectiveRules,hazardSamples,config.UltimateColors,ownBudget);
        var positionLines=UcobPositionMarks.Frame(positionRules.Length>0,client.TerritoryType,positionRules,hazardSamples,config.UltimateColors,ownBudget);
        var ownLines=customLines.Concat(builtinLines).Concat(hazardLines).Concat(extraLines).Concat(objectiveLines).Concat(positionLines).ToArray();
        ownBudgetWarning=ownBudget.Warning;
        IReadOnlyList<StyledSegment> bmrLines=[];
        bool bmrIncomplete=false;
        uint bmrZone=client.TerritoryType;
        bool bmrOptIn=BmrReferenceV2.EnabledFor(bmrZone,config.BmrReferenceEnabled,config.EnabledBmrReferenceDuties);
        bmrReferenceStatus=bmrOptIn?"等待目前副本進戰及 BMR 資料":"目前副本參考未啟用";
        if(BmrReference.Eligible(active,config.Enabled&&config.BmrReferenceEnabled&&config.EnabledUltimateDuties.Contains(BmrReference.Territory),
            inDuty,condition[ConditionFlag.InCombat],client.TerritoryType,local?.GameObjectId??0))
        {
            try
            {
                if(BmrReference.TryRead(bmrReference.InvokeFunc(client.TerritoryType,local!.GameObjectId),client.TerritoryType,local.GameObjectId,out var bmrSnapshot))
                {
                    bmrLines=BmrReference.Lines(bmrSnapshot,local.Position.Y,ownBudget.BmrRemaining,out var renderedShapes);
                    bmrIncomplete=renderedShapes!=bmrSnapshot!.Shapes.Length;
                    bmrReferenceStatus=$"BMR 已提供 {bmrSnapshot!.Shapes.Length} 個範圍輪廓｜完整顯示 {renderedShapes} 個";
                }
                else bmrReferenceStatus="BMR 尚無目前有效資料";
            }
            catch(Exception){bmrReferenceStatus="BMR 未提供此參考介面";}
        }
        else if(bmrZone!=BmrReference.Territory&&BmrReferenceV2.Eligible(active,config.Enabled&&bmrOptIn&&config.EnabledUltimateDuties.Contains(bmrZone),
            inDuty,condition[ConditionFlag.InCombat],bmrZone,local?.GameObjectId??0))
        {
            try
            {
                // One request and no cache. Old BMR leaves this additional channel empty.
                if(BmrReferenceV2.TryRead(bmrReferenceV2.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var snapshotV2))
                {
                    bmrLines=BmrReferenceV2.Lines(snapshotV2,local.Position.Y,ownBudget.BmrRemaining,out var renderedV2);
                    bmrIncomplete=renderedV2!=snapshotV2!.Shapes.Length;
                    bmrReferenceStatus=$"BMR V2｜{snapshotV2!.Module} 原生階段索引 {snapshotV2.Phase}｜{snapshotV2.Shapes.Length} 個範圍輪廓｜完整顯示 {renderedV2} 個";
                }
                else bmrReferenceStatus="BMR V2 尚無目前有效的單層資料";
            }
            catch(Exception){bmrReferenceStatus="BMR 尚未提供 V2 參考介面";}
        }
        IReadOnlyList<StyledSegment> bmrTargetLines=[];
        bool targetIncomplete=false;
        bool targetOptIn=config.EnabledBmrTargetDuties.Contains(bmrZone);
        bmrTargetStatus=targetOptIn?"等待目前副本進戰及目標資料":"目前副本目標參考未啟用";
        if(BmrReferenceV2.Eligible(active,config.Enabled&&targetOptIn&&config.EnabledUltimateDuties.Contains(bmrZone),inDuty,
            condition[ConditionFlag.InCombat],bmrZone,local?.GameObjectId??0))
        {
            try
            {
                if(BmrTargetReference.TryRead(bmrTargetReference.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var targetSnapshot))
                {
                    bmrTargetLines=BmrTargetReference.Lines(targetSnapshot,local.Position.Y,bmrIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count,out var renderedTargets);
                    targetIncomplete=renderedTargets!=targetSnapshot!.Targets.Length;
                    bmrTargetStatus=$"BMR 目標｜{targetSnapshot!.Targets.Count(t=>t.Kind==0)} 個分攤、{targetSnapshot.Targets.Count(t=>t.Kind==1)} 個分散｜完整顯示 {renderedTargets}/{targetSnapshot.Targets.Length}";
                }
                else bmrTargetStatus="BMR 尚無有效目標資料";
            }
            catch(Exception){bmrTargetStatus="BMR 尚未提供目標參考介面";}
        }
        IReadOnlyList<StyledSegment> bmrCircleLines=[];
        bool circleIncomplete=false;
        bool towersOptIn=config.EnabledBmrTowerDuties.Contains(bmrZone),baitsOptIn=config.EnabledBmrBaitDuties.Contains(bmrZone);
        bmrCircleStatus=towersOptIn||baitsOptIn?"等待目前副本進戰及原生資料":"目前副本塔／誘導參考未啟用";
        if(BmrReferenceV2.Eligible(active,config.Enabled&&(towersOptIn||baitsOptIn)&&config.EnabledUltimateDuties.Contains(bmrZone),inDuty,
            condition[ConditionFlag.InCombat],bmrZone,local?.GameObjectId??0))
        {
            try
            {
                if(BmrCircleReference.TryRead(bmrCircleReference.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var circles))
                {
                    bmrCircleLines=BmrCircleReference.Lines(circles,local.Position.Y,bmrIncomplete||targetIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count,towersOptIn,baitsOptIn,out var renderedCircles);
                    var selectedCircles=circles!.Circles.Count(r=>r.Kind==0?towersOptIn:baitsOptIn);
                    circleIncomplete=renderedCircles!=selectedCircles;
                    bmrCircleStatus=$"BMR 塔／誘導圓形｜完整顯示 {renderedCircles}/{selectedCircles} 個";
                }
                else bmrCircleStatus="BMR 尚無有效塔／誘導資料";
            }
            catch(Exception){bmrCircleStatus="BMR 尚未提供塔／誘導參考介面";}
        }
        IReadOnlyList<StyledSegment> bmrEventLines=[];
        bool eventIncomplete=false;
        bool knockbacksOptIn=config.EnabledBmrKnockbackDuties.Contains(bmrZone),tethersOptIn=config.EnabledBmrTetherDuties.Contains(bmrZone);
        bmrEventStatus=knockbacksOptIn||tethersOptIn?"等待目前副本進戰及原生事件":"目前副本擊退／牽線參考未啟用";
        if(BmrReferenceV2.Eligible(active,config.Enabled&&(knockbacksOptIn||tethersOptIn)&&config.EnabledUltimateDuties.Contains(bmrZone),inDuty,
            condition[ConditionFlag.InCombat],bmrZone,local?.GameObjectId??0))
        {
            try
            {
                if(BmrEventReference.TryRead(bmrEventReference.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var events))
                {
                    bmrEventLines=BmrEventReference.Lines(events,local.Position.Y,bmrIncomplete||targetIncomplete||circleIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count-bmrCircleLines.Count,knockbacksOptIn,tethersOptIn,out var renderedEvents);
                    var selectedEvents=events!.Events.Count(r=>r.Kind==0?knockbacksOptIn:tethersOptIn);
                    eventIncomplete=renderedEvents!=selectedEvents;
                    bmrEventStatus=$"BMR 來源／牽線｜完整顯示 {renderedEvents}/{selectedEvents}";
                }
                else bmrEventStatus="BMR 尚無有效來源／牽線事件";
            }
            catch(Exception){bmrEventStatus="BMR 尚未提供來源／牽線參考介面";}
        }
        IReadOnlyList<StyledSegment> bmrBaitShapeLines=[];
        bool shapeOptIn=config.EnabledBmrBaitShapeDuties.Contains(bmrZone);
        bmrBaitShapeStatus=shapeOptIn?"等待原生非圓形誘導資料":"目前副本非圓形誘導未啟用";
        if(BmrBaitShapeReference.Supported(bmrZone)&&BmrReferenceV2.Eligible(active,config.Enabled&&shapeOptIn&&config.EnabledUltimateDuties.Contains(bmrZone),inDuty,
            condition[ConditionFlag.InCombat],bmrZone,local?.GameObjectId??0))
        {
            try
            {
                if(BmrBaitShapeReference.TryRead(bmrBaitShapeReference.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var shapes))
                {
                    bmrBaitShapeLines=BmrBaitShapeReference.Lines(shapes,local.Position.Y,bmrIncomplete||targetIncomplete||circleIncomplete||eventIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count-bmrCircleLines.Count-bmrEventLines.Count,out var renderedShapes);
                    bmrBaitShapeStatus=$"BMR 非圓形誘導｜完整顯示 {renderedShapes}/{shapes!.Baits.Length}";
                }
                else bmrBaitShapeStatus="BMR 尚無有效非圓形誘導資料";
            }
            catch(Exception){bmrBaitShapeStatus="BMR 尚未提供非圓形誘導參考介面";}
        }
        var ruleLines=ownLines.Concat(bmrLines).Concat(bmrTargetLines).Concat(bmrCircleLines).Concat(bmrEventLines).Concat(bmrBaitShapeLines).ToArray();
        var manualLines=ManualLines(config.Manual,manualCenter,manualFacing);
        var draftLines=preview?ManualLines([manualDraftActive?ManualDraft():manualDraft],manualCenter,manualFacing):[];
        var currentMap=new MapIdentity(client.TerritoryType,client.MapId);
        var visibleMarkers=MapRecording.Normalize(markers);
        var inWaymarkDuty=condition[ConditionFlag.BoundByDuty]||condition[ConditionFlag.BoundByDuty56]||condition[ConditionFlag.BoundByDuty95];
        bool WaymarkContext()=>client.IsLoggedIn&&!client.IsPvP&&objects.LocalPlayer is not null&&
            !condition[ConditionFlag.BetweenAreas]&&!condition[ConditionFlag.BetweenAreas51]&&
            !condition[ConditionFlag.WatchingCutscene]&&!condition[ConditionFlag.WatchingCutscene78]&&
            (condition[ConditionFlag.BoundByDuty]||condition[ConditionFlag.BoundByDuty56]||condition[ConditionFlag.BoundByDuty95]);
        bool recordWaymarks=config.RecordFieldWaymarks&&fightEnabled&&!fightPaused;
        var fieldWaymarkSnapshot=NativeWaymarkReader.Read(mapActive&&window&&!replay&&inWaymarkDuty&&(config.ShowFieldWaymarks||recordWaymarks),
            currentMap,()=>new MapIdentity(client.TerritoryType,client.MapId),WaymarkContext);
        var fieldWaymarks=config.ShowFieldWaymarks?fieldWaymarkSnapshot??[]:[];
        bool recordTargetSigns=config.RecordTargetSigns&&fightEnabled&&!fightPaused;
        var targetSignRaw=NativeTargetSignReader.Read(mapActive&&window&&!replay&&inWaymarkDuty&&(config.ShowTargetSigns||recordTargetSigns),
            currentMap,()=>new MapIdentity(client.TerritoryType,client.MapId),WaymarkContext);
        var targetSigns=config.ShowTargetSigns?MapTargetSigns.Visible(MapTargetSigns.Bind(targetSignRaw,visibleMarkers)):[]; 
        var targetSignLog=recordTargetSigns?MapTargetSigns.Bind(targetSignRaw,visibleMarkers,logActorsOnly:true):null;
        var seen=(fightEnabled && !fightPaused && mapActive && window)?Observe(observed):[];
        fight.Update(mapActive && window && fightEnabled,fightPaused,dutyOnly,condition[ConditionFlag.BoundByDuty]||condition[ConditionFlag.BoundByDuty56]||condition[ConditionFlag.BoundByDuty95],condition[ConditionFlag.InCombat],currentMap,elapsed.Elapsed.TotalSeconds,seen,recordWaymarks?fieldWaymarkSnapshot:null,targetSignLog);
        mapRecording.Capture(mapActive && window && mapCapture && !replay,currentMap,elapsed.Elapsed.TotalSeconds,visibleMarkers,actors,ruleLines,fieldWaymarks,targetSigns);
        if(window||ownBudgetWarning is not null)RefreshReadingFont();
        if(window) WithReadingFont(scale=>DrawSettings(mapActive,center,actors,visibleMarkers,currentMap,ruleLines,manualLines,draftLines,fieldWaymarks,targetSigns,scale));
        if(!window) {preview=false;manualWorld=false;}
        if(!active) manualWorld=false;
        if(!window) {record=false;mapCapture=false;fightEnabled=false;livePlayerNames.Clear();actorSearch="";}
        if(!active) return;
        WorldLines(ruleLines);
        if(ownBudgetWarning is {} warning)WithReadingFont(scale=>WorldBudgetWarning(warning,scale));
        if(window && manualWorld) WorldLines(manualLines);
        if(window && preview) WorldLines(draftLines);
    }
    // API15 bundled typed Character accessor, read-only and only for enabled matched AIDs.
    // Never consume native ground target coordinates, scan offsets, or write native memory.
    // Distinct source comparison type 4: typed GameObject.GetNameId(), not BaseId or public NameId.
    static unsafe uint ReadNativeNpcId(IBattleNpc npc,Cast snapshot)
    {
        try
        {
            var address=npc.Address;
            if(address==nint.Zero||npc.ObjectKind!=ObjectKind.BattleNpc||!snapshot.Enemy||!snapshot.Casting||!snapshot.NativeAction||
                npc.GameObjectId!=snapshot.ObjectId||npc.IsDead||!npc.IsCasting||npc.CastActionId!=snapshot.Action)return 0;
            var native=(NativeGameObject*)address;
            if((ulong)native->GetGameObjectId()!=snapshot.ObjectId||(byte)native->ObjectKind!=(byte)ObjectKind.BattleNpc)return 0;
            uint id=native->GetNameId();
            if(id==0||npc.Address!=address||npc.GameObjectId!=snapshot.ObjectId||npc.IsDead||!npc.IsCasting||
               npc.CastActionId!=snapshot.Action||(ulong)native->GetGameObjectId()!=snapshot.ObjectId||native->GetNameId()!=id)return 0;
            return id;
        }catch(Exception){return 0;}
    }
    NativeCastGeometry? ReadNativeCast(IBattleNpc npc,Cast snapshot,IGameObject? target)
    {
        NativeCastGeometry? proof=null;
        try{proof=ReadTypedNativeCast(npc,snapshot,target);}catch(Exception){}
        if(proof is null)nativeCasts.Invalidate(snapshot);
        return proof;
    }
    unsafe NativeCastGeometry? ReadTypedNativeCast(IBattleNpc npc,Cast snapshot,IGameObject? target)
    {
        var address=npc.Address;
        if(address==nint.Zero||npc.GameObjectId!=snapshot.ObjectId||npc.IsDead||!npc.IsCasting||!snapshot.NativeAction)return null;
        var publicTarget=npc.CastTargetObjectId;var publicType=npc.CastActionType;var publicBase=npc.BaseCastTime;
        if(publicTarget!=snapshot.TargetId)return null;
        var chr=(NativeCharacter*)address;
        var native=chr->GetCastInfo();
        if(native==null)return null;
        var sample=new NativeCastSample(snapshot,publicType,publicTarget,publicBase,!npc.IsDead,
            native->IsCasting,(byte)native->ActionType,native->ActionId,(ulong)native->TargetId,
            native->CurrentCastTime,native->BaseCastTime,chr->CastRotation,target?.GameObjectId??0,
            target is IPlayerCharacter player&&!player.IsDead&&
            (objects.LocalPlayer?.GameObjectId==player.GameObjectId||party.Take(8).Any(m=>m.GameObject?.GameObjectId==player.GameObjectId)));
        var reElapsed=npc.CurrentCastTime;var reTotal=npc.TotalCastTime;var reBase=npc.BaseCastTime;
        if(npc.Address!=address||npc.GameObjectId!=snapshot.ObjectId||!npc.IsCasting||npc.IsDead||
            npc.CastActionId!=snapshot.Action||npc.CastActionType!=publicType||npc.CastTargetObjectId!=publicTarget||
            !float.IsFinite(reElapsed)||!float.IsFinite(reTotal)||!float.IsFinite(reBase)||Math.Abs(reElapsed-snapshot.Current)>.05f||
            Math.Abs(reTotal-snapshot.Total)>.05f||Math.Abs(reBase-publicBase)>.05f||
            (target is not null&&(target.GameObjectId!=snapshot.TargetId||target.Position!=snapshot.TargetCenter)))return null;
        return nativeCasts.Observe(sample);
    }

    // Typed API15 GameObject.EventState; only allowlisted observed event objects, no offsets or writes.
    static unsafe UcobEventSample? ReadUcobEvent(IEventObj ev,uint zone)
    {
        var address=ev.Address;var id=ev.GameObjectId;var oid=ev.BaseId;var center=ev.Position;
        bool kind=ev.ObjectKind==ObjectKind.EventObj;
        if(address==nint.Zero||id is 0 or 0xE0000000||!kind||zone!=UcobHazards.Territory||!DrawEngine.IsFinite(center)||
            (!UcobHazards.Catalog.Any(h=>h.Oid==oid)&&!UcobObjectives.Catalog.Any(h=>h.Oid==oid)&&!UcobPositionMarks.Catalog.Any(h=>h.Oid==oid)))return null;
        var native=(NativeGameObject*)address;
        var nativeId=(ulong)native->GetGameObjectId();
        var nativeOid=native->BaseId;
        bool nativeKind=(byte)native->ObjectKind==(byte)ObjectKind.EventObj;
        var state=native->EventState;
        var nativePosition=native->Position;
        var nativeCenter=new Vector3(nativePosition.X,nativePosition.Y,nativePosition.Z);
        if(nativeCenter!=center)return null;
        if(ev.Address!=address||ev.GameObjectId!=id||ev.BaseId!=oid||ev.ObjectKind!=ObjectKind.EventObj||ev.Position!=center)return null;
        var reState=native->EventState;
        bool stable=(ulong)native->GetGameObjectId()==nativeId&&native->BaseId==nativeOid&&
            (byte)native->ObjectKind==(byte)ObjectKind.EventObj&&native->EventState==reState&&
            native->Position==nativePosition&&ev.Address==address&&ev.GameObjectId==id&&ev.BaseId==oid&&ev.Position==center&&ev.ObjectKind==ObjectKind.EventObj;
        return new(zone,id,oid,kind,center,nativeId,nativeOid,nativeKind,state,ev.GameObjectId,ev.BaseId,
            ev.ObjectKind==ObjectKind.EventObj,ev.Position,reState,stable);
    }

    // Public party and status lists only; require exactly eight stable party identities.
    IReadOnlyList<UcobPartyActor> ReadUcobParty(bool readStatuses,ulong localId)
    {
        try
        {
            if(party.Length!=8||localId==0)return [];
            var roster=party.Take(8).ToArray();
            if(roster.Length!=8)return [];
            var result=new List<UcobPartyActor>();
            foreach(var member in roster)
            {
                if(member.GameObject is not IPlayerCharacter player||member.EntityId!=player.EntityId)return [];
                var id=player.GameObjectId;var entity=player.EntityId;var pos=player.Position;bool alive=!player.IsDead&&player.CurrentHp>0;
                var statuses=new List<UcobStatus>();
                if(readStatuses&&alive)
                {
                    var first=player.StatusList.Where(st=>st.StatusId==466).Take(2)
                        .Select(st=>(st.StatusId,st.SourceId,Param:(uint)st.Param,st.RemainingTime)).ToArray();
                    var second=player.StatusList.Where(st=>st.StatusId==466).Take(2)
                        .Select(st=>(st.StatusId,st.SourceId,Param:(uint)st.Param,st.RemainingTime)).ToArray();
                    if(first.Length==1&&second.Length==1)
                    {
                        var a=first[0];var b=second[0];
                        statuses.Add(new(a.StatusId,a.SourceId,a.Param,a.RemainingTime,b.StatusId,b.SourceId,b.Param,b.RemainingTime));
                    }
                }
                bool stable=member.GameObject?.GameObjectId==id&&member.EntityId==entity&&player.GameObjectId==id&&
                    player.EntityId==entity&&player.Position==pos&&alive==(!player.IsDead&&player.CurrentHp>0);
                result.Add(new(id,entity,pos,alive,stable,statuses));
            }
            if(party.Length!=8)return [];
            var reread=party.Take(8).ToArray();
            if(reread.Length!=8)return [];
            for(int i=0;i<8;i++)
            {
                var r=result[i];
                if(reread[i].GameObject is not IPlayerCharacter player||reread[i].EntityId!=r.EntityId||
                    player.GameObjectId!=r.Id||player.EntityId!=r.EntityId||player.Position!=r.Position||
                    r.Alive!=(!player.IsDead&&player.CurrentHp>0))return [];
            }
            return result;
        }catch(Exception){return [];}
    }

    void ReadLivePlayerName(IGameObject actor)
    {
        if(replay||actor is not IPlayerCharacter)return;
        try{if(LiveActorLabels.Clean(actor.Name.TextValue) is {} name)livePlayerNames[actor.GameObjectId]=name;}catch(Exception){}
    }
    string DisplayActorName(MapActor actor)=>LiveActorLabels.Display(actor,livePlayerNames,replay);
    static string PlayerAlias(IGameObject actor,bool self,int slot)
    {
        string role="職業未知";
        if(actor is ICharacter ch)
        {
            role=$"職業 {ch.ClassJob.RowId}";
            try{var abbr=ch.ClassJob.Value.Abbreviation.ExtractText();if(!string.IsNullOrWhiteSpace(abbr))role=abbr;}catch(Exception){}
        }
        return self?$"自己（{role}）":$"隊友 {slot}（{role}）";
    }
    string MapNpcAlias(IGameObject obj,ActorKind kind)
    {
        if(obj is IPlayerCharacter)return MapNpcLabels.Get(ActorKind.OtherPlayer,0,null);
        if(kind is not (ActorKind.Hostile or ActorKind.FriendlyNpc)||obj is not IBattleNpc&&obj.ObjectKind!=ObjectKind.EventNpc)
            return MapNpcLabels.Get(kind,0,null);
        uint id=obj is IBattleNpc npc ? npc.NameId : obj.BaseId;
        // Public visible NPC name only. Do not read any player name; fight aliases remain independent.
        string? name=null,sheet=null;
        try{name=obj.Name.TextValue;}catch(Exception){}
        if(string.IsNullOrWhiteSpace(name)&&obj is IBattleNpc battle)
        {
            try{if(data.GetExcelSheet<BNpcName>().TryGetRow(battle.NameId,out var row))sheet=row.Singular.ExtractText();}catch(Exception){}
        }
        var label=MapNpcLabels.Get(kind,id,name,sheet);
        if(kind==ActorKind.FriendlyNpc&&obj is IBattleNpc b&&(b.StatusFlags&StatusFlags.Friend)==0)label+="（敵對未確認）";
        return label;
    }
    string EnemyAlias(IBattleNpc npc)
    {
        if(!enemyAliases.TryGetValue(npc.NameId,out var label))
        {
            label=$"敵方 #{npc.NameId}";
            try {if(data.GetExcelSheet<BNpcName>().TryGetRow(npc.NameId,out var row))label=$"{row.Singular.ExtractText()} #{npc.NameId}";}catch(Exception){}
            if(enemyAliases.Count>=1024)enemyAliases.Clear();enemyAliases[npc.NameId]=label;
        }
        return label;
    }
    static MapActor Marker(IGameObject obj,ActorKind kind,string alias)
    {
        float hp=obj is ICharacter ch && ch.MaxHp>0?Math.Clamp(100f*ch.CurrentHp/ch.MaxHp,0,100):-1;
        bool casting=obj is IBattleChara bc && bc.IsCasting;
        return new(obj.GameObjectId,kind,obj.Position,obj.Rotation,obj.IsDead,casting,casting?((IBattleChara)obj).CastActionId:0,alias,hp);
    }
    static IReadOnlyList<SeenActor> Observe(IEnumerable<(IGameObject Obj,string Alias,ActorKind Kind)> input)
    {
        var list=input.DistinctBy(x=>x.Obj.GameObjectId).Take(MapRecording.MaxActors).ToArray();
        var byEntity=list.Where(x=>x.Obj.EntityId!=0).GroupBy(x=>x.Obj.EntityId).ToDictionary(g=>g.Key,g=>g.First().Obj.GameObjectId);
        var result=new List<SeenActor>();
        foreach(var x in list)
        {
            if(x.Obj is not IBattleChara bc)continue;
            bool cast=bc.IsCasting&&bc.CastActionType==(byte)FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action;
            var statuses=bc.StatusList.Where(s=>s.StatusId>0).Take(FightRecorder.MaxStatus)
                .Select(s=>new SeenStatus(s.StatusId,byEntity.GetValueOrDefault(s.SourceId))).ToArray();
            result.Add(new(bc.GameObjectId,x.Alias,x.Kind,bc.IsDead,bc.CastActionId,cast,bc.CastTargetObjectId,bc.CurrentCastTime,statuses));
        }
        return result;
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
    // An exact-size, plugin-local Traditional Chinese font. The pending atlas does
    // not blank the current UI; its host fallback is temporary and remains zoomed.
    IFontHandle CreateReadingFont(float pixels)=>pi.UiBuilder.FontAtlas.NewDelegateFontHandle(e=>e.OnPreBuild(toolkit=>
    {
        toolkit.Font=toolkit.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular,new SafeFontConfig
        {
            FontNo=3,SizePx=pixels,
            GlyphRanges=ImGuiHelpers.CreateImGuiRangesFrom(ReadingLayout.ChineseRanges()),
        });
    }));
    void RefreshReadingFont()
    {
        float target=ReadingLayout.FontPixels(UiBuilder.DefaultFontSizePx,config.ReadingScale);
        if(Math.Abs(target-requestedReadingPixels)>.01f)
        {
            var replacement=CreateReadingFont(target);
            pendingReadingFont?.Dispose();pendingReadingFont=replacement;requestedReadingPixels=target;
        }
        if(pendingReadingFont is {Available:true} ready)
        {
            readingFont.Dispose();readingFont=ready;pendingReadingFont=null;
        }
    }
    void WithReadingFont(Action<float> draw)
    {
        if(readingFont.Available){using(readingFont.Push())draw(1f);}
        else draw(ReadingLayout.EffectiveScale(config.ReadingScale));
    }
    // Draw-only, non-interactive, only when proven native outlines were omitted.
    void WorldBudgetWarning(string warning,float scale)
    {
        var viewport=ImGui.GetMainViewport();
        float size=ImGui.GetFontSize()*scale;
        float Width(string text)=>ImGui.CalcTextSize(text).X*scale;
        var measured=WarningTextLayout.Measure(warning,viewport.WorkSize.X,viewport.WorkSize.Y,
            Math.Max(size*1.18f,ImGui.GetTextLineHeight()*scale),Width);
        if(measured is not {} layout)return;
        var pos=viewport.WorkPos+new Vector2((viewport.WorkSize.X-layout.Width)*.5f,18);
        if(!float.IsFinite(pos.X)||!float.IsFinite(pos.Y))return;
        var draw=ImGui.GetForegroundDrawList();
        draw.AddRectFilled(pos-new Vector2(8,4),pos+new Vector2(layout.Width,layout.Height)+new Vector2(8,4),0xE8000000,5);
        foreach(var line in layout.Lines)
        {
            draw.AddText(ImGui.GetFont(),size,pos+new Vector2((layout.Width-Width(line))*.5f,0),0xFF80D6FF,line);
            pos.Y+=layout.LineHeight;
        }
    }
    void DrawSettings(bool active,Vector3 center,List<Cast> actors,IReadOnlyList<MapActor> markers,MapIdentity currentMap,IReadOnlyList<StyledSegment> rules,IReadOnlyList<StyledSegment> manual,IReadOnlyList<StyledSegment> draft,IReadOnlyList<MapWaymark> fieldWaymarks,IReadOnlyList<MapTargetSign> targetSigns,float fallbackScale)
    {
        if(glass.Family.Id!=config.GlassFamily||glass.Light!=config.GlassDay||glass.Density!=config.GlassDensity)
            glass=GlassCatalog.Resolve(config.GlassFamily,config.GlassDay,config.GlassDensity);
        using var localStyle=new DrawThemeScope(glass);
        ImGui.SetNextWindowSize(new Vector2(850,700),ImGuiCond.FirstUseEver);
        if(ImGui.Begin("Xaiver Draw｜機制工作台",ref window))
        {
            ImGui.SetWindowFontScale(fallbackScale);workspaceFontSize=ImGui.GetFontSize();
            DrawGlassSurface.Draw(glass);
            // The native tabs are the first content; no brand/status block above them.
            if(ImGui.BeginTabBar("工作台",ImGuiTabBarFlags.FittingPolicyScroll))
            {
                if(ImGui.BeginTabItem("首頁###home",nav==0?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None)){navigation.VisitWorkspace(0);if(nav==0)nav=-1; DrawHome(active);ImGui.EndTabItem();}
                if(ImGui.BeginTabItem("模組###modules",nav==1?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None)) { navigation.VisitWorkspace(1);if(nav==1)nav=-1;DrawModules(active,actors.Count); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("快速繪圖###quick",(toRules||nav==2)?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None))
                {
                    navigation.VisitWorkspace(2);toRules=false;if(nav==2)nav=-1;
                    if(ImGui.RadioButton("讀條規則",!quickManual))quickManual=false;FlowNext();
                    if(ImGui.RadioButton("手動圖形",quickManual))quickManual=true;
                    ActivateDraft(quickManual);
                    if(quickManual)DrawManual();else DrawRules();
                    ImGui.EndTabItem();
                }
                if(ImGui.BeginTabItem("即時戰場###map",nav==4?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None))
                { navigation.VisitWorkspace(4);if(nav==4)nav=-1;
                    if(ReadingLayout.Split(ImGui.GetContentRegionAvail().X,ImGui.GetFontSize()) && ImGui.BeginTable("live-split",2,ImGuiTableFlags.Resizable))
                    {
                        ImGui.TableSetupColumn("地圖",ImGuiTableColumnFlags.WidthStretch,2);
                        ImGui.TableSetupColumn("角色",ImGuiTableColumnFlags.WidthStretch,1);
                        ImGui.TableNextColumn();DrawMap(active,center,actors,markers,currentMap,rules,manual,draft,fieldWaymarks,targetSigns);
                        ImGui.TableNextColumn();if(ImGui.BeginChild("actor-scroll",new Vector2(0,ReadingLayout.PanelHeight(ImGui.GetContentRegionAvail().Y,ImGui.GetFontSize(),true)),false)){MatchChildReadingScale();DrawActorPanel();}ImGui.EndChild();ImGui.EndTable();
                    }
                    else
                    {
                        DrawMap(active,center,actors,markers,currentMap,rules,manual,draft,fieldWaymarks,targetSigns);
                        if(ImGui.BeginChild("actor-scroll-stacked",new Vector2(0,ReadingLayout.PanelHeight(ImGui.GetContentRegionAvail().Y,ImGui.GetFontSize(),false)),true)){MatchChildReadingScale();DrawActorPanel();}
                        ImGui.EndChild();
                    }
                    ImGui.EndTabItem();
                }
                if(ImGui.BeginTabItem("戰鬥記錄###log",nav==3?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None)) {navigation.VisitWorkspace(3);if(nav==3)nav=-1;DrawFightLog(active); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("圖形資料庫###library",nav==5?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None)) {navigation.VisitWorkspace(5);if(nav==5)nav=-1;DrawObservedLibrary(); DrawLibrary(); ImGui.EndTabItem(); }
                if(ImGui.BeginTabItem("設定與說明###settings",nav==WorkspaceNavigation.Settings?ImGuiTabItemFlags.SetSelected:ImGuiTabItemFlags.None))
                {navigation.VisitWorkspace(WorkspaceNavigation.Settings);if(nav==WorkspaceNavigation.Settings)nav=-1;DrawHelp(active,actors.Count);ImGui.EndTabItem();}
                ImGui.EndTabBar();
            }
            if(!string.IsNullOrEmpty(message)){ImGui.Separator();ColoredWrap(Palette.Color(Palette.Warning),message);}
        }
        ImGui.End();
    }
    void LoadMap(MapIdentity identity)
    {
        if(loadedIdentity==identity)return;
        loadedIdentity=identity;mapProjection=null;mapTexture=null;
        mapNote="示意圖：尚未取得目前地圖資料。";
        try
        {
            if(identity.Territory==0||identity.MapId==0){mapNote="示意圖：遊戲尚未回報目前地圖 ID。";return;}
            var sheet=data.GetExcelSheet<Map>();
            if(!sheet.TryGetRow(identity.MapId,out var row)){mapNote="示意圖：目前 Map ID 無資料列。";return;}
            if(row.TerritoryType.RowId!=identity.Territory){mapNote="示意圖：目前地圖與區域 ID 不符，不套用其他地圖。";return;}
            // DiscoveryFlag is region-exploration metadata, not texture availability.
            // This layer is the local static map texture, not the game's dynamic exploration overlay.
            var projection=MapProjection.Resolve(identity,row.RowId,row.TerritoryType.RowId,row.SizeFactor,row.OffsetX,row.OffsetY,row.Id.ExtractText(),row.DiscoveryFlag);
            if(projection is null||projection.TexturePath is not {} path){mapNote="示意圖：地圖資源 ID 或比例無效。";return;}
            if(!projection.IsCalibrated(MapUtil.WorldToMap(Vector2.Zero,row),MapUtil.WorldToMap(new Vector2(100,-100),row)))
            {mapNote="示意圖：地圖座標校準未通過，不顯示可能錯位的底圖。";return;}
            if(!data.FileExists(path)){mapNote="示意圖：目前遊戲客戶端沒有此原始地圖紋理。";return;}
            mapTexture=textures.GetFromGame(path);mapProjection=projection;mapNote="地圖紋理載入中…";
        }
        catch(Exception){mapProjection=null;mapTexture=null;mapNote="示意圖：遊戲地圖資料或紋理讀取失敗。";}
    }
    void DrawMap(bool active,Vector3 center,List<Cast> actors,IReadOnlyList<MapActor> markers,MapIdentity currentMap,IReadOnlyList<StyledSegment> rules,IReadOnlyList<StyledSegment> manual,IReadOnlyList<StyledSegment> draft,IReadOnlyList<MapWaymark> fieldWaymarks,IReadOnlyList<MapTargetSign> targetSigns)
    {
        Section("即時地圖","本機觀察與回放");
        ImGui.TextWrapped("僅顯示已載入的角色與地圖，不推測未來機制。");
        ImGui.Checkbox("記錄戰場（僅記憶體）",ref mapCapture);FlowNext();
        if(ImGui.Button("清除錄製")){mapRecording.Clear();replay=false;replayIndex=0;replayDraft=null;replayEdit=false;cachedReplayLast=null;cachedReplayDraft=null;cachedReplayPreview=[];actorSearch="";}
        FlowNext();ImGui.Text($"{mapRecording.Frames.Count}/{MapRecording.Capacity} 幀");
        ImGui.TextWrapped($"錄製只保留實際已顯示的完整輪廓，非安全判定。線段記憶體 {mapRecording.StoredSegments:N0}/{MapRecording.MaxStoredSegments:N0}。");
        if(mapRecording.BudgetEvictions>0)ImGui.TextWrapped($"輪廓密集，為保留完整新幀已淘汰 {mapRecording.BudgetEvictions:N0} 筆較舊觀察。");
        if(mapRecording.Frames.Count>0)
        {
            if(ImGui.Checkbox("回放模式（地圖與草稿）",ref replay)){replayIndex=mapRecording.Frames.Count-1;mapCapture=false;mapIdentity=null;actorSearch="";livePlayerNames.Clear();}
            if(replay)
            {
                mapCapture=false;
                replayIndex=Math.Clamp(replayIndex,0,mapRecording.Frames.Count-1);
                FieldLabel("回放時間軸（每格一筆觀察）");ImGui.SliderInt("##回放時間軸",ref replayIndex,0,mapRecording.Frames.Count-1);
                if(mapRecording.At(replayIndex) is {} frame)
                {
                    currentMap=frame.Identity;markers=frame.Actors;rules=frame.Rules;manual=[];draft=[];fieldWaymarks=frame.Waymarks??[];targetSigns=frame.TargetSigns??[];
                    actors=frame.Casts.ToList();
                    center=frame.Actors.FirstOrDefault(a=>a.Kind==ActorKind.Self)?.Position??Vector3.Zero;
                    ImGui.Text($"回放：區域 {currentMap.Territory}／地圖 {currentMap.MapId}　{frame.Seconds-mapRecording.Frames[0].Seconds:F1} 秒");
                    if(frame.RuleLayerOmitted)ImGui.TextWrapped("此幀輪廓資料異常或超過上限，整層省略以避免殘缺圖形；不是場上沒有危害。");
                    foreach(var cast in frame.Casts.Where(c=>c.Enemy&&c.Casting&&c.NativeAction&&c.Action>0&&c.Territory==currentMap.Territory))
                    {
                        ImGui.PushID(cast.ObjectId.ToString());
                        ImGui.Text($"觀察讀條 {cast.Action}　NPC {cast.ObjectId:X}／名稱 ID {cast.NpcNameId}／原生比對 ID {cast.NativeNpcId}　{Math.Max(0,cast.Total-cast.Current):F1} 秒");
                        if(ImGui.Button("從讀條建立編輯草稿"))
                        {
                            var original=config.Rules.Concat(ultimate.Fights.SelectMany(f=>f.Rules))
                                .Where(r=>r.Territory==cast.Territory&&r.Action==cast.Action&&r.NpcMatches(cast))
                                .OrderByDescending(r=>r.HasNpcMatcher).FirstOrDefault();
                            replayDraft=original??new Rule(cast.Territory,cast.Action,Shape.Circle,Label:$"技能 {cast.Action}");
                            replayEdit=true;
                        }
                        ImGui.PopID();
                    }
                    if(replayDraft is not null)
                    {
                        ImGui.Checkbox("編輯回放草稿",ref replayEdit);
                        if(replayEdit){if(!replayOriginal)rules=[];draft=ReplayDraftLines();}
                    }
                }
            }
        }
        displayMarkers=markers;displayCasts=actors;
        Vector2 player=new(center.X,center.Z);
        if(mapIdentity!=currentMap){mapIdentity=currentMap;mapView.Recenter(player);}
        mapView.Track(player);
        bool follow=mapView.Follow;
        if(ImGui.Checkbox("跟隨自己",ref follow))mapView.SetFollow(follow,player);
        FlowNext();if(ImGui.Button("回到中央"))mapView.Recenter(player);
        float zoom=mapView.Zoom;
        FieldLabel("縮放（像素／距離）");if(ImGui.SliderFloat("##縮放",ref zoom,MapView.MinZoom,MapView.MaxZoom,"%.1f")){mapView.SetZoom(zoom);config.Zoom=mapView.Zoom;Save();}
        ImGui.Checkbox("遊戲地圖背景",ref showMapTexture);FlowNext();ImGui.Checkbox("隊友",ref showParty);FlowNext();ImGui.Checkbox("敵方",ref showHostile);
        ImGui.Checkbox("附近玩家",ref showNearbyPlayers);FlowNext();ImGui.Checkbox("友方／中立 NPC",ref showFriendlyNpc);
        bool showWaymarks=config.ShowFieldWaymarks;
        if(ImGui.Checkbox("場地標點 A–D／1–4",ref showWaymarks)){config.ShowFieldWaymarks=showWaymarks;Save();}
        if(showWaymarks) {
            float markerSize=config.FieldWaymarkSize;
            FieldLabel("場標大小");if(ImGui.SliderFloat("##場標大小",ref markerSize,MapFieldWaymarks.MinSize,MapFieldWaymarks.MaxSize,"%.0f")){config.FieldWaymarkSize=MapFieldWaymarks.Size(markerSize);Save();}
            ImGui.TextWrapped(replay?"場標僅顯示此錄製畫面當時已觀察的資料。":"唯讀顯示目前副本已放置的場標；不放置、不移除，也不代表安全位置。");
        }
        bool showTargetSigns=config.ShowTargetSigns;
        if(ImGui.Checkbox("角色目標標記（攻擊／束縛／禁止／圖形）",ref showTargetSigns)){config.ShowTargetSigns=showTargetSigns;Save();}
        if(showTargetSigns)ImGui.TextWrapped(replay?"只顯示此錄製畫面當時已辨識的目標標記。":"僅顯示目前已觀察角色身上的原生標記；不選敵、不放置或移除標記。");
        ImGui.Checkbox("倒下角色",ref showDead);FlowNext();ImGui.Checkbox("標籤",ref showLabels);FlowNext();ImGui.Checkbox("朝向",ref showFacing);
        ImGui.TextWrapped($"已觀察：自己 {markers.Count(a=>a.Kind==ActorKind.Self)}｜隊友 {markers.Count(a=>a.Kind==ActorKind.Party)}｜敵人 {markers.Count(a=>a.Kind==ActorKind.Hostile)}｜附近玩家 {markers.Count(a=>a.Kind==ActorKind.OtherPlayer)}｜友方／中立 NPC {markers.Count(a=>a.Kind==ActorKind.FriendlyNpc)}");
        if(!replay&&mapSourceCount>markers.Count)ImGui.TextWrapped($"本機共有 {mapSourceCount} 個符合條件的已載入物件，地圖上限 {MapRecording.MaxActors}，優先自己／隊友／敵方。");
        if(markers.All(a=>a.Kind==ActorKind.Self))ImGui.TextWrapped(replay?"本次回放快照沒有其他已觀察角色。":active?"本機目前未觀察到其他符合條件的角色；可能尚未載入、不可選取或不在附近。不是整張地圖只有自己。":"未連線或切換區域中；無即時角色資料。");
        if(ImGui.Button("縮放至已觀察角色"))fitObserved=true;
        if(showMapTexture)
        {
            FlowNext();if(ImGui.Button("重新讀取底圖")){loadedIdentity=null;mapTexture=null;mapProjection=null;}
            LoadMap(currentMap);
        }
        var size=new Vector2(Math.Max(160,ImGui.GetContentRegionAvail().X),ReadingLayout.MapHeight(ImGui.GetContentRegionAvail().Y-2*ImGui.GetFontSize(),ImGui.GetFontSize()));
        if(fitObserved){fitObserved=false;if(mapView.Fit(markers.Where(MapMarkerVisible),size)){config.Zoom=mapView.Zoom;Save();}else message="目前沒有足夠的可顯示角色可框選。";}
        var pos=ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##arena",size);
        var dl=ImGui.GetWindowDrawList();var end=pos+size;var mid=pos+size/2;
        if(ImGui.IsItemHovered() || ImGui.IsItemActive())
        {
            var io=ImGui.GetIO();
            if(ImGui.IsMouseDragging(ImGuiMouseButton.Left))mapView.Pan(io.MouseDelta);
            if(io.MouseWheel!=0){mapView.ZoomAt(MathF.Pow(1.15f,io.MouseWheel),ImGui.GetMousePos()-mid);config.Zoom=mapView.Zoom;}
        }
        Vector2 Point(Vector3 p)=>mapView.Screen(new(p.X,p.Z),mid);
        dl.AddRectFilled(pos,end,Palette.Packed(Palette.Window),8);dl.PushClipRect(pos,end,true);
        bool real=false;
        string layerNote=!showMapTexture?"示意圖：已關閉地圖背景。":mapNote;
        if(showMapTexture&&mapProjection is {} projection&&mapTexture is {} texture)
        {
            if(!markers.Any(m=>m.Kind==ActorKind.Self&&m.Valid))
                layerNote="示意圖：尚未取得角色定位，不能校準底圖。";
            else if(!projection.IsInMap(player))
                layerNote="示意圖：角色世界座標不在所選地圖範圍內。";
            else try
            {
                if(!texture.TryGetWrap(out var wrap,out var textureError))
                    layerNote=textureError is null?"示意圖：地圖紋理載入中。":"示意圖：地圖紋理載入失敗，可重新讀取底圖。";
                else if(wrap.Width!=2048||wrap.Height!=2048)
                    layerNote=$"示意圖：地圖紋理尺寸 {wrap.Width} × {wrap.Height} 不符合支援比例。";
                else
                {
                    var tl=mapView.Screen(projection.UvToWorld(Vector2.Zero),mid);
                    var br=mapView.Screen(projection.UvToWorld(Vector2.One),mid);
                    dl.AddImage(wrap.Handle,tl,br,Vector2.Zero,Vector2.One);
                    real=true;
                    layerNote=$"遊戲原圖：{projection.AssetId}（Map {currentMap.MapId}）；不含探索遮罩、原生地圖圖示或碰撞判定。";
                }
            }catch(Exception){layerNote="示意圖：地圖紋理無法繪製，可重新讀取底圖。";}
        }
        if(!real)
        {
            float step=mapView.Zoom<1?100:mapView.Zoom<3?25:10;
            float startX=MathF.Floor((mapView.Center.X-size.X/2/mapView.Zoom)/step)*step;
            float startZ=MathF.Floor((mapView.Center.Y-size.Y/2/mapView.Zoom)/step)*step;
            for(float x=startX;x<=mapView.Center.X+size.X/2/mapView.Zoom;x+=step)
            {float sx=mapView.Screen(new(x,0),mid).X;dl.AddLine(new(sx,pos.Y),new(sx,end.Y),Palette.Packed(Palette.Grid),1);}
            for(float z=startZ;z<=mapView.Center.Y+size.Y/2/mapView.Zoom;z+=step)
            {float sy=mapView.Screen(new(0,z),mid).Y;dl.AddLine(new(pos.X,sy),new(end.X,sy),Palette.Packed(Palette.Grid),1);}
        }
        void Lines(IReadOnlyList<StyledSegment> lines){foreach(var l in lines)dl.AddLine(Point(l.Segment.A),Point(l.Segment.B),l.Color,2);}
        Lines(rules);Lines(manual);Lines(draft);
        int waymarksShown=0;
        if(config.ShowFieldWaymarks&&(replay||active))
        foreach(var mark in fieldWaymarks)
        {
            if(!mark.Valid)continue;
            var point=Point(mark.Position);float half=MapFieldWaymarks.Size(config.FieldWaymarkSize);
            if(!float.IsFinite(point.X)||!float.IsFinite(point.Y)||point.X<pos.X||point.X>end.X||point.Y<pos.Y||point.Y>end.Y)continue;
            // A neutral outlined label, not an arena mechanic or a player marker.
            var label=mark.Label;var extent=ImGui.CalcTextSize(label);
            half=Math.Max(half,Math.Max(extent.X,extent.Y)*.5f+2);
            var a=point-new Vector2(half);var b=point+new Vector2(half);
            dl.AddRectFilled(a,b,0xE8201620,3);
            dl.AddRect(a,b,0xFFECC7A5,3,ImDrawFlags.None,2);
            dl.AddText(ImGui.GetFont(),ImGui.GetFontSize(),point-extent*.5f,0xFFFFFFFF,label);
            waymarksShown++;
        }
        int shown=0,targetSignsShown=0;
        foreach(var marker in markers)
        {
            if(!MapMarkerVisible(marker))continue;
            var p=Point(marker.Position);if(p.X<pos.X||p.X>end.X||p.Y<pos.Y||p.Y>end.Y)continue;shown++;
            uint col=MapActorColor(marker);
            if(marker.Kind==ActorKind.Self)dl.AddTriangleFilled(p+new Vector2(0,-8),p+new Vector2(-7,6),p+new Vector2(7,6),col);
            else if(marker.Kind==ActorKind.Party)dl.AddRectFilled(p-new Vector2(5),p+new Vector2(5),col);
            else if(marker.Kind==ActorKind.OtherPlayer)
            {
                dl.AddTriangleFilled(p+new Vector2(0,-6),p+new Vector2(-6,0),p+new Vector2(6,0),col);
                dl.AddTriangleFilled(p+new Vector2(0,6),p+new Vector2(-6,0),p+new Vector2(6,0),col);
            }
            else if(marker.Kind==ActorKind.FriendlyNpc)dl.AddCircle(p,6,col,20,2);
            else dl.AddCircleFilled(p,5,col,20);
            if(showFacing){var d=new Vector2(MathF.Sin(marker.Facing),MathF.Cos(marker.Facing));dl.AddLine(p,p+d*13,col,2);}
            if(marker.Id==selected && !replay)dl.AddCircle(p,10,0xFFFFFFFF,20,1.5f);
            if(config.ShowTargetSigns&&(replay||active))
            {
                var labels=targetSigns.Where(s=>s.Valid&&s.TargetId==marker.Id).Select(s=>s.Label).ToArray();
                if(labels.Length>0)
                {
                    string badge=string.Join("／",labels);
                    var extent=ImGui.CalcTextSize(badge);var bp=p-new Vector2(extent.X*.5f,extent.Y+11);
                    if(float.IsFinite(bp.X)&&float.IsFinite(bp.Y)){
                        dl.AddRectFilled(bp-new Vector2(3,2),bp+extent+new Vector2(3,2),0xE8201620,3);
                        dl.AddRect(bp-new Vector2(3,2),bp+extent+new Vector2(3,2),0xFF85D8FF,3,ImDrawFlags.None,1.5f);
                        dl.AddText(ImGui.GetFont(),ImGui.GetFontSize(),bp,0xFFFFFFFF,badge);
                        targetSignsShown+=labels.Length;
                    }
                }
            }
            if(showLabels)
            {
                string label=DisplayActorName(marker)+(marker.Casting&&marker.Kind==ActorKind.Hostile?$" 技能 {marker.Action}":"");
                var lp=p+new Vector2(8,-ImGui.GetFontSize()/2);var extent=ImGui.CalcTextSize(label);
                dl.AddRectFilled(lp-new Vector2(2,1),lp+extent+new Vector2(2,1),0xDF101623,3);
                dl.AddText(ImGui.GetFont(),ImGui.GetFontSize(),lp,0xFFFFFFFF,label);
            }
        }
        dl.PopClipRect();
        dl.AddRect(pos,end,Palette.Packed(Palette.Border),8);
        ImGui.TextWrapped($"區域 {currentMap.Territory}｜Map {currentMap.MapId}｜{layerNote}");
        if(config.ShowTargetSigns)ImGui.TextWrapped($"目標標記：顯示 {targetSignsShown}／{targetSigns.Count} 個已辨識標記");
        if(config.ShowFieldWaymarks)ImGui.TextWrapped($"場標：顯示 {waymarksShown}／{fieldWaymarks.Count} 個已觀察標點（非安全提示）");
        ImGui.TextWrapped($"畫布內 {shown} 個標記，已啟用篩選 {markers.Count(MapMarkerVisible)} 個；若標記在畫布外可縮放至已觀察角色。");
        ImGui.TextWrapped("綠三角＝自己、藍方形＝隊友、紅圓＝敵方、紫菱形＝附近玩家、金色空心圓＝友方／中立 NPC。");
    }
    IReadOnlyList<StyledSegment> ReplayDraftLines()
    {
        if(replayDraft is null||mapRecording.Frames.Count==0)return [];
        var last=mapRecording.Frames[^1];
        if(cachedReplayDraft!=replayDraft||cachedReplayIndex!=replayIndex||!ReferenceEquals(cachedReplayLast,last))
        {
            cachedReplayDraft=replayDraft;cachedReplayIndex=replayIndex;cachedReplayLast=last;
            cachedReplayPreview=ReplayEditing.Preview(mapRecording.Frames,replayIndex,replayDraft);
        }
        return cachedReplayPreview;
    }
    void DrawReplayEditor(MapFrame frame)
    {
        var r=replayDraft!;
        Section("回放微調（只改草稿）");
        ImGui.TextWrapped($"區域 {r.Territory}／技能 {r.Action}；使用錄製讀條重算，沒有觀察就不顯示。原始輪廓及範本不變。");
        ImGui.Checkbox("同時顯示原始錄製輪廓",ref replayOriginal);
        ImGui.TextWrapped("錄製輪廓僅保留當時實際顯示的部分，不代表全場危害。");
        int sh=(int)r.Shape;FieldLabel("形狀");if(ImGui.Combo("##replay-shape",ref sh,Shapes,Shapes.Length))r=r with{Shape=(Shape)sh};
        float Edit(string name,float value){FieldLabel(name);ImGui.InputFloat("##"+name,ref value);return value;}
        string title=r.Label;FieldLabel("草稿名稱");if(ImGui.InputText("##replay-label",ref title,128))r=r with{Label=CleanLabel(title)};
        if(sh is 0 or 1 or 2 or 5 or 7)r=r with{Radius=Edit("外半徑",r.Radius)};
        if(sh==1)r=r with{Inner=Edit("內半徑",r.Inner)};
        if(sh==2)r=r with{Angle=Edit("扇形角度",r.Angle)};
        if(sh is 3 or 6)r=r with{Width=Edit("寬度",r.Width)};
        if(sh is 3 or 4 or 6 or 7)r=r with{Length=Edit("向前長度",r.Length)};
        if(r.HasNpcMatcher)
        {
            ImGui.TextWrapped(r.RequiredNativeNpcId!=0?$"原生 NPC ID {r.RequiredNativeNpcId}":$"NPC 名稱 ID {r.RequiredNpcNameId}");
            bool rotate=r.NpcRotateOffset;ImGui.Checkbox("原圖偏移隨敵方轉向##replay",ref rotate);
            r=r with{NpcOffX=Edit("原圖 X 偏移",r.NpcOffX),NpcOffY=Edit("原圖水平 Y",r.NpcOffY),NpcOffZ=Edit("原圖高度 Z",r.NpcOffZ),NpcExtraRadians=Edit("原圖附加旋轉（弧度）",r.NpcExtraRadians),NpcRotateOffset=rotate};
        }
        int anchor=(int)r.Anchor;FieldLabel("定位");if(ImGui.Combo("##replay-anchor",ref anchor,Anchors,Anchors.Length))r=r with{Anchor=(Anchor)anchor,FixedX=0,FixedY=0,FixedZ=0,Heading=0,Delay=0,Duration=0};
        if(r.Anchor==Anchor.Fixed)
        {
            if(ImGui.Button("以此幀施法者位置起算")&&frame.Casts.FirstOrDefault(c=>c.Action==r.Action&&c.Territory==r.Territory) is {} cast)
                r=r with{FixedX=cast.Center.X,FixedY=cast.Center.Y,FixedZ=cast.Center.Z};
            r=r with{FixedX=Edit("固定 X",r.FixedX),FixedY=Edit("固定 Y",r.FixedY),FixedZ=Edit("固定 Z",r.FixedZ)};
        }
        if(r.Anchor is not (Anchor.NativeSelfCast or Anchor.NativeObservedTarget))
            r=r with{Heading=Edit("方向偏移（度）",r.Heading),Delay=Edit("首次觀察延遲（秒）",r.Delay),Duration=Edit("持續（0＝讀條中）",r.Duration)};
        else ImGui.TextWrapped("原生定位須保留零偏移／延遲／持續時間。");
        var tint=ImGui.ColorConvertU32ToFloat4(r.Color);if(ImGui.ColorEdit4("草稿顏色",ref tint))r=r with{Color=ImGui.ColorConvertFloat4ToU32(tint)};
        replayDraft=r;
        if(!r.Valid)ColoredWrap(Palette.Color(Palette.Warning),"草稿條件或幾何無效，無預覽。");
        if(ImGui.Button("另存成停用自訂規則"))
        {
            if(r.RequiredNativeNpcId!=0&&!mapRecording.Frames.Any(f=>f.Identity.Territory==r.Territory&&f.Casts.Any(c=>DrawEngine.Matches(r with{Enabled=true},c))))
                message="此原生 NPC 草稿沒有相符的錄製證據，未另存。";
            else if(ReplayEditing.CopyForSave(r,config.Rules) is {} copy){config.Rules.Add(copy);Save();message="已另存至「回放編輯」，預設停用；原始範本未改。";}
            else message="草稿無效、重複或規則數已達上限。";
        }
        FlowNext();if(ImGui.Button("結束微調"))replayEdit=false;
    }
    bool MapMarkerVisible(MapActor marker)=>MapRecording.Visible(marker,showParty,showHostile,showNearbyPlayers,showFriendlyNpc,showDead);
    void MatchChildReadingScale()
    {
        // Child windows may inherit parent scaling depending on host ImGui version.
        // Start at local 1x, then match the main workspace's actual font size once for this draw.
        ImGui.SetWindowFontScale(1);
        ImGui.SetWindowFontScale(ReadingLayout.ChildScale(workspaceFontSize,ImGui.GetFontSize()));
    }
    static void FlowNext(float minEm=12)
    {
        float right=ImGui.GetCursorScreenPos().X+ImGui.GetContentRegionAvail().X;
        if(right-ImGui.GetItemRectMax().X>=minEm*ImGui.GetFontSize())ImGui.SameLine();
    }
    static void ColoredWrap(Vector4 color,string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text,color);ImGui.TextWrapped(text);ImGui.PopStyleColor();
    }
    static void FieldLabel(string text){ImGui.TextWrapped(text);ImGui.SetNextItemWidth(-1);}
    void Section(string title,string description="")
    {
        ImGui.Spacing();ColoredWrap(Palette.Color(Palette.Accent),title);
        if(!string.IsNullOrWhiteSpace(description)){ImGui.PushStyleColor(ImGuiCol.Text,Palette.Color(Palette.Muted));ImGui.TextWrapped(description);ImGui.PopStyleColor();}
        ImGui.Separator();
    }
    void CenteredHomeText(string text,float scale,uint ink)
    {
        float font=ImGui.GetFontSize(),target=font*scale;
        float width=ImGui.GetContentRegionAvail().X,originalX=ImGui.GetCursorPosX();
        float TextWidth(string t)=>ImGui.CalcTextSize(t).X*scale;
        foreach(var line in HomeCardLayout.Wrap(text,Math.Max(1,width),TextWidth))
        {
            ImGui.SetCursorPosX(originalX+HomeOverviewLayout.Center(width,TextWidth(line)));
            var pos=ImGui.GetCursorScreenPos();
            ImGui.GetWindowDrawList().AddText(ImGui.GetFont(),target,pos,ink,line);
            ImGui.Dummy(new Vector2(Math.Min(width,TextWidth(line)),target*1.12f));
            ImGui.SetCursorPosX(originalX);
        }
    }
    void DrawBrandHero()
    {
        // Retain the original embedded logo and attribution. The link stays in
        // package/repository metadata, not as a redundant home clipboard control.
        float width=ImGui.GetContentRegionAvail().X,font=ImGui.GetFontSize();
        if(width<=0||font<=0)return;
        var texture=homeIcon is {} icon&&icon.TryGetWrap(out var wrap,out _)?wrap:null;
        var initial=HomeHeroLayout.Measure(width,font,texture is not null);
        float Measure(string t,float size)=>ImGui.CalcTextSize(t).X*size/font;
        var blocks=new List<(string Text,float Font,uint Ink)>{
            ("Xaiver Draw",font*1.45f,Palette.Packed(Palette.Accent)),
            ("本機機制視覺化與自訂繪圖",font,Palette.Packed(Palette.Text))};
        blocks.AddRange(HomeHeroLayout.Attribution(typeof(Plugin).Assembly.GetName().Version?.ToString()??"",initial.TextWidth,
            t=>Measure(t,font)).Select(line=>(line,font,Palette.Packed(Palette.Muted))));
        var lines=new List<(string Text,float Font,float Height,uint Ink)>();
        foreach(var block in blocks)
        {
            float lineHeight=Math.Max(block.Font*1.15f,ImGui.GetTextLineHeight()*block.Font/font);
            foreach(var line in HomeCardLayout.Wrap(block.Text,initial.TextWidth,t=>Measure(t,block.Font)))
                lines.Add((line,block.Font,lineHeight,block.Ink));
        }
        var layout=HomeHeroLayout.Measure(width,font,texture is not null,lines.Sum(l=>l.Height));
        float originalX=ImGui.GetCursorPosX();
        ImGui.SetCursorPosX(originalX+layout.Left);
        ImGui.Dummy(new Vector2(layout.Width,layout.Height));
        var origin=ImGui.GetItemRectMin();var dl=ImGui.GetWindowDrawList();
        if(texture is not null&&layout.LogoSize>0)
        {
            var a=origin+new Vector2(layout.LogoX,layout.LogoY);
            // The embedded logo is square (256x256); display it uncropped.
            dl.AddImage(texture.Handle,a,a+new Vector2(layout.LogoSize),Vector2.Zero,Vector2.One);
        }
        float y=layout.TextY;
        foreach(var line in lines)
        {
            float x=layout.TextX+(layout.SideBySide?0:HomeOverviewLayout.Center(layout.TextWidth,Measure(line.Text,line.Font)));
            dl.AddText(ImGui.GetFont(),line.Font,origin+new Vector2(x,y),line.Ink,line.Text);
            y+=line.Height;
        }
        ImGui.SetCursorPosX(originalX);
    }
    void DrawGlobalSwitch(bool active,int observedNpcCount)
    {
        bool enabled=config.Enabled;
        if(ImGui.Checkbox("啟用讀條規則",ref enabled)){config.Enabled=enabled;Save();}
        FlowNext();ImGui.TextWrapped(active?$"目前區域 ID：{client.TerritoryType}｜敵方 NPC：{observedNpcCount}":"未連線／轉區：離線設計預覽");
        ImGui.TextWrapped("僅視覺預覽，不是正式傷害判定；無自動操作。");
        if(active&&ownBudgetWarning is {} warning)ColoredWrap(Palette.Color(Palette.Warning),warning);
    }
    bool DashboardInDuty()=>condition[ConditionFlag.BoundByDuty]||condition[ConditionFlag.BoundByDuty56]||condition[ConditionFlag.BoundByDuty95];
    ModuleSelectionStatus DashboardModules()=>WorkspaceDashboard.Summarize(ultimate,config.Enabled,config.EnabledUltimateDuties,UltimateSelection);
    void DrawModuleSelectionStatus()
    {
        var status=DashboardModules();
        if(status.CatalogAvailable)
            ImGui.TextWrapped($"副本總開關 {status.DutiesSelected}/{status.DutiesTotal}｜規則已選 {status.RulesSelected}/{status.RulesTotal}｜通過設定開關 {status.RulesAllowedBySwitches}（仍需實際觀察條件）");
        else ColoredWrap(Palette.Color(Palette.Warning),"內建資料包檢查失敗，所有內建機制停用。");
    }
    void DrawHome(bool active)
    {
        // Compact home metrics are local to this tab; other workspaces retain existing theme spacing.
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new Vector2(7,4));
        try
        {
            DrawBrandHero();
            ImGui.Spacing();
            foreach(var entry in WorkspaceDashboard.Shortcuts)
            {
                ImGui.PushID(entry.Destination);
                if(DrawWorkspaceCard(entry.Title,entry.Detail,entry.Destination))
                {if(entry.Destination==6)OpenSettingsPage();else nav=entry.Destination;}
                ImGui.PopID();
            }
            ImGui.Spacing();
            var summary=DashboardModules();
            CenteredHomeText($"全域讀條：{(config.Enabled?"啟用":"停用")}｜已選 {summary.RulesSelected}/{summary.RulesTotal}｜{(active?$"區域 {client.TerritoryType}":"等待遊戲資料")}",1,Palette.Packed(Palette.Muted));
            CenteredHomeText("內建機制非完整覆蓋；詳細狀態與全域開關請見設定。",1,Palette.Packed(Palette.Muted));
            if(active&&ownBudgetWarning is {} warning)ColoredWrap(Palette.Color(Palette.Warning),warning);
        }
        finally{ImGui.PopStyleVar();}
        // No fixed-height child: the original native window scrolls naturally at larger DPI and smaller heights.
    }
    bool DrawWorkspaceCard(string title,string detail,int destination)
    {
        float font=ImGui.GetFontSize(),available=ImGui.GetContentRegionAvail().X,originalX=ImGui.GetCursorPosX();
        float nativeLine=ImGui.GetTextLineHeight();
        if(available<=0)return false;
        var initial=HomeOverviewLayout.Measure(available,font,nativeLine:nativeLine);
        float TextWidth(string text,float target)=>ImGui.CalcTextSize(text).X*target/font;
        var titleLines=HomeCardLayout.Wrap(title,initial.TextWidth,t=>TextWidth(t,initial.TitleFont));
        var detailLines=HomeCardLayout.Wrap(detail,initial.TextWidth,t=>TextWidth(t,initial.DetailFont));
        var layout=HomeOverviewLayout.Measure(available,font,titleLines.Count,detailLines.Count,nativeLine);
        ImGui.SetCursorPosX(originalX+layout.Left);
        bool pressed=ImGui.Button("##home-row",new Vector2(layout.Width,layout.Height));
        var a=ImGui.GetItemRectMin();var b=ImGui.GetItemRectMax();
        var dl=ImGui.GetWindowDrawList();var p=Palette;
        dl.PushClipRect(a,b,true);
        try
        {
            if(layout.ShowGlyphs)
            {
                var center=a+new Vector2(layout.Padding+layout.IconSize/2,layout.Height/2);
                WorkspaceCardIcons.Draw(dl,destination,center,layout.IconSize*.88f,p.Packed(p.Accent));
                var arrow=a+new Vector2(layout.ChevronX,layout.Height/2);
                float half=font*.25f;
                dl.AddLine(arrow+new Vector2(-half,-half*1.45f),arrow+new Vector2(half,0),p.Packed(p.Muted),Math.Max(1.5f,font*.1f));
                dl.AddLine(arrow+new Vector2(half,0),arrow+new Vector2(-half,half*1.45f),p.Packed(p.Muted),Math.Max(1.5f,font*.1f));
            }
            var textPos=a+new Vector2(layout.TextX,layout.TextTop);
            foreach(var line in titleLines)
            {
                dl.AddText(ImGui.GetFont(),layout.TitleFont,textPos,p.Packed(p.Text),line);textPos.Y+=layout.TitleLine;
            }
            foreach(var line in detailLines)
            {
                dl.AddText(ImGui.GetFont(),layout.DetailFont,textPos,p.Packed(p.Muted),line);textPos.Y+=layout.DetailLine;
            }
        }
        finally{dl.PopClipRect();}
        ImGui.SetCursorPosX(originalX);
        return pressed;
    }
    static uint MapActorColor(MapActor actor)=>actor.Dead?0xFF909090:actor.Kind switch
    {
        ActorKind.Self=>0xFF7FEA8E,ActorKind.Party=>0xFFFFBB55,ActorKind.OtherPlayer=>0xFFE8A0DD,
        ActorKind.FriendlyNpc=>0xFF76D4FF,_=>actor.Casting?0xFF447DFF:0xFF7777EF
    };
    void DrawActorPanel()
    {
        if(replay&&replayEdit&&replayDraft is not null&&mapRecording.At(replayIndex) is {} frame)DrawReplayEditor(frame);
        Section(replay?"回放角色（唯讀）":"即時角色");
        FieldLabel("搜尋角色／ID");ImGui.InputText("##搜尋角色／ID",ref actorSearch,128);
        if(!replay&&ImGui.Button("回到自己"))selected=0;
        foreach(var a in displayMarkers.Where(a=>MatchesText($"{DisplayActorName(a)} {a.Action} {a.Id:X}",actorSearch)))
        {
            if(!MapMarkerVisible(a))continue;
            ImGui.PushID(a.Id.ToString());
            ImGui.PushStyleColor(ImGuiCol.Text,MapActorColor(a));
            ImGui.TextWrapped(DisplayActorName(a));ImGui.PopStyleColor();
            if(!replay&&a.Kind==ActorKind.Hostile&&ImGui.Button(selected==a.Id?"已選取":"選取角色"))selected=a.Id;
            if(a.Hp>=0)ImGui.ProgressBar(Math.Clamp(a.Hp/100,0,1),new Vector2(-1,ImGui.GetFrameHeight()),$"{a.Hp:F0}%");else ImGui.Text("HP 未知");
            if(a.Casting)ImGui.Text($"讀條技能 {a.Action}");
            var c=displayCasts.FirstOrDefault(c=>c.ObjectId==a.Id&&c.Casting&&c.NativeAction);
            if(!replay&&c is not null&&ImGui.Button("帶入規則"))Populate(c.Territory,c.Action);
            ImGui.PopID();
        }
    }
    static bool MatchesText(string text,string filter)=>string.IsNullOrWhiteSpace(filter)||text.Contains(filter,StringComparison.OrdinalIgnoreCase);
    static string KindName(FightKind k)=>k switch{FightKind.CastStart=>"讀條開始",FightKind.CastVisible=>"首次看到讀條",FightKind.CastStop=>"讀條停止",FightKind.StatusGain=>"狀態新增",FightKind.StatusLoss=>"狀態消失",FightKind.Death=>"倒下",FightKind.Revive=>"復原",FightKind.WaymarkPlaced=>"場標新增",FightKind.WaymarkMoved=>"場標移動",FightKind.WaymarkRemoved=>"場標移除",FightKind.TargetSignPlaced=>"目標標記新增",FightKind.TargetSignChanged=>"目標標記換人",FightKind.TargetSignRemoved=>"目標標記移除",_=>"未確認"};
    void DrawFightLog(bool active)
    {
        Section("戰鬥記錄","篩選與本機匯出");
        ImGui.TextWrapped("本機觀察，非伺服器封包、命中、傷害或機制判定。戰鬥紀錄及回放不保存角色姓名與帳號；即時地圖名稱僅供當前畫面顯示。");
        ImGui.Checkbox("啟用記錄",ref fightEnabled);FlowNext();ImGui.Checkbox("僅副本",ref dutyOnly);FlowNext();ImGui.Checkbox("暫停",ref fightPaused);
        bool recordFieldWaymarks=config.RecordFieldWaymarks;
        if(ImGui.Checkbox("記錄場標變更",ref recordFieldWaymarks)){config.RecordFieldWaymarks=recordFieldWaymarks;Save();}
        bool recordSigns=config.RecordTargetSigns;
        if(ImGui.Checkbox("記錄角色目標標記變更",ref recordSigns)){config.RecordTargetSigns=recordSigns;Save();}
        if(recordSigns)ImGui.TextWrapped("僅本人、隊友及已觀察敵人；原生槽位空白才判定移除，目標失聯不當作移除。");
        if(recordFieldWaymarks)ImGui.TextWrapped("只記錄連續、有效副本場標快照間的新增、位置變更及移除；初次觀察、回放、暫停、轉場與失聯不產生事件。");
        ImGui.TextWrapped($"目前：{WorkspaceDashboard.FightRecord(fightEnabled,fightPaused,dutyOnly,active,DashboardInDuty())}｜戰鬥段落 {fight.Pulls.Count}｜已觀察事件 {fight.Events.Count}");
        ImGui.Checkbox("自動捲動",ref autoScroll);FlowNext();if(ImGui.Button("跳到最新")){jumpLatest=true;pullFilter=-1;}
        FlowNext();if(ImGui.Button("清空戰鬥記錄"))ImGui.OpenPopup("清空記錄?");
        if(ImGui.BeginPopupModal("清空記錄?")){MatchChildReadingScale();ImGui.Text("清除本機記憶體記錄？");if(ImGui.Button("清除")){fight.Clear();pullFilter=-1;ImGui.CloseCurrentPopup();}FlowNext();if(ImGui.Button("取消"))ImGui.CloseCurrentPopup();ImGui.EndPopup();}
        string[] categories=["全部","讀條","狀態","生死","場地標點","角色目標標記"];
        int category=categoryFilter+1;FieldLabel("事件分類");if(ImGui.Combo("##事件分類",ref category,categories,categories.Length)){categoryFilter=category-1;kindFilter=-1;}
        string[] eventKinds=["全部","讀條開始","首次看到讀條","讀條停止","狀態新增","狀態消失","倒下","復原","場標新增","場標移動","場標移除","目標標記新增","目標標記換人","目標標記移除"];
        int kind=kindFilter+1;FieldLabel("事件種類");if(ImGui.Combo("##事件種類",ref kind,eventKinds,eventKinds.Length))kindFilter=kind-1;
        FieldLabel("來源、目標或技能／狀態 ID");ImGui.InputText("##來源、目標或技能／狀態 ID",ref fightSearch,128);
        ImGui.TextWrapped("表格時間為段落起始後秒數；匯出保留本次外掛工作階段的單調時間。");
        var filtered=fight.Events.Where(e=>(pullFilter<0||e.Pull==pullFilter)&&(kindFilter<0||(int)e.Kind==kindFilter)&&FightRecorder.MatchesCategory(e,categoryFilter)&&MatchesText($"{e.Source} {e.Target} {e.Id} {e.Detail}",fightSearch)).ToArray();
        if(ImGui.Button("複製文字"))ImGui.SetClipboardText(FightRecorder.ExportText(filtered));
        FlowNext();if(ImGui.Button("複製 JSON"))ImGui.SetClipboardText(FightRecorder.ExportJson(filtered));
        FlowNext();ImGui.Text($"{filtered.Length}/{fight.Events.Count}");
        void PullSelector()
        {
            FieldLabel("戰鬥段落");
            var chosen=fight.Pulls.FirstOrDefault(p=>p.Number==pullFilter);
            string caption=chosen is null?"全部段落":$"#{chosen.Number} {(chosen.Combat?"戰鬥":"非戰鬥")}";
            if(ImGui.BeginCombo("##戰鬥段落",caption))
            {
                if(ImGui.Selectable("全部段落",pullFilter<0))pullFilter=-1;
                foreach(var p in fight.Pulls.Reverse())if(ImGui.Selectable($"#{p.Number} {(p.Combat?"戰鬥":"非戰鬥")}｜{p.Zone.Territory}",pullFilter==p.Number))pullFilter=p.Number;
                ImGui.EndCombo();
            }
        }
        void PullList()
        {
            ImGui.TextWrapped("戰鬥段落");
            if(ImGui.Selectable("全部段落",pullFilter<0))pullFilter=-1;
            foreach(var p in fight.Pulls.Reverse())
            {
                if(ImGui.Selectable($"#{p.Number} {(p.Combat?"戰鬥":"非戰鬥")}",pullFilter==p.Number))pullFilter=p.Number;
                ImGui.TextWrapped($"區域 {p.Zone.Territory}");
            }
        }
        void EventTable()
        {
            float font=ImGui.GetFontSize(),width=ReadingLayout.LogTableWidth(font);
            float height=ReadingLayout.PanelHeight(ImGui.GetContentRegionAvail().Y,font,true);
            if(ImGui.BeginTable("event-rows",5,ImGuiTableFlags.RowBg|ImGuiTableFlags.BordersInnerV|ImGuiTableFlags.Resizable|ImGuiTableFlags.ScrollX|ImGuiTableFlags.ScrollY,
                                new Vector2(0,height),width))
            {
                MatchChildReadingScale();
                var names=new[]{"時間","來源","事件","目標","細節"};
                float[] units=[6,11,10,11,19];
                for(int i=0;i<names.Length;i++)ImGui.TableSetupColumn(names[i],ImGuiTableColumnFlags.WidthFixed,font*units[i]);
                ImGui.TableHeadersRow();
                foreach(var e in filtered)
                {
                    ImGui.TableNextRow();ImGui.TableNextColumn();ImGui.Text($"{e.Time-(fight.Pulls.FirstOrDefault(p=>p.Number==e.Pull)?.Start??0):F2}");
                    ImGui.TableNextColumn();ImGui.TextWrapped(e.Source);ImGui.TableNextColumn();ImGui.TextWrapped(KindName(e.Kind));
                    ImGui.TableNextColumn();ImGui.TextWrapped(e.Target);ImGui.TableNextColumn();ImGui.TextWrapped($"{e.Id}　{e.Detail}");
                }
                if(jumpLatest||autoScroll&&filtered.LastOrDefault()!=lastLogEvent){ImGui.SetScrollHereY(1);jumpLatest=false;}
                lastLogEvent=filtered.LastOrDefault();ImGui.EndTable();
            }
        }
        if(ReadingLayout.Split(ImGui.GetContentRegionAvail().X,ImGui.GetFontSize()) && ImGui.BeginTable("log-layout",2,ImGuiTableFlags.Resizable))
        {
            ImGui.TableSetupColumn("戰鬥段落",ImGuiTableColumnFlags.WidthStretch,1);ImGui.TableSetupColumn("明細",ImGuiTableColumnFlags.WidthStretch,4);
            ImGui.TableNextColumn();PullList();ImGui.TableNextColumn();EventTable();ImGui.EndTable();
        }
        else {PullSelector();EventTable();}
        if(ImGui.CollapsingHeader("舊版敵方讀條觀察（精簡）"))DrawObservations();
    }
    string ZoneName(uint id)
    {
        try{if(data.GetExcelSheet<TerritoryType>().TryGetRow(id,out var row)){var name=row.PlaceName.Value.Name.ExtractText();if(!string.IsNullOrWhiteSpace(name))return $"{name}（{id}）";}}catch(Exception){}
        return $"區域 {id}";
    }
    void DrawObservedLibrary()
    {
        Section("本機觀察資料","依區域整理");
        ImGui.TextWrapped("讀條可建立草稿，狀態暫不支援作為觸發條件。");
        var entries=fight.Events.Where(FightRecorder.IsCatalogEvidence).GroupBy(e=>(e.Zone.Territory,e.Id,Status:e.Kind is FightKind.StatusGain or FightKind.StatusLoss)).ToArray();
        void ZoneSelector()
        {
            FieldLabel("區域");
            if(ImGui.BeginCombo("##區域",libraryZone<0?"所有區域":ZoneName((uint)libraryZone)))
            {
                if(ImGui.Selectable("所有區域",libraryZone<0))libraryZone=-1;
                foreach(var z in entries.Select(e=>e.Key.Territory).Distinct().Order())if(ImGui.Selectable($"{ZoneName(z)}##{z}",libraryZone==(int)z))libraryZone=(int)z;
                ImGui.EndCombo();
            }
        }
        void ZoneList()
        {
            ImGui.TextWrapped("區域");
            if(ImGui.Selectable("所有區域",libraryZone<0))libraryZone=-1;
            foreach(var z in entries.Select(e=>e.Key.Territory).Distinct().Order())
            {
                if(ImGui.Selectable($"區域 {z}",libraryZone==(int)z))libraryZone=(int)z;
                ImGui.TextWrapped(ZoneName(z));
            }
        }
        void ObservedEntries()
        {
            FieldLabel("搜尋技能／狀態 ID");ImGui.InputText("##搜尋技能／狀態 ID",ref librarySearch,128);
            foreach(var g in entries.Where(g=>(libraryZone<0||g.Key.Territory==(uint)libraryZone)&&MatchesText($"{g.Key.Id} {g.First().Source}",librarySearch)))
            {
                ImGui.PushID($"{g.Key.Territory}/{g.Key.Id}/{g.Key.Status}");
                ImGui.TextWrapped($"{(g.Key.Status?"狀態":"技能")} {g.Key.Id}｜{g.First().Source}｜{g.Count()}");
                if(!g.Key.Status){FlowNext(13);if(ImGui.Button("建立快速規則草稿"))Populate(g.Key.Territory,g.Key.Id);}else ImGui.TextWrapped("尚不支援狀態觸發");
                ImGui.PopID();
            }
        }
        if(ReadingLayout.Split(ImGui.GetContentRegionAvail().X,ImGui.GetFontSize()) && ImGui.BeginTable("lib-observed",2,ImGuiTableFlags.Resizable))
        {
            ImGui.TableSetupColumn("區域",ImGuiTableColumnFlags.WidthStretch,1);ImGui.TableSetupColumn("觀察資料",ImGuiTableColumnFlags.WidthStretch,3);
            ImGui.TableNextColumn();ZoneList();ImGui.TableNextColumn();ObservedEntries();ImGui.EndTable();
        }
        else{ZoneSelector();ObservedEntries();}
        ImGui.Separator();
    }
    void ResetNpcDraft(){draftNpcNameId=draftNativeNpcId=0;npcOffX=npcOffY=npcOffZ=npcExtraRadians=0;npcRotateOffset=false;}
    void Populate(uint t,uint a) { quickManual=false;ActivateDraft(false); ResetNpcDraft();territory=(int)Math.Min(t,int.MaxValue);action=(int)Math.Min(a,int.MaxValue);editRule=-1;label=$"技能 {a}";toRules=true;message="已帶入規則草稿，確認形狀和尺寸後手動儲存。"; }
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
        FieldLabel("標籤");ImGui.InputText("##標籤",ref label,128);
        FieldLabel("形狀");ImGui.Combo("##形狀",ref shape,Shapes,Shapes.Length);
        if(shape is 0 or 1 or 2 or 5 or 7){FieldLabel("外半徑（遊戲距離）");ImGui.InputFloat("##外半徑（遊戲距離）",ref radius);}
        if(shape==1){FieldLabel("內半徑");ImGui.InputFloat("##內半徑",ref inner);}
        if(shape==2){FieldLabel("扇形角度");ImGui.InputFloat("##扇形角度",ref angle);}
        if(shape is 3 or 6){FieldLabel("寬度");ImGui.InputFloat("##寬度",ref width);}
        if(shape is 3 or 4 or 6 or 7){FieldLabel("向前長度");ImGui.InputFloat("##向前長度",ref length);}
        FieldLabel("顏色與透明度");ImGui.ColorEdit4("##顏色與透明度",ref color);
    }
    void Load(Rule r)
    {
        territory=(int)r.Territory;action=(int)r.Action;shape=(int)r.Shape;radius=r.Radius;inner=r.Inner;
        angle=r.Angle;width=r.Width;length=r.Length;label=r.Label??"";moduleName=r.Module;
        draftNpcNameId=r.RequiredNpcNameId;draftNativeNpcId=r.RequiredNativeNpcId;
        npcOffX=r.NpcOffX;npcOffY=r.NpcOffY;npcOffZ=r.NpcOffZ;npcExtraRadians=r.NpcExtraRadians;npcRotateOffset=r.NpcRotateOffset;color=ImGui.ColorConvertU32ToFloat4(r.Color);anchorType=(int)r.Anchor;fixedX=r.FixedX;fixedY=r.FixedY;fixedZ=r.FixedZ;ruleHeading=r.Heading;delay=r.Delay;duration=r.Duration;
    }
    void DrawManual()
    {
        Section("手動畫布","幾何、位置與預覽");
        ImGui.TextWrapped("可同時建立多個圖形；與讀條規則獨立。預覽與遊戲輪廓只在本視窗開啟時顯示。");
        ShapeInputs();
        FieldLabel("X 位移");ImGui.InputFloat("##X 位移",ref dx);FieldLabel("Z 位移");ImGui.InputFloat("##Z 位移",ref dz);FieldLabel("旋轉角度");ImGui.InputFloat("##旋轉角度",ref heading);
        ImGui.Checkbox("顯示草稿預覽",ref preview);ImGui.Checkbox("在遊戲畫面也顯示手動圖形",ref manualWorld);
        if(ImGui.Button(editManual>=0?"儲存編輯":"新增手動圖形"))
        {
            var s=ManualDraft();
            if(!s.Valid) message="尺寸或位移無效。";
            else if(editManual>=0 && editManual<config.Manual.Count){config.Manual[editManual]=s;editManual=-1;Save();message="已更新。";}
            else if(config.Manual.Count<Arena.MaxManual){config.Manual.Add(s);Save();message="已新增。";}
            else message="已達手動圖形上限。";
        }
        FlowNext(); if(ImGui.Button("新增草稿")){editManual=-1;label="";message="可繼續建立圖形。";}
        FlowNext();if(ImGui.Button("清空手動圖形")){ImGui.OpenPopup("確認清空");}
        if(ImGui.BeginPopupModal("確認清空")) {
            MatchChildReadingScale();ImGui.Text("只清除手動圖形，保留讀條規則。");
            if(ImGui.Button("確定清空")){config.Manual.Clear();editManual=-1;Save();ImGui.CloseCurrentPopup();}
            FlowNext();if(ImGui.Button("取消"))ImGui.CloseCurrentPopup();ImGui.EndPopup();
        }
        ImGui.Separator();
        int remove=-1;
        for(int i=0;i<config.Manual.Count;i++)
        {
            var s=config.Manual[i];ImGui.PushID(i);
            bool enabled=s.Enabled;if(ImGui.Checkbox("##manual",ref enabled)){config.Manual[i]=s with{Enabled=enabled};Save();}
            FlowNext();ImGui.Text($"{CleanLabel(s.Label)}　{Shapes[(int)s.Geometry.Shape]}");
            FlowNext();if(ImGui.Button("編輯")){editManual=i;Load(s.Geometry);label=s.Label;dx=s.OffsetX;dz=s.OffsetZ;heading=s.Heading;}
            FlowNext();if(ImGui.Button("刪除"))remove=i;ImGui.PopID();
        }
        if(remove>=0){config.Manual.RemoveAt(remove);editManual=-1;Save();}
    }
    void DrawRules()
    {
        Section("讀條規則","區域、技能、定位與形狀");
        if(draftNpcNameId!=0||draftNativeNpcId!=0)
        {
            ImGui.TextWrapped(draftNativeNpcId!=0?$"限定原生 NPC ID {draftNativeNpcId}（不是 BaseId）":$"限定 NPC 名稱 ID {draftNpcNameId}");
            ImGui.TextWrapped("只匹配同一區域及敵方讀條；可調整原始圖形偏移，不能變成任意目標或延遲觸發。");
            ImGui.InputFloat("原圖 X 偏移",ref npcOffX);ImGui.InputFloat("原圖水平 Y（世界 Z）",ref npcOffY);ImGui.InputFloat("原圖高度 Z（世界 Y）",ref npcOffZ);
            ImGui.Checkbox("原圖偏移隨敵方轉向",ref npcRotateOffset);ImGui.InputFloat("原圖附加旋轉（弧度）",ref npcExtraRadians);
        }
        if(ImGui.Button("帶入目前區域"))territory=(int)Math.Min(client.TerritoryType,int.MaxValue);
        FieldLabel("區域 ID");ImGui.InputInt("##區域 ID",ref territory);FieldLabel("模組名稱");ImGui.InputText("##模組名稱",ref moduleName,128);FieldLabel("敵方技能 ID");ImGui.InputInt("##敵方技能 ID",ref action);ShapeInputs();
        FieldLabel("定位方式");ImGui.Combo("##定位方式",ref anchorType,Anchors,Anchors.Length);
        if(anchorType==3){FieldLabel("固定 X");ImGui.InputFloat("##固定 X",ref fixedX);FieldLabel("固定 Y");ImGui.InputFloat("##固定 Y",ref fixedY);FieldLabel("固定 Z");ImGui.InputFloat("##固定 Z",ref fixedZ);}
        FieldLabel("朝向偏移（度）");ImGui.InputFloat("##朝向偏移（度）",ref ruleHeading);
        if(anchorType is 4 or 5)ImGui.TextWrapped("原生讀條定位必須零偏移、零延遲與零持續時間；目標型只支援圓形／圓環。");FieldLabel("觀察後延遲（秒）");ImGui.InputFloat("##觀察後延遲（秒）",ref delay);FieldLabel("顯示時間（0＝讀條中）");ImGui.InputFloat("##顯示時間（0＝讀條中）",ref duration);
        ImGui.TextWrapped("延遲與時間以首次觀察到讀條為起點，位置保留首次觀察座標，不是命中時刻。");
        if(ImGui.Button(editRule>=0?"儲存規則編輯":"新增規則"))
        {
            var r=Draft();
            if(!r.Valid)message="區域、技能或幾何無效。";
            else if(config.Rules.Where((v,i)=>i!=editRule).Count(v=>v.Territory==r.Territory && v.Action==r.Action)>=8)message="每個區域技能最多八種圖形。";
            else if(editRule>=0 && editRule<config.Rules.Count){config.Rules[editRule]=r with{Enabled=!r.HasNpcMatcher&&config.Rules[editRule].Enabled};editRule=-1;Save();message="已更新。";}
            else if(config.Rules.Count<DrawEngine.MaxRules){config.Rules.Add(r with{Enabled=!r.HasNpcMatcher});Save();message="已新增。";}
            else message="規則已達上限。";
        }
        FlowNext();if(ImGui.Button("新增草稿")){editRule=-1;label="";ResetNpcDraft();}
        ImGui.Separator();ImGui.Text($"規則：{config.Rules.Count}／{DrawEngine.MaxRules}");
        int remove=-1;
        for(int i=0;i<config.Rules.Count;i++)
        {
            var r=config.Rules[i];ImGui.PushID(i);
            bool enabled=r.Enabled;if(ImGui.Checkbox("##rule",ref enabled)){config.Rules[i]=r with{Enabled=enabled};Save();}
            FlowNext();ImGui.TextWrapped($"{CleanLabel(r.Label)}　{r.Territory} / {r.Action}　{Shapes[(int)r.Shape]}");
            FlowNext();if(ImGui.Button("編輯")){editRule=i;Load(r);}
            FlowNext();if(ImGui.Button("刪除"))remove=i;ImGui.PopID();
        }
        if(remove>=0){config.Rules.RemoveAt(remove);editRule=-1;Save();}
    }
    void DrawObservations()
    {
        ImGui.TextWrapped("預設不記錄。啟用後僅在工作台開啟時，將敵方有效讀條記錄在記憶體（最多128筆）；不讀人物名稱、不寫檔、不傳送。");
        ImGui.Checkbox("開始觀察本機敵方讀條",ref record);
        FlowNext();if(ImGui.Button("清空記錄"))observation.Clear();
        foreach(var o in observation.Items.Reverse())
        {
            ImGui.PushID($"{o.Caster:X}-{o.Time.Ticks}-{o.Action}");
            ImGui.Text($"{o.Time:HH:mm:ss}　區域 {o.Territory}　技能 {o.Action}　NPC {o.Caster:X}");
            FlowNext();if(ImGui.Button("帶入規則"))Populate(o.Territory,o.Action);ImGui.PopID();
        }
    }
    List<string> UltimateSelection(UltimateOptionKind kind)=>kind switch
    {
        UltimateOptionKind.Cast=>config.EnabledUltimateRules,
        UltimateOptionKind.Hazard=>config.EnabledUcobHazards,
        UltimateOptionKind.Party=>config.EnabledUcobPartyShared,
        UltimateOptionKind.Objective=>config.EnabledUcobObjectives,
        UltimateOptionKind.Position=>config.EnabledUcobPositionMarks,
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };
    void DrawUltimateOptions(uint territory,IReadOnlyList<UltimateOption> options,bool shared)
    {
        if(options.Count==0)return;
        if(!shared&&ImGui.Button("啟用本階段專屬規則"))
        {UltimatePhaseSelection.Set(options,true,UltimateSelection);Save();}
        if(!shared)FlowNext();
        if(!shared&&ImGui.Button("停用本階段專屬規則"))
        {UltimatePhaseSelection.Set(options,false,UltimateSelection);Save();}
        foreach(var option in options)
        {
            ImGui.PushID(option.Key);
            bool enabled=UltimateSelection(option.Kind).Contains(option.Key);
            if(ImGui.Checkbox("##phase-option",ref enabled))
            {UltimatePhaseSelection.Set([option],enabled,UltimateSelection);Save();}
            var category=option.Kind switch
            {
                UltimateOptionKind.Cast=>"讀條",UltimateOptionKind.Hazard=>"地面危害",
                UltimateOptionKind.Party=>"其他規則",UltimateOptionKind.Objective=>"中立物件",
                UltimateOptionKind.Position=>"定位標記",_=>""
            };
            FlowNext();ImGui.TextWrapped($"{category}｜{(shared?option.PhaseLabel+"｜":"")}{option.Label}");
            ColoredWrap(Palette.Color(Palette.Muted),option.Detail);
            if(ImGui.TreeNode("顏色、透明度與預覽"))
            {
                DrawUltimateVisualStyle(territory,option.Key);
                ImGui.TreePop();
            }
            ImGui.PopID();
        }
    }
    void DrawUltimateVisualStyle(uint territory,string key)
    {
        var previewStyle=UltimateVisualStyle.Preview(ultimate,territory,key,config.UltimateColors);
        if(previewStyle is null)return;
        uint rgba=UltimateVisualStyle.Color(key,previewStyle.DefaultColor,config.UltimateColors);
        var tint=ImGui.ColorConvertU32ToFloat4(rgba);
        FieldLabel("輪廓 RGBA（含透明度）");
        if(ImGui.ColorEdit4("##mechanic-rgba",ref tint))
        {
            config.UltimateColors[key]=ImGui.ColorConvertFloat4ToU32(tint);
            Save();
        }
        FlowNext();if(ImGui.Button("還原原始顏色")&&config.UltimateColors.Remove(key))Save();
        if((UltimateVisualStyle.Color(key,previewStyle.DefaultColor,config.UltimateColors)>>24)==0)
            ColoredWrap(Palette.Color(Palette.Warning),"透明度為 0，這條輪廓不會看見。");
        ColoredWrap(Palette.Color(Palette.Muted),"純視覺樣式；色彩不改變危害／中立／定位的分類或觸發條件。預覽僅縮放一個已驗證圖形，不代表實際場地、方向、多人位置或安全區，不會在遊戲畫面繪出。");
        var size=new Vector2(Math.Clamp(ImGui.GetContentRegionAvail().X,0,360),Math.Clamp(ImGui.GetFontSize()*8,96,200));
        if(size.X<=24)return;
        var pos=ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl=ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos,pos+size,Palette.Packed(Palette.Window),4);
        dl.PushClipRect(pos,pos+size,true);
        try
        {
            // Read back current edited style; abstract geometry only, never WorldLines or recording.
            var current=UltimateVisualStyle.Preview(ultimate,territory,key,config.UltimateColors);
            if(current is not null)foreach(var line in UltimateVisualStyle.Fit(current.Lines,size))
                dl.AddLine(pos+new Vector2(line.Segment.A.X,line.Segment.A.Z),pos+new Vector2(line.Segment.B.X,line.Segment.B.Z),line.Color,2.5f);
        }
        finally{dl.PopClipRect();}
    }
    void DrawModules(bool active,int observedNpcCount)
    {
        Section("絕本配置｜7 場");
        ColoredWrap(Palette.Color(Palette.Muted),$"全域輪廓總開關：{(config.Enabled?"開":"關")}（設定與說明可調整）");
        DrawModuleSelectionStatus();
        ImGui.TextWrapped("47 個讀條幾何、4 個已生成地面危害、8 個狀態／首段散開／共用讀條、2 個中立物件輪廓及 1 個定位標記。每場副本各有總開關及個別規則。全域總開關在設定與說明。階段是來源分組，不是實際階段偵測；同一副本的跨階段規則可在所有相關階段直接開關（同步同一規則）。");
        if(ultimate.Error is {} error)ImGui.TextWrapped(error);
        if(ImGui.BeginTabBar("##ultimate-duty-config",ImGuiTabBarFlags.FittingPolicyScroll))
        {
        foreach(var fight in ultimate.Fights)
        {
            if(!ImGui.BeginTabItem($"{fight.Name}###duty-{fight.Territory}"))continue;
            ImGui.PushID(fight.Code);
            bool master=config.EnabledUltimateDuties.Contains(fight.Territory);
            if(ImGui.Checkbox("啟用本副本輪廓##fight-master",ref master))
            {
                if(master)config.EnabledUltimateDuties.Add(fight.Territory);else config.EnabledUltimateDuties.Remove(fight.Territory);
                Save();
            }
            bool ucob=fight.Territory==UcobHazards.Territory;
            var options=UltimatePhaseSelection.Options(fight);
            var selected=UltimatePhaseSelection.Count(options,UltimateSelection);
            Section($"{fight.Name}（{fight.Code}）｜已選 {selected}/{options.Count}");
            {
                if(ucob)
                {
                    bool bmrEnabled=config.BmrReferenceEnabled;
                    if(ImGui.Checkbox("BMR 即時範圍輔助（唯讀）",ref bmrEnabled)){config.BmrReferenceEnabled=bmrEnabled;Save();}
                    ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrReferenceStatus:"進入本副本才讀取")+ "。保留原 V1；紫色為獨立參考，非完整機制或安全位置。");
                }
                else if(BmrReferenceV2.Supported(fight.Territory))
                {
                    bool bmrV2Enabled=config.EnabledBmrReferenceDuties.Contains(fight.Territory);
                    if(ImGui.Checkbox("BMR V2 即時範圍輔助（唯讀）",ref bmrV2Enabled))
                    {
                        if(bmrV2Enabled)config.EnabledBmrReferenceDuties.Add(fight.Territory);else config.EnabledBmrReferenceDuties.Remove(fight.Territory);
                        Save();
                    }
                    ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrReferenceStatus:"進入本副本才讀取")+"。需要相容 BMR V2；紫色只代表原生目前範圍，不是完整機制、安全位置或走位指示。");
                }
                bool targetEnabled=config.EnabledBmrTargetDuties.Contains(fight.Territory);
                if(ImGui.Checkbox("BMR 目標分攤／分散輪廓（唯讀）",ref targetEnabled))
                {
                    if(targetEnabled)config.EnabledBmrTargetDuties.Add(fight.Territory);else config.EnabledBmrTargetDuties.Remove(fight.Territory);
                    Save();
                }
                ColoredWrap(new Vector4(0x50/255f,0xA4/255f,0xED/255f,1),"藍色：分攤目標輪廓（非集合指令）");
                ColoredWrap(new Vector4(0xF4/255f,0x5C/255f,0xD4/255f,1),"粉紫：分散目標輪廓（非安全位置）");
                ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrTargetStatus:"進入本副本才讀取")+"。不判斷分攤人數、隊伍分配或安全點。");
                if(BmrCircleReference.TowerDuty(fight.Territory))
                {
                    bool towerEnabled=config.EnabledBmrTowerDuties.Contains(fight.Territory);
                    if(ImGui.Checkbox("BMR 原生塔圈（唯讀）",ref towerEnabled))
                    {
                        if(towerEnabled)config.EnabledBmrTowerDuties.Add(fight.Territory);else config.EnabledBmrTowerDuties.Remove(fight.Territory);
                        Save();
                    }
                    ColoredWrap(new Vector4(0xE3/255f,0xD1/255f,0x59/255f,1),"淡黃色：塔輪廓（非踩塔指令）");
                }
                bool baitEnabled=config.EnabledBmrBaitDuties.Contains(fight.Territory);
                if(ImGui.Checkbox("BMR 原生圓形誘導（唯讀）",ref baitEnabled))
                {
                    if(baitEnabled)config.EnabledBmrBaitDuties.Add(fight.Territory);else config.EnabledBmrBaitDuties.Remove(fight.Territory);
                    Save();
                }
                ColoredWrap(new Vector4(0xF8/255f,0x7C/255f,0x65/255f,1),"珊瑚色：圓形誘導輪廓（非走位指令）");
                ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrCircleStatus:"進入本副本才讀取")+"。不提供踩塔人數、分配、安全點、方向或移動指令。");
                if(BmrEventReference.KnockbackDuty(fight.Territory))
                {
                    bool knockbackEnabled=config.EnabledBmrKnockbackDuties.Contains(fight.Territory);
                    if(ImGui.Checkbox("BMR 已觀察讀條擊退來源量尺（唯讀）",ref knockbackEnabled))
                    {
                        if(knockbackEnabled)config.EnabledBmrKnockbackDuties.Add(fight.Territory);else config.EnabledBmrKnockbackDuties.Remove(fight.Territory);
                        Save();
                    }
                    ColoredWrap(new Vector4(0x6A/255f,0xBC/255f,0xDF/255f,1),"藍色虛線：固定水平量尺，只表示擊退來源和原生距離，非實際方向、落點或安全路徑。");
                }
                bool tetherEnabled=config.EnabledBmrTetherDuties.Contains(fight.Territory);
                if(ImGui.Checkbox("BMR 已觀察牽線端點（唯讀）",ref tetherEnabled))
                {
                    if(tetherEnabled)config.EnabledBmrTetherDuties.Add(fight.Territory);else config.EnabledBmrTetherDuties.Remove(fight.Territory);
                    Save();
                }
                ColoredWrap(new Vector4(0xE5/255f,0xE5/255f,0xE5/255f,1),"白灰：已核對的牽線兩端，不指示安全距離、截線、分配或移動。");
                ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrEventStatus:"進入本副本才讀取")+"。僅支援已核對的原生事件族，非全機制。新增端點須相容 BMR .3917，投影未實際出現時不顯示。絕伊甸 Blastburn 量尺與絕亞實際十字須相容 BMR .3918。");
                if(BmrBaitShapeReference.Supported(fight.Territory))
                {
                    bool shapeEnabled=config.EnabledBmrBaitShapeDuties.Contains(fight.Territory);
                    if(ImGui.Checkbox("BMR 原生非圓形誘導（唯讀）",ref shapeEnabled))
                    {
                        if(shapeEnabled)config.EnabledBmrBaitShapeDuties.Add(fight.Territory);else config.EnabledBmrBaitShapeDuties.Remove(fight.Territory);
                        Save();
                    }
                    ColoredWrap(Palette.Color(Palette.Muted),(client.TerritoryType==fight.Territory?bmrBaitShapeStatus:"進入本副本才讀取")+"。僅已核對的扇形／矩形誘導，非安全點、分工或移動指示。");
                }
                foreach(var phase in fight.Phases)
                {
                    ImGui.PushID(phase.Name);
                    var phaseOptions=UltimatePhaseSelection.Independent(options,phase.Name);
                    var related=UltimatePhaseSelection.SharedFor(options,phase.Name);
                    int phaseSelected=UltimatePhaseSelection.Count(phaseOptions,UltimateSelection);
                    int relatedSelected=UltimatePhaseSelection.Count(related,UltimateSelection);
                    if(ImGui.TreeNode($"{phase.Name}｜專屬已選 {phaseSelected}/{phaseOptions.Count}；共用 {relatedSelected}/{related.Count}###phase-options"))
                    {
                        if(phaseOptions.Count==0)ColoredWrap(Palette.Color(Palette.Muted),"此階段目前沒有可獨立選擇的規則。");
                        DrawUltimateOptions(fight.Territory,phaseOptions,false);
                        if(related.Count>0)
                        {
                            ColoredWrap(Palette.Color(Palette.Muted),"本副本跨階段規則（同一規則開關在相關階段同步，單階段批次不改動）。無可靠現場相位證據，不限定任一階段。");
                            DrawUltimateOptions(fight.Territory,related,true);
                        }
                        ImGui.TreePop();
                    }
                    ImGui.PopID();
                }
            }
            ImGui.PopID();
            ImGui.EndTabItem();
        }
        ImGui.EndTabBar();
        }
        Section("自訂模組","與內建絕本分開");
        ImGui.TextWrapped("模組依區域和名稱分組。原有規則保留在自訂模組；沒有內建副本技能 ID。");
        foreach(var group in config.Rules.GroupBy(r=>new ModuleKey(r.Territory,r.Module)).ToArray())
        {
            var key=group.Key;ImGui.PushID($"{key.Territory}/{key.Name}");
            bool enabled=!config.DisabledModules.Contains(key);
            if(ImGui.Checkbox("##module",ref enabled)){if(enabled)config.DisabledModules.Remove(key);else config.DisabledModules.Add(key);Save();}
            FlowNext();ImGui.Text($"{key.Territory}｜{key.Name}　{group.Count()} 條");
            FlowNext();if(ImGui.Button("分享")){shareModule=key;message="已選擇模組，請在資料庫產生分享 JSON。";}
            foreach(var r in group)
            {
                int i=config.Rules.IndexOf(r);ImGui.PushID(i);
                bool on=r.Enabled;if(ImGui.Checkbox("##rule",ref on)){config.Rules[i]=r with{Enabled=on};Save();}
                FlowNext();ImGui.Text($"技能 {r.Action}　{CleanLabel(r.Label)}");
                FlowNext();if(ImGui.Button("編輯")){quickManual=false;ActivateDraft(false);editRule=i;Load(r);toRules=true;}
                ImGui.PopID();
            }
            ImGui.PopID();
        }
    }
    void SaveSplatoonNpcCandidate(Rule candidate)
    {
        bool sheets=false;
        try{sheets=data.GetExcelSheet<TerritoryType>().TryGetRow(candidate.Territory,out _)&&
            (candidate.RequiredNpcNameId==0||data.GetExcelSheet<BNpcName>().TryGetRow(candidate.RequiredNpcNameId,out _))&&
            data.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(candidate.Action,out _);}catch(Exception){}
        bool nativeObserved=candidate.RequiredNativeNpcId==0||mapRecording.Frames.Any(f=>f.Identity.Territory==candidate.Territory&&
            f.Casts.Any(c=>DrawEngine.Matches(candidate with{Enabled=true},c)));
        if(!nativeObserved){message="原生 NPC ID 尚無同副本、同讀條的錄製證據；請先在即時地圖錄製，暫不建立規則。";return;}
        var rule=SplatoonNpcRule.SaveCandidate(candidate,sheets,config.Rules,nativeObserved);
        if(rule is null){message="本機 ID、上限或重複規則檢查未通過；未儲存。";return;}
        config.Rules.Add(rule);Save();quickManual=false;ActivateDraft(false);editRule=config.Rules.Count-1;Load(rule);toRules=true;
        message="已儲存停用規則。ID 存在不代表已驗證機制，請先回放核對，再手動啟用。";
    }
    void DrawCatalogEvidence()
    {
        if(!ImGui.CollapsingHeader("外部目錄證據（唯讀，不是圖形）"))return;
        ImGui.TextWrapped("先自行開啟有權使用的本機 catalog.json，複製完整 JSON，再按下方匯入。只在此視窗的記憶體預覽，不讀取檔案、不上傳、不儲存資料、不建立或啟用規則。");
        ImGui.TextWrapped("只接受目錄 Version 1、Zones、Territory、Entries，以及 Kind／Id／Name／Icon。目錄沒有尺寸、位置、觸發器或階段；Kind 原值未知，不當成技能或狀態。");
        if(ImGui.Button("從剪貼簿匯入目錄 JSON"))
        {
            if(CatalogEvidence.TryImport(ImGui.GetClipboardText(),out var imported,out var error))
            {catalogEvidence=imported;catalogZone=null;catalogSearch="";catalogPage=0;catalogFilterDirty=true;catalogMessage="匯入唯讀目錄成功。";}
            else catalogMessage=error+" 保留原本預覽。";
        }
        FlowNext();if(ImGui.Button("清除目錄預覽")){catalogEvidence=null;catalogZone=null;catalogSearch="";catalogPage=0;catalogFiltered=[];catalogFilterDirty=true;catalogMessage="已清除。";}
        if(catalogMessage.Length>0)ImGui.TextWrapped(catalogMessage);
        if(catalogEvidence is not {} evidence)return;
        ImGui.TextWrapped($"來源版本（原值） {evidence.Version}｜{evidence.Rows.Count:N0} 筆｜已去除完全相同的重複 {evidence.DuplicateCount:N0} 筆");
        FieldLabel("唯讀目錄區域");
        if(ImGui.BeginCombo("##外部區域",catalogZone is uint id?ZoneName(id):"所有區域"))
        {
            if(ImGui.Selectable("所有區域",catalogZone is null)){catalogZone=null;catalogPage=0;catalogFilterDirty=true;}
            foreach(var zone in evidence.Rows.Select(r=>r.Territory).Distinct())
                if(ImGui.Selectable($"{ZoneName(zone)}##external-{zone}",catalogZone==zone)){catalogZone=zone;catalogPage=0;catalogFilterDirty=true;}
            ImGui.EndCombo();
        }
        FieldLabel("搜尋名稱或完整 ID／Kind／Icon");
        if(ImGui.InputText("##外部搜尋",ref catalogSearch,256)){catalogPage=0;catalogFilterDirty=true;}
        if(catalogFilterDirty){catalogFiltered=evidence.Filter(catalogZone,catalogSearch).ToArray();catalogFilterDirty=false;}
        var filtered=catalogFiltered;
        int pages=Math.Max(1,(filtered.Length+CatalogEvidence.PageSize-1)/CatalogEvidence.PageSize);
        catalogPage=Math.Clamp(catalogPage,0,pages-1);
        if(ImGui.Button("上一頁##外部目錄")&&catalogPage>0)catalogPage--;
        FlowNext();if(ImGui.Button("下一頁##外部目錄")&&catalogPage+1<pages)catalogPage++;
        ImGui.TextWrapped($"第 {catalogPage+1}/{pages} 頁｜{filtered.Length:N0} 筆符合");
        foreach(var row in filtered.Skip(catalogPage*CatalogEvidence.PageSize).Take(CatalogEvidence.PageSize))
        {
            ImGui.TextWrapped($"區域 {row.Territory}｜Kind {row.Kind}｜ID {row.Id}｜Icon {row.Icon}");
            ImGui.PushTextWrapPos();ImGui.TextUnformatted(row.Name);ImGui.PopTextWrapPos();ImGui.Separator();
        }
    }
    Rule? SplatoonReplayCopy(uint sourceTerritory,uint[] ids,Rule sketch)
    {
        if(!replay||replayDraft is not {} draft)return null;
        return ReplayEditing.CopyGeometry(draft,sourceTerritory,ids,sketch);
    }
    bool CanApplySplatoonReplay(uint sourceTerritory,uint[] ids,Rule sketch)
        =>SplatoonReplayCopy(sourceTerritory,ids,sketch)!=null;
    void ApplySplatoonReplay(uint sourceTerritory,uint[] ids,Rule sketch)
    {
        if(SplatoonReplayCopy(sourceTerritory,ids,sketch) is {} copy)
        {
            replayDraft=copy;replayEdit=true;nav=4;
            message="已套用經相同區域與讀條 ID 核對的幾何尺寸；原始觸發、位置和設定未轉換。";
        }
    }
    void DrawLibrary()
    {
        DrawCatalogEvidence();
        splatoonReference.Draw(sketch =>
        {
            quickManual=true;ActivateDraft(true);editManual=-1;Load(sketch);dx=dz=heading=0;
            preview=false;manualWorld=false;toRules=true;
            message="只複製幾何尺寸，原始位置和觸發條件未轉換；請手動校對及另存。";
        },CanApplySplatoonReplay,ApplySplatoonReplay,SaveSplatoonNpcCandidate);
        Section("圖形範本和分享");
        ImGui.TextWrapped("幾何範本不提供未核實的副本技能 ID。");
        foreach(var template in ModuleLibrary.Templates)
        {
            ImGui.PushID((int)template.Shape);
            if(ImGui.Button(Shapes[(int)template.Shape])){quickManual=true;ActivateDraft(true);editManual=-1;Load(template);label=Shapes[(int)template.Shape];toRules=true;}
            ImGui.PopID();if((int)template.Shape%4!=3)FlowNext();
        }
        ImGui.Separator();
        if(shareModule is {} key)
        {
            ImGui.Text($"分享模組：{key.Territory} / {key.Name}");
            if(ImGui.Button("產生分享 JSON"))
            {
                var data=new ModuleShare(1,key.Territory,key.Name,config.Rules.Where(r=>r.Territory==key.Territory&&r.Module==key.Name).ToArray());
                if(ModuleLibrary.Valid(data))shareText=ModuleLibrary.Export(data);else message="模組不符合分享限制（最多64條，含本機限定 NPC 規則的模組不可分享）。";
            }
            FlowNext();if(ImGui.Button("複製 JSON"))ImGui.SetClipboardText(shareText);
        }
        FieldLabel("模組分享 JSON");ImGui.InputTextMultiline("##模組分享 JSON",ref shareText,ModuleLibrary.MaxShareBytes,new Vector2(-1,240));
        if(ImGui.Button("驗證並匯入（保持停用）"))
        {
            if(!ModuleLibrary.TryImport(shareText,out var m)||m is null){message="分享內容格式、大小或資料無效。";return;}
            var key2=new ModuleKey(m.Territory,m.Name);
            if(config.Rules.Any(r=>r.Territory==m.Territory&&r.Module==m.Name)||config.Rules.Count+m.Rules.Length>DrawEngine.MaxRules || config.Rules.Concat(m.Rules).GroupBy(r=>(r.Territory,r.Action)).Any(g=>g.Count()>8)){message="同名模組已存在或規則超出上限，沒有覆蓋。";return;}
            config.Rules.AddRange(m.Rules.Select(r=>r with{Enabled=false}));if(!config.DisabledModules.Contains(key2))config.DisabledModules.Add(key2);
            Save();message="已匯入停用的自訂模組，請逐項確認規則後再啟用。";
        }
    }
    void DrawHelp(bool active,int observedNpcCount)
    {
        Section("目前設定狀態");
        DrawGlobalSwitch(active,observedNpcCount);
        DrawModuleSelectionStatus();
        ImGui.TextWrapped($"自訂規則 {config.Rules.Count}｜手動圖形 {config.Manual.Count}");
        ImGui.TextWrapped($"戰鬥記錄：{WorkspaceDashboard.FightRecord(fightEnabled,fightPaused,dutyOnly,active,DashboardInDuty())}｜段落 {fight.Pulls.Count}｜事件 {fight.Events.Count}");
        ImGui.TextWrapped($"地圖：{WorkspaceDashboard.MapRecord(mapCapture,replay,active)}｜錄製 {mapRecording.Frames.Count} 幀");
        ImGui.TextWrapped($"外觀：{glass.Name}｜繁中字體 {ReadingLayout.EffectiveScale(config.ReadingScale):F2}×");
        ImGui.TextWrapped($"BMR 參考：絕巴哈 V1 {(config.BmrReferenceEnabled?"啟用":"停用")}｜其餘六絕 V2 已選 {config.EnabledBmrReferenceDuties.Count}/6｜{bmrReferenceStatus}");
        ImGui.TextWrapped($"BMR 目標參考：七絕已選 {config.EnabledBmrTargetDuties.Count}/7｜{bmrTargetStatus}");
        ImGui.TextWrapped($"BMR 塔圈已選 {config.EnabledBmrTowerDuties.Count}/6｜圓形誘導已選 {config.EnabledBmrBaitDuties.Count}/7｜{bmrCircleStatus}");
        ImGui.TextWrapped($"BMR 擊退來源已選 {config.EnabledBmrKnockbackDuties.Count}/4｜牽線端點已選 {config.EnabledBmrTetherDuties.Count}/7｜{bmrEventStatus}");
        ImGui.TextWrapped("目前只有已驗證來源的 62 個視覺條目（61 個獨立規則、1 個定位標記），非七絕全機制。缺項不以假開關補數。");
        Section("外觀","主題只套用在 Xaiver Draw 視窗");
        ImGui.TextWrapped("液態玻璃・主題配色");
        if(ImGui.RadioButton("夜幕",!config.GlassDay)){config.GlassDay=false;Save();}FlowNext();
        if(ImGui.RadioButton("晝出",config.GlassDay)){config.GlassDay=true;Save();}
        var swatches=config.GlassDay?DaySwatches:NightSwatches;
        int columns=Math.Clamp((int)(ImGui.GetContentRegionAvail().X/Math.Max(140,13*ImGui.GetFontSize())),1,4);
        if(ImGui.BeginTable("##GlassFamilies",columns,ImGuiTableFlags.SizingStretchSame))
        {
            foreach(var option in swatches)
            {
                ImGui.TableNextColumn();ImGui.PushID(option.Family.Id);
                var pal=option.Palette;bool chosen=option.Family.Id==config.GlassFamily;
                ImGui.PushStyleColor(ImGuiCol.Button,pal.Color(chosen?pal.Selected:pal.Surface));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered,pal.Color(pal.Hover));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive,pal.Color(pal.Selected));
                ImGui.PushStyleColor(ImGuiCol.Text,pal.Color(pal.Text));
                bool clicked;
                try{clicked=ImGui.Button((chosen?"✓ ":"")+option.Family.Name,new Vector2(-1,ImGui.GetFrameHeight()+4));}
                finally{ImGui.PopStyleColor(4);}
                var lo=ImGui.GetItemRectMin()+new Vector2(2);var hi=ImGui.GetItemRectMax()-new Vector2(2);
                if(hi.X>lo.X&&hi.Y>lo.Y)ImGui.GetWindowDrawList().AddRect(lo,hi,pal.Packed(chosen?option.RawAccent:pal.Border),6,ImDrawFlags.RoundCornersAll,chosen?2:1);
                if(clicked){config.GlassFamily=option.Family.Id;Save();}
                ImGui.PopID();
            }
            ImGui.EndTable();
        }
        ImGui.TextWrapped($"目前：{glass.Name}");
        int density=config.GlassDensity;FieldLabel("玻璃底色濃度");
        if(ImGui.SliderInt("##玻璃底色濃度",ref density,0,100,"%d%%"))config.GlassDensity=GlassCatalog.Density(density);
        if(ImGui.IsItemDeactivatedAfterEdit())Save();
        ImGui.TextWrapped("十四款 Xaiver 同系列色系，每款有晝出與夜幕。保留清晰文字與浮層反光；不使用背景模糊或折射。");
        if(ImGui.Button("恢復預設玻璃外觀")){config.GlassFamily="Neutral";config.GlassDay=false;config.GlassDensity=GlassCatalog.DefaultDensity;Save();}
        FieldLabel("文字大小（繁中基準增加 15%｜個人倍率）");
        float scale=ReadingLayout.Scale(config.ReadingScale);
        if(ImGui.SliderFloat("##文字大小",ref scale,ReadingLayout.MinScale,ReadingLayout.MaxScale,"%.2f×")){config.ReadingScale=ReadingLayout.Scale(scale);Save();}
        if(ImGui.Button("預設文字大小")){config.ReadingScale=ReadingLayout.DefaultScale;Save();}
        ImGui.TextWrapped($"目前相對於遊戲原字體：{ReadingLayout.EffectiveScale(config.ReadingScale):F2}×；保留個人倍率，只影響本工作台、地圖標籤與輪廓省略通知。視窗縮小改用換行與捲動，不自動縮小文字。");
        Section("使用說明");
        ImGui.TextWrapped("手動畫布以自己或選定的敵方 NPC 為基準。讀條規則支援施法者、自己、原生讀條目標及固定座標。延遲為本機首次觀察後計時，不是命中訊號；不支援地面指定點或複雜多段機制。離線僅為示意設計。");
        ImGui.TextWrapped("資料只存在本機，遊戲外掛不會修改遊戲目標、移動、施放技能或聯網。");
    }
    void Save()=>pi.SavePluginConfig(config);
    public void Dispose()
    {
        disposed=true;preview=false;manualWorld=false;record=false;window=false;observation.Clear();frames.Reset();ultimateFrames.Reset();nativeCasts.Reset();
        client.TerritoryChanged-=TerritoryChanged;
        client.MapIdChanged-=MapChanged;
        mapRecording.Clear();fight.Clear();homeIcon=null;mapTexture=null;mapProjection=null;
        pi.UiBuilder.Draw-=Draw;
        pi.UiBuilder.OpenConfigUi-=OpenSettingsPage;
        pi.UiBuilder.OpenMainUi-=Open;
        pendingReadingFont?.Dispose();readingFont.Dispose();
        commands.RemoveHandler("/xaiverdraw");
    }
}
