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
print('PASS actual entry-point wiring source audit, module migration/import gate, observed target and read-only API boundary')
