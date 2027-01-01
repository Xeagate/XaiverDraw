using FFXIVClientStructs.FFXIV.Client.Game.UI;
using XaiverDraw.Core;

namespace XaiverDraw;

internal static class NativeTargetSignReader
{
    // Typed readonly slots; never place/clear a mark or modify a selected target.
    internal static unsafe IReadOnlyList<ulong>? Read(bool enabled,MapIdentity before,Func<MapIdentity> current,Func<bool> active)
    {
        if(!enabled)return null;
        try
        {
            if(!MapFieldWaymarks.SameContext(active(),before,current()))return null;
            var controller=MarkingController.Instance();
            if(controller==null)return null;
            var slots=controller->Markers;
            if(slots.Length!=MapTargetSigns.Count)return null;
            var result=new ulong[MapTargetSigns.Count];
            for(int i=0;i<result.Length;i++)result[i]=slots[i].Id;
            return MapFieldWaymarks.SameContext(active(),before,current())?result:null;
        }
        catch(Exception){return null;}
    }
}
