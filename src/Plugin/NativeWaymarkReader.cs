using FFXIVClientStructs.FFXIV.Client.Game.UI;
using XaiverDraw.Core;

namespace XaiverDraw;

// Read only, no placement, no raw offsets or packet interception. Game-owned slots A–D, 1–4.
internal static class NativeWaymarkReader
{
    internal static unsafe IReadOnlyList<MapWaymark>? Read(bool enabled,MapIdentity before,Func<MapIdentity> current,Func<bool> active)
    {
        if(!enabled)return null;
        try
        {
            if(!MapFieldWaymarks.SameContext(active(),before,current()))return null;
            var controller=MarkingController.Instance();
            if(controller==null)return null;
            var slots=controller->FieldMarkers;
            if(slots.Length!=MapFieldWaymarks.Count)return null;
            var result=new List<MapWaymark>(MapFieldWaymarks.Count);
            for(int i=0;i<MapFieldWaymarks.Count;i++)
            {
                var marker=slots[i];
                if(!marker.Active)continue;
                if(MapFieldWaymarks.FromNative(i,marker.Active,marker.X,marker.Y,marker.Z) is not {} mark)return null;
                result.Add(mark);
            }
            return MapFieldWaymarks.SameContext(active(),before,current())?MapFieldWaymarks.CompleteSnapshot(result):null;
        }
        catch(Exception){return null;}
    }
}
