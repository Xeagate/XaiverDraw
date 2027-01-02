"""Check that the Dalamud entry point uses the tested core and registers symmetric callbacks.
This is a source audit, not an in-game integration test."""
from pathlib import Path
s=(Path(__file__).resolve().parents[1]/'src/Plugin/Plugin.cs').read_text()
for token in ['IDalamudPlugin', 'commands.AddHandler("/xaiverdraw"', 'commands.RemoveHandler("/xaiverdraw"',
              'pi.UiBuilder.Draw+=Draw', 'pi.UiBuilder.Draw-=Draw',
              'pi.UiBuilder.OpenConfigUi+=Open', 'pi.UiBuilder.OpenConfigUi-=Open',
              'pi.UiBuilder.OpenMainUi+=Open', 'pi.UiBuilder.OpenMainUi-=Open',
              'client.TerritoryChanged+=TerritoryChanged','client.TerritoryChanged-=TerritoryChanged',
              'frames.Draw(', 'gui.WorldToScreen(', 'StatusFlags.Hostile',
              'npc.IsCasting','npc.CastActionId','npc.CastActionType','client.IsPvP',
              'ConditionFlag.BetweenAreas','if(!window) {preview=false;manualWorld=false;}', 'observation.Update(active && window && record', 'Arena.ManualFrame(', 'mapView.Screen(', 'DrawRules()', 'DrawManual()', 'DrawObservations()', 'Populate(o.Territory,o.Action)']:
    assert token in s, token
for token in ['UseAction(', 'ExecuteCommand(', 'SendPacket(', 'ActionManager.', 'HttpClient','Task.Run(', 'Hook<']:
    assert token not in s, token
for tab in ["模組###modules","快速繪圖###quick","即時戰場###map","戰鬥記錄###log","圖形資料庫###library"]:
    assert tab in s,tab
assert [s.index(tab) for tab in ["模組###modules","快速繪圖###quick","即時戰場###map","戰鬥記錄###log","圖形資料庫###library"]] == sorted(s.index(tab) for tab in ["模組###modules","快速繪圖###quick","即時戰場###map","戰鬥記錄###log","圖形資料庫###library"])
for token in ["oldVersion<2", "ModuleLibrary.TryImport", "m.Rules.Select(r=>r with{Enabled=false})","config.DisabledModules.Add(key2)", "npc.CastTargetObjectId","objects.SearchById", "frames.Reset()","client.MapIdChanged+=MapChanged","client.MapIdChanged-=MapChanged","data.GetExcelSheet<Map>()","MapUtil.WorldToMap(","textures.GetFromGame(path)","mapRecording.Capture(","member.GameObject","texture.TryGetWrap(","mapRecording.Clear()"]:
    assert token in s,token
for token in ["首頁###home","DrawHome(active)","fight.Update(","DrawFightLog(active)","DrawObservedLibrary()","DrawActorPanel()","FightRecorder.ExportText(filtered)","FightRecorder.ExportJson(filtered)","ConditionFlag.BoundByDuty","bc.StatusList","ch.ClassJob.RowId","GetFromManifestResource","fight.Clear()"]:
    assert token in s,token
for token in ["UltimateCatalog.Load()","ultimate.Active(client.TerritoryType,config.Enabled,config.EnabledUltimateDuties,config.EnabledUltimateRules)","ultimateFrames.Draw(active && config.Enabled","config.EnabledUltimateDuties","config.EnabledUltimateRules","phaseOptions.Count==0","Save();"]:
    assert token in s,token
theme=(Path(__file__).resolve().parents[1]/'src/Plugin/DrawThemeScope.cs').read_text()
assert "using var localStyle=new DrawThemeScope(glass)" in s and "DrawGlassSurface.Draw(glass)" in s
assert "ImGui.SetNextWindowSize(new Vector2(850,700)" in s
assert "ImGui.PushStyleColor" in theme and "ImGui.PopStyleColor(colors)" in theme and "ImGui.PushStyleVar" in theme and "ImGui.PopStyleVar(vars)" in theme
assert "GetStyle()" not in theme and "Font" not in theme
assert "GlassCatalog.Migrate(config.GlassFamily,config.Theme" in s and "config.GlassFamily=option.Family.Id;Save()" in s
assert "config.GlassDensity=GlassCatalog.Density(density)" in s and "config.GlassDay=true;Save()" in s
glass=(Path(__file__).resolve().parents[1]/'src/Plugin/DrawGlassSurface.cs').read_text()
assert "AddRectFilledMultiColor" in glass and "PushClipRect" in glass and "PopClipRect" in glass
assert "GetWindowDrawList" in glass and "Hook<" not in glass and "GetForegroundDrawList" not in glass
assert "C(ImGuiCol.WindowBg,p.Window,0)" in theme
assert "pi.UiBuilder.OpenConfigUi+=OpenSettingsPage" in s and "pi.UiBuilder.OpenConfigUi-=OpenSettingsPage" in s
assert 'ImGui.Button("設定與說明")' not in s and 'if(entry.Destination==6)OpenSettingsPage()' in s
assert 'ImGui.BeginTabBar("工作台",ImGuiTabBarFlags.FittingPolicyScroll)' in s
assert 'ImGui.BeginTabItem("設定與說明###settings",nav==WorkspaceNavigation.Settings' in s
assert s.index('ImGui.BeginTabItem("圖形資料庫###library"') < s.index('ImGui.BeginTabItem("設定與說明###settings"')
assert 'nav=WorkspaceNavigation.Settings;toRules=false;' in s
assert "navigation.SettingsOpen" not in s and "CloseSettingsPage(" not in s
assert 'OpenPopup("設定")' not in s and 'BeginPopupModal("設定")' not in s and 'OpenPopup("首頁設定")' not in s and 'BeginPopupModal("首頁設定")' not in s
assert s.count("DrawHelp(active,actors.Count);")==1
assert "ImGui.SetWindowFontScale(fallbackScale)" in s and "ReadingLayout.FontPixels(UiBuilder.DefaultFontSizePx,config.ReadingScale)" in s
assert "FontNo=3" in s and "DalamudAsset.NotoSansCjkRegular" in s and "ReadingLayout.ChineseRanges()" in s
assert "using(readingFont.Push())draw(1f)" in s and "pendingReadingFont?.Dispose()" in s and "else draw(ReadingLayout.EffectiveScale(config.ReadingScale))" in s
assert "MatchChildReadingScale()" in s and "ReadingLayout.ChildScale(workspaceFontSize,ImGui.GetFontSize())" in s
assert "ReadingLayout.Split(" in s and "ReadingLayout.LogTableWidth(" in s
assert "ImGui.GetFrameHeight()" in s and "dl.AddText(ImGui.GetFont(),ImGui.GetFontSize()" in s
assert "ImGui.SmallButton(" not in s and "FontGlobalScale" not in s and "SetGlobalFontScale" not in s
assert "config.ReadingScale=ReadingLayout.Scale(scale);Save()" in s
assert "Independent map-only enumeration" in s and "obj is IPlayerCharacter" in s and "ObjectKind.EventNpc" in s
assert 'ActorKind.OtherPlayer,$"附近玩家' in s and "ActorKind.FriendlyNpc" in s
assert "MapRecording.Visible(marker,showParty,showHostile,showNearbyPlayers,showFriendlyNpc,showDead)" in s
assert "mapView.Fit(markers.Where(MapMarkerVisible),size)" in s
assert s.count("unsafe ")==3 and "unsafe NativeCastGeometry? ReadTypedNativeCast" in s
assert "chr->GetCastInfo()" in s and "chr->CastRotation" in s and "native->TargetId" in s
assert "native->TargetLocation" not in s and "nativeCasts.Invalidate(snapshot)" in s
assert "nativeActions.Contains(snapshot.Action)" in s and "nativeCasts.BeginFrame(needsNative" in s
assert "member.Name" not in s and "ContentId" not in s and s.count("obj.Name.TextValue")==1
assert s.count("actor.Name.TextValue")==1 and "LiveActorLabels.Display(actor,livePlayerNames,replay)" in s
assert "livePlayerNames.Clear()" in s
assert "visibleMarkers,actors,ruleLines" in s and "ReplayEditing.Preview(mapRecording.Frames,replayIndex,replayDraft)" in s
assert "ReplayEditing.CopyForSave(r,config.Rules)" in s
assert "MapNpcAlias(npc,ActorKind.Hostile)" in s and "if(obj is IPlayerCharacter)return MapNpcLabels.Get" in s
home=s.split("void DrawHome(bool active)",1)[1].split("static uint MapActorColor",1)[0]
assert "BeginChild(" not in home and "BeginTable(" not in home and "HomeCardLayout.Columns(" not in home
assert "WorkspaceDashboard.Shortcuts" in home and "DrawWorkspaceCard(entry.Title,entry.Detail,entry.Destination)" in home
assert 'ImGui.Button("##home-row",new Vector2(layout.Width,layout.Height))' in home and "WorkspaceCardIcons.Draw(" in home
assert 'HomeOverviewLayout.Measure(' in home and 'layout.Left' in home and 'layout.ChevronX' in home
assert "HomeCardLayout.Wrap(" in home and "layout.TitleFont" in home and "layout.DetailFont" in home
assert "config.Enabled=" not in home and "Save()" not in home and "config.Rules.Add" not in home
print('PASS actual entry-point wiring, module gates, observed map/fight source and anonymized local export boundary')
assert 'static unsafe UcobEventSample? ReadUcobEvent' in s
body=s.split('static unsafe UcobEventSample? ReadUcobEvent',1)[1].split('static string PlayerAlias',1)[0]
assert '(NativeGameObject*)address' in body and body.count('native->EventState')==3
assert 'native->GetGameObjectId()' in body and 'native->BaseId' in body and 'ev.Position==center' in body
import re
assert not re.search(r'->\w+\s*=(?!=)',body)
assert 'objects.EventObjects' in s and 'UcobHazards.Active(active&&config.Enabled&&ultimate.Error is null' in s
assert 'config.EnabledUcobHazards' in s and 'Concat(hazardLines)' in s
print('PASS exact scoped read-only event object boundary, no write/hook')
assert 'ReadUcobParty(' in s and 'player.StatusList.Where(st=>st.StatusId==466)' in s
party_body=s.split('IReadOnlyList<UcobPartyActor> ReadUcobParty',1)[1].split('static string PlayerAlias',1)[0]
assert 'party.Length!=8' in party_body and 'member.EntityId!=player.EntityId' in party_body and 'player.Position!=r.Position' in party_body
assert 'unsafe ' not in party_body and 'SourceObject' not in party_body and 'ContentId' not in party_body
assert 'UcobPartyShared.Active(active&&config.Enabled&&ultimate.Error is null' in s and 'Concat(extraLines)' in s
assert 'r.CasterOid==oid' in s and 'npc.BaseId==oid' in s and 'config.EnabledUcobPartyShared' in s
print('PASS UCoB public status/party exact identity and existing typed cast boundary')
catalog=s.split('void DrawCatalogEvidence()',1)[1].split('void DrawLibrary()',1)[0]
assert 'ImGui.Button("從剪貼簿匯入目錄 JSON")' in catalog and catalog.count('ImGui.GetClipboardText()')==1
assert 'CatalogEvidence.TryImport' in catalog and 'catalogFiltered=evidence.Filter' in catalog and 'CatalogEvidence.PageSize' in catalog
assert all(x not in catalog for x in ['Populate(','config.','Save(','File.','Directory.','SetClipboardText','OpenPopup','BeginPopup','HttpClient','DrawEngine.Geometry','AddRange('])
assert 'ImGui.TextUnformatted(row.Name)' in catalog and 'Kind {row.Kind}' in catalog
print('PASS optional local catalog evidence preview has no rule/config/file/network side effects')
assert 'UcobObjectives.Active(active&&config.Enabled&&ultimate.Error is null' in s
assert 'config.EnabledUcobObjectives' in s and 'objectiveRules.Select(o=>o.Oid)' in s and 'Concat(objectiveLines)' in s
assert 'UcobObjectives.Catalog.Any(h=>h.Oid==oid)' in s and 'eventOids.Contains(ev.BaseId)' in s
phase_core=Path('src/Core/UltimatePhaseSelection.cs').read_text(encoding='utf-8')
assert 'UltimateCatalog.Partial.Contains' in phase_core and 'Anchor.NativeSelfCast or Anchor.NativeObservedTarget' in phase_core
assert 'UltimateOptionKind.Objective' in phase_core and '中立物件' in s
assert '不表示安全、危險、目前可淨化或分配給任何隊友' in phase_core
print('PASS UCoB neutral category public/typed boundary and no safety claim')
from pathlib import Path
ui=Path('src/Plugin/SplatoonReferenceUi.cs').read_text(encoding='utf-8')
assert 'ImGui.Button("唯讀載入本機 Splatoon")' in ui and 'FileMode.Open,FileAccess.Read,FileShare.Read' in ui
assert '"XIVLauncher","pluginConfigs","Splatoon","DefaultConfig.json"' in ui
assert all(x not in ui for x in ['File.Write','File.Delete','HttpClient','Process.Start','Assembly.Load','GetClipboardText'])
assert 'canApplyReplay(layout.Territory,item.e.ObservedCastIds,sketch)' in ui
assert 'ReplayEditing.CopyGeometry(draft,sourceTerritory,ids,sketch)' in s and 'applyReplay(layout.Territory,item.e.ObservedCastIds,sketch)' in ui
print('PASS local-only Splatoon data and same-zone/action replay geometry gates')

assert 'SaveSplatoonNpcCandidate' in s and 'GetExcelSheet<BNpcName>().TryGetRow(candidate.RequiredNpcNameId' in s
assert 'GetExcelSheet<TerritoryType>().TryGetRow(candidate.Territory' in s and 'GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(candidate.Action' in s
assert 'npc.NameId==npcNameId' in s and 'npc.GameObjectId==snapshot.ObjectId' in s and 'snapshot with{NpcNameId=npcNameId}' in s
assert 'SplatoonNpcRule.SaveCandidate(candidate,sheets,config.Rules,nativeObserved)' in s and 'candidate.RequiredNpcNameId' in s
assert '確認另存' in ui and 'saveNpcCandidate(candidate)' in ui
assert 'OrderByDescending(r=>r.HasNpcMatcher)' in s
print('PASS local disabled NPC rule save, actual NameId snapshot and replay selection')

map_loader=s.split('void LoadMap(MapIdentity identity)',1)[1].split('void DrawMap(',1)[0]
assert "row.DiscoveryFlag!=0" not in map_loader and "MapProjection.Resolve(identity,row.RowId,row.TerritoryType.RowId" in map_loader
assert 'MapUtil.WorldToMap(new Vector2(100,-100),row)' in map_loader and 'data.FileExists(path)' in map_loader
assert '遊戲原圖' in s and '不含探索遮罩' in s and '重新讀取底圖' in s
assert 'MapActorColor(marker)' in s and 'MapActorColor(a)' in s
print('PASS exact native map row and two-point calibration with visible fallback reasons, shared actor category colors')

assert 'native->GetNameId()' in s and 'snapshot with{NativeNpcId=ReadNativeNpcId(npc,snapshot)}' in s
assert 'bool nativeObserved=candidate.RequiredNativeNpcId==0||mapRecording.Frames.Any' in s
assert 'npcOffX=r.NpcOffX' in s and 'NpcExtraRadians=Edit' in s
print('PASS separate typed native NPC identity, recorded exact proof and replay offset editor')

native_npc=s.split('static unsafe uint ReadNativeNpcId',1)[1].split('NativeCastGeometry? ReadNativeCast',1)[0]
assert 'npc.ObjectKind!=ObjectKind.BattleNpc' in native_npc and '(ulong)native->GetGameObjectId()!=snapshot.ObjectId' in native_npc
assert native_npc.count('native->GetNameId()')==2 and not re.search(r'->\w+\s*=(?!=)',native_npc)
assert 'window&&mapCapture&&!replay' in s and 'nativeNpcActions.Contains(snapshot.Action)' in s
print('PASS restricted native getter read on observed enemy casts, no write')

assert 'UcobPositionMarks.Active(active&&config.Enabled&&ultimate.Error is null' in s
assert 'config.EnabledUcobPositionMarks' in s and 'positionRules.Select(m=>m.Oid)' in s and 'Concat(positionLines)' in s
assert 'UcobPositionMarks.Catalog.Any(h=>h.Oid==oid)' in body
assert 'UltimateOptionKind.Hazard' in phase_core and 'UltimateOptionKind.Position' in phase_core
assert '不是半徑、危險區、安全點或移動指示' in phase_core
print('PASS actual spawned Bahamut Moon and Twister position symbol share existing bounded native object proof, distinct default-off selections')

phase_ui=s.split('List<string> UltimateSelection',1)[1].split('Section("自訂模組"',1)[0]
assert all(f'UltimateOptionKind.{kind}=>config.{field}' in phase_ui for kind,field in [
    ('Cast','EnabledUltimateRules'),('Hazard','EnabledUcobHazards'),('Party','EnabledUcobPartyShared'),
    ('Objective','EnabledUcobObjectives'),('Position','EnabledUcobPositionMarks')])
assert 'UltimatePhaseSelection.Independent(options,phase.Name)' in phase_ui and 'DrawUltimateOptions(fight.Territory,phaseOptions,false)' in phase_ui
assert 'DrawUltimateOptions(fight.Territory,related,true)' in phase_ui and '請至下方共用規則設定' not in phase_ui
assert 'UltimatePhaseSelection.SharedFor(options,phase.Name)' in phase_ui
assert 'UltimatePhaseSelection.Set(options,true,UltimateSelection);Save();' in phase_ui
assert 'UltimatePhaseSelection.Set(options,false,UltimateSelection);Save();' in phase_ui
assert 'UltimatePhaseSelection.Set([option],enabled,UltimateSelection);Save();' in phase_ui
assert '###phase-options' in phase_ui and '##ultimate-duty-config' in phase_ui and '###duty-{fight.Territory}' in phase_ui
assert '無可靠現場相位證據' in phase_ui and '單階段批次不改動' in phase_ui
assert 'ImGui.EndTabItem();' in phase_ui and 'ImGui.EndTabBar();' in phase_ui
assert 'if(!shared&&ImGui.Button' in phase_ui and '啟用本副本輪廓##fight-master' in phase_ui
assert phase_ui.count('config.EnabledUltimateDuties.Add(fight.Territory)')==1
assert 'config.Enabled=' not in phase_ui and 'config.Rules' not in phase_ui
assert 'config.BmrReferenceEnabled=bmrEnabled;Save()' in phase_ui
print('PASS actual module entry phase/individual/shared controls and unchanged persisted selection lists')

header=s.split('void DrawBrandHero()',1)[1].split('void DrawGlobalSwitch',1)[0]
assert 'homeIcon is {} icon&&icon.TryGetWrap' in header and 'typeof(Plugin).Assembly.GetName().Version' in header
assert 'DrawBrandHero();' in home and 'Xaiver Draw' in header and 'HomeHeroLayout.Attribution(' in header and 'Maintained by Xiaoye' in (Path(__file__).resolve().parents[1]/'src/Core/HomeHeroLayout.cs').read_text()
assert 'HomeHeroLayout.Measure' in header and 'HomeOverviewLayout.Center' in header and 'HomeCardLayout.Wrap(' in header
assert 'layout.SideBySide' in header and 'layout.LogoSize' in header and 'dl.AddImage(' in header
assert 'https://github.com/' not in header and 'ImGui.SetClipboardText(' not in header and 'GitHub' not in header
top=s.split('DrawGlassSurface.Draw(glass);',1)[1].split('if(ImGui.BeginTabBar("工作台"',1)[0]
assert 'DrawBrand' not in top and 'ImGui.Text' not in top and 'ImGui.Checkbox' not in top
assert 'WorkspaceDashboard.Summarize(ultimate,config.Enabled,config.EnabledUltimateDuties,UltimateSelection)' in s
assert 'RulesAllowedBySwitches' in s and '仍需實際觀察條件' in s and 'DrawModuleSelectionStatus();' in s
assert 'WorkspaceDashboard.Shortcuts' in home and 'DrawBrandHero();' in home
assert s.count('WorkspaceDashboard.FightRecord(')==2 and s.count('DrawModuleSelectionStatus();')==2
assert s.count('DrawGlobalSwitch(active,observedNpcCount);')==1 and s.count('config.Enabled=enabled;Save();')==1
assert '圖形資料庫###library' in s and '設定與說明###settings' in s
print('PASS first native tabs, responsive larger original brand and CJK text, no home GitHub clipboard button, single-column cards')

assert 'config.UltimateColors=UltimateVisualStyle.Normalize(ultimate,config.UltimateColors)' in s
assert 'UltimateVisualStyle.Tint(r,config.UltimateColors)' in s
assert all(x in s for x in ['hazardRules,hazardSamples,config.UltimateColors','objectiveRules,hazardSamples,config.UltimateColors','positionRules,hazardSamples,config.UltimateColors','extraRules,extraCasts,extraParty,local?.GameObjectId??0,config.UltimateColors'])
style_ui=s.split('void DrawUltimateVisualStyle(',1)[1].split('void DrawModules(bool active',1)[0]
assert 'ImGui.ColorEdit4(' in style_ui and 'config.UltimateColors[key]=ImGui.ColorConvertFloat4ToU32(tint)' in style_ui and 'config.UltimateColors.Remove(key)' in style_ui
assert 'UltimateVisualStyle.Preview(ultimate,territory,key,config.UltimateColors)' in style_ui and 'UltimateVisualStyle.Fit(' in style_ui
assert 'ImGui.GetWindowDrawList()' in style_ui and 'ImGui.Dummy(size)' in style_ui
assert all(token not in style_ui for token in ['WorldLines(', 'GetBackgroundDrawList','mapRecording.', 'config.Enabled', 'config.Rules', 'ManualFrame(', 'preview=true'])
assert 'BmrReference.Lines(bmrSnapshot,local.Position.Y,ownBudget.BmrRemaining,out var renderedShapes)' in s and 'ownLines.Concat(bmrLines).Concat(bmrTargetLines).Concat(bmrCircleLines).Concat(bmrEventLines).Concat(bmrBaitShapeLines).ToArray()' in s and '完整顯示 {renderedShapes} 個' in s and 'bmrLines.Take(' not in s and 'frames.Draw(active && config.Enabled,client.TerritoryType,enabledRules' in s
print('PASS isolated per-rule RGBA runtime color path and local-only transparent preview')

# Complete independent shape prefix in production, no global line clipping.
draw_flow=s.split('var ownBudget=new OutlineBudget();',1)[1].split('var ruleLines=ownLines.Concat(bmrLines).ToArray();',1)[0]
sequence=['frames.Draw(', 'ultimateFrames.Draw(', 'UcobHazards.Frame(', 'UcobPartyShared.Frame(', 'UcobObjectives.Frame(', 'UcobPositionMarks.Frame(']
assert [draw_flow.index(x) for x in sequence]==sorted(draw_flow.index(x) for x in sequence)
assert draw_flow.count(',ownBudget)')==6
assert 'customLines.Concat(builtinLines).Concat(hazardLines).Concat(extraLines).Concat(objectiveLines).Concat(positionLines).ToArray()' in draw_flow
assert '.Take(DrawEngine.MaxSegments)' not in draw_flow and 'ownBudgetWarning=ownBudget.Warning' in draw_flow
assert 'if(ownBudgetWarning is {} warning)WithReadingFont(scale=>WorldBudgetWarning(warning,scale));' in s
warning=s.split('void WorldBudgetWarning(',1)[1].split('void DrawSettings(',1)[0]
assert 'ImGui.GetForegroundDrawList()' in warning and 'draw.AddText(ImGui.GetFont(),size' in warning and 'draw.AddRectFilled' in warning and 'WarningTextLayout.Measure' in warning
assert not any(x in warning for x in ['ImGui.Begin(', 'Button(', 'SetNextWindow','config.', 'Target','ActionManager'])
print('PASS independent native complete outline prefix in actual frame and passive warning; no partial line clipping')

# Field waymarks: typed readonly slots, no placement, current context and historical snapshot independent.
w=(Path(__file__).resolve().parents[1]/'src/Plugin/NativeWaymarkReader.cs').read_text()
assert "MarkingController.Instance()" in w and "controller->FieldMarkers" in w and "marker.Active,marker.X,marker.Y,marker.Z" in w
assert "controller==null" in w and "slots.Length!=MapFieldWaymarks.Count" in w and w.count("MapFieldWaymarks.SameContext")==2
assert not any(x in w for x in ["PlaceFieldMarker(","PlacePreset(","ClearFieldMarker(","ClearFieldMarkers(","Hook<","SendPacket(","->FieldMarkers="])
assert "mapActive&&window&&!replay&&inWaymarkDuty&&(config.ShowFieldWaymarks||recordWaymarks)" in s and "currentMap,()=>new MapIdentity(client.TerritoryType,client.MapId),WaymarkContext" in s
assert "frame.Waymarks??[]" in s and "visibleMarkers,actors,ruleLines,fieldWaymarks,targetSigns" in s
assert "config.ShowFieldWaymarks=showWaymarks;Save()" in s and "config.FieldWaymarkSize=MapFieldWaymarks.Size(markerSize);Save()" in s
assert "config.ShowFieldWaymarks&&(replay||active)" in s and "waymarksShown" in s
print("PASS field marker read-only current map, snapshot and UI wiring")

assert "IReadOnlyList<MapWaymark>? Read" in w and "if(controller==null)return null" in w and "MapFieldWaymarks.CompleteSnapshot(result):null" in w
assert "config.RecordFieldWaymarks=recordFieldWaymarks;Save()" in s and "recordWaymarks?fieldWaymarkSnapshot:null" in s
assert "FightRecorder.MatchesCategory(e,categoryFilter)" in s and "fight.Events.Where(FightRecorder.IsCatalogEvidence)" in s
assert "config.ShowFieldWaymarks?fieldWaymarkSnapshot??[]:[]" in s
print("PASS separate waymark log acquisition, valid-snapshot boundary, filter and catalog isolation")

ts=(Path(__file__).resolve().parents[1]/'src/Plugin/NativeTargetSignReader.cs').read_text()
assert "controller->Markers" in ts and "slots[i].Id" in ts and "slots.Length!=MapTargetSigns.Count" in ts
assert "controller==null" in ts and ts.count("MapFieldWaymarks.SameContext")==2
assert not any(x in ts for x in ["PlaceFieldMarker(","PlacePreset(","ClearFieldMarker(","ClearFieldMarkers(","Hook<","SendPacket(","->Markers="])
assert "mapActive&&window&&!replay&&inWaymarkDuty&&(config.ShowTargetSigns||recordTargetSigns)" in s
assert "MapTargetSigns.Bind(targetSignRaw,visibleMarkers,logActorsOnly:true)" in s
assert "frame.TargetSigns??[]" in s and "s.TargetId==marker.Id" in s and "targetSignsShown" in s
assert "config.ShowTargetSigns=showTargetSigns;Save()" in s and "config.RecordTargetSigns=recordSigns;Save()" in s
print("PASS exact typed target markers, observed-only map and anonymous logs")

# V2 is opt-in per additional duty and never overrides the original UCoB reference.
assert 'config.EnabledBmrReferenceDuties=BmrReferenceV2.Normalize(config.EnabledBmrReferenceDuties)' in s
assert 'config.EnabledBmrReferenceDuties.Add(fight.Territory)' in phase_ui and 'config.EnabledBmrReferenceDuties.Remove(fight.Territory)' in phase_ui
assert 'bmrReferenceV2=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.ReferenceV2")' in s
assert 'bmrZone!=BmrReference.Territory&&BmrReferenceV2.Eligible(active,config.Enabled&&bmrOptIn&&config.EnabledUltimateDuties.Contains(bmrZone)' in s
assert 'BmrReferenceV2.TryRead(bmrReferenceV2.InvokeFunc(bmrZone,local!.GameObjectId),bmrZone,local.GameObjectId,local.Position.Y,out var snapshotV2)' in s
assert 'BmrReferenceV2.Lines(snapshotV2,local.Position.Y,ownBudget.BmrRemaining,out var renderedV2)' in s
assert 'config.BmrReferenceEnabled=bmrEnabled;Save()' in phase_ui
print('PASS V1 UCoB unchanged and V2 six independent duty controls, exact read-only handler, complete residual budget')

assert 'config.EnabledBmrTargetDuties=BmrTargetReference.Normalize(config.EnabledBmrTargetDuties)' in s
assert 'bmrTargetReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.TargetReferenceV1")' in s
assert 'config.EnabledBmrTargetDuties.Add(fight.Territory)' in phase_ui and 'config.EnabledBmrTargetDuties.Remove(fight.Territory)' in phase_ui
assert 'config.Enabled&&targetOptIn&&config.EnabledUltimateDuties.Contains(bmrZone)' in s
assert 'bmrIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count' in s
assert 'var ruleLines=ownLines.Concat(bmrLines).Concat(bmrTargetLines).Concat(bmrCircleLines).Concat(bmrEventLines).Concat(bmrBaitShapeLines).ToArray();' in s
print('PASS independent seven-ultimate target circles, no native rule replacement; lowest-priority atomic budget')

assert 'config.EnabledBmrTowerDuties=BmrCircleReference.NormalizeTowers(config.EnabledBmrTowerDuties)' in s
assert 'config.EnabledBmrBaitDuties=BmrCircleReference.NormalizeBaits(config.EnabledBmrBaitDuties)' in s
assert 'bmrCircleReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.CircleReferenceV1")' in s
assert 'bmrIncomplete||targetIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count' in s
assert 'config.EnabledBmrTowerDuties.Add(fight.Territory)' in phase_ui and 'config.EnabledBmrBaitDuties.Add(fight.Territory)' in phase_ui
print('PASS independent native tower and circular bait opt-in, atomic last-priority budget, existing native and BMR layers preserved')

assert 'config.EnabledBmrKnockbackDuties=BmrEventReference.NormalizeKnockbacks(config.EnabledBmrKnockbackDuties)' in s
assert 'config.EnabledBmrTetherDuties=BmrEventReference.NormalizeTethers(config.EnabledBmrTetherDuties)' in s
assert 'bmrEventReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.EventReferenceV1")' in s
assert 'bmrIncomplete||targetIncomplete||circleIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count-bmrCircleLines.Count' in s
assert 'config.EnabledBmrKnockbackDuties.Add(fight.Territory)' in phase_ui and 'config.EnabledBmrTetherDuties.Add(fight.Territory)' in phase_ui
print('PASS independent confirmed knockback ruler and tether endpoint opt-ins, complete residual budget and no old layer changes')

assert 'public List<uint> EnabledBmrBaitShapeDuties {get;set;}=[];' in s
assert 'config.EnabledBmrBaitShapeDuties=BmrBaitShapeReference.Normalize(config.EnabledBmrBaitShapeDuties)' in s
assert 'bmrBaitShapeReference=pi.GetIpcSubscriber<uint,ulong,string>("XaiverBossModReborn.Draw.BaitShapeReferenceV1")' in s
assert 'config.Enabled&&shapeOptIn&&config.EnabledUltimateDuties.Contains(bmrZone)' in s
assert 'bmrIncomplete||targetIncomplete||circleIncomplete||eventIncomplete?0:ownBudget.BmrRemaining-bmrLines.Count-bmrTargetLines.Count-bmrCircleLines.Count-bmrEventLines.Count' in s
assert 'config.EnabledBmrBaitShapeDuties.Add(fight.Territory)' in phase_ui and 'config.EnabledBmrBaitShapeDuties.Remove(fight.Territory)' in phase_ui
print('PASS separate default-off noncircle bait reference and lowest-priority complete budget')

assert '新增端點須相容 BMR .3917，投影未實際出現時不顯示。' in s
print('PASS unchanged observed endpoint controls and explicit projection scope')

assert 'BMR 擊退來源已選 {config.EnabledBmrKnockbackDuties.Count}/4' in s
assert '絕伊甸 Blastburn 量尺與絕亞實際十字須相容 BMR .3918。' in s
print('PASS exact FRU observed ruler opt-in and unchanged existing V2 selection')

# Replay must preserve exact complete live geometry or omit the full invalid layer.
assert "mapRecording.StoredSegments" in s and "mapRecording.BudgetEvictions" in s and "if(frame.RuleLayerOmitted)" in s
assert "不是場上沒有危害" in s and "rules=frame.Rules" in s
replay_core=Path("src/Core/LiveMap.cs").read_text(encoding="utf-8")
assert "MaxReplaySegments=DrawEngine.MaxSegments" in replay_core and "MaxStoredSegments=Capacity*1024" in replay_core
assert "if(layerOmitted)ruleLayer=[];" in replay_core and "StoredSegments-=frames[0].Rules.Count" in replay_core
assert "rules.Where(r=>" not in replay_core and "rules.Take(MaxReplaySegments+1)" in replay_core
print("PASS exact historical outline frame, bounded aggregate storage and explicit replay omission")
