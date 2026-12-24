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
for token in ['UseAction(', 'ExecuteCommand(', 'SendPacket(', 'ActionManager.', 'HttpClient','Task.Run(', 'unsafe', 'Hook<']:
    assert token not in s, token
for tab in ["模組 Modules","快速繪圖 Quick Draw","即時戰場 Live Map","戰鬥記錄 Fight Log","圖形資料庫 Library"]:
    assert tab in s,tab
assert [s.index(tab) for tab in ["模組 Modules","快速繪圖 Quick Draw","即時戰場 Live Map","戰鬥記錄 Fight Log","圖形資料庫 Library"]] == sorted(s.index(tab) for tab in ["模組 Modules","快速繪圖 Quick Draw","即時戰場 Live Map","戰鬥記錄 Fight Log","圖形資料庫 Library"])
for token in ["oldVersion<2", "ModuleLibrary.TryImport", "m.Rules.Select(r=>r with{Enabled=false})","config.DisabledModules.Add(key2)", "npc.CastTargetObjectId","objects.SearchById", "frames.Reset()","client.MapIdChanged+=MapChanged","client.MapIdChanged-=MapChanged","data.GetExcelSheet<Map>()","MapUtil.WorldToMap(","textures.GetFromGame(path)","mapRecording.Capture(","member.GameObject","texture.TryGetWrap(","mapRecording.Clear()"]:
    assert token in s,token
for token in ["首頁 Home","DrawHome()","fight.Update(","DrawFightLog()","DrawObservedLibrary()","DrawActorPanel()","FightRecorder.ExportText(filtered)","FightRecorder.ExportJson(filtered)","ConditionFlag.BoundByDuty","bc.StatusList","ch.ClassJob.RowId","GetFromManifestResource","fight.Clear()"]:
    assert token in s,token
for token in ["UltimateCatalog.Load()","ultimate.Active(client.TerritoryType,config.Enabled,config.EnabledUltimateDuties,config.EnabledUltimateRules)","ultimateFrames.Draw(active && config.Enabled","config.EnabledUltimateDuties","config.EnabledUltimateRules","phase.Rules.Count==0","UltimateCatalog.Partial.Contains","Save();"]:
    assert token in s,token
theme=(Path(__file__).resolve().parents[1]/'src/Plugin/DrawThemeScope.cs').read_text()
assert "using var localStyle=new DrawThemeScope(Palette)" in s
assert "ImGui.SetNextWindowSize(new Vector2(850,700)" in s
assert "ImGui.PushStyleColor" in theme and "ImGui.PopStyleColor(colors)" in theme and "ImGui.PushStyleVar" in theme and "ImGui.PopStyleVar(vars)" in theme
assert "GetStyle()" not in theme and "Font" not in theme
assert "ThemePalette.SafeIndex(config.Theme)" in s and "config.Theme=theme;Save()" in s
assert "member.Name" not in s and "ContentId" not in s and "obj.Name" not in s
print('PASS actual entry-point wiring, module gates, observed map/fight source and anonymized local export boundary')
