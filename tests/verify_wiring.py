"""Check that the Dalamud entry point uses the tested core and registers symmetric callbacks.
This is a source audit, not an in-game integration test."""
from pathlib import Path
s=(Path(__file__).resolve().parents[1]/'src/Plugin/Plugin.cs').read_text()
for token in ['IDalamudPlugin', 'commands.AddHandler("/xaiverdraw"', 'commands.RemoveHandler("/xaiverdraw"',
              'pi.UiBuilder.Draw+=Draw', 'pi.UiBuilder.Draw-=Draw',
              'pi.UiBuilder.OpenConfigUi+=Open', 'pi.UiBuilder.OpenConfigUi-=Open',
              'pi.UiBuilder.OpenMainUi+=Open', 'pi.UiBuilder.OpenMainUi-=Open',
              'client.TerritoryChanged+=TerritoryChanged','client.TerritoryChanged-=TerritoryChanged',
              'DrawEngine.Frame(', 'gui.WorldToScreen(', 'StatusFlags.Hostile',
              'npc.IsCasting','npc.CastActionId','npc.CastActionType','client.IsPvP',
              'ConditionFlag.BetweenAreas','if(!window) {preview=false;manualWorld=false;}', 'observation.Update(active && window && record', 'Arena.ManualFrame(', 'Arena.MapPoint(', 'DrawRules()', 'DrawManual()', 'DrawObservations()', 'Populate(o.Territory,o.Action)']:
    assert token in s, token
for token in ['UseAction(', 'ExecuteCommand(', 'SendPacket(', 'ActionManager.', 'HttpClient','Task.Run(', 'unsafe', 'Hook<']:
    assert token not in s, token
print('PASS actual entry-point wiring source audit and read-only API boundary')
