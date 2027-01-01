using FFXIVClientStructs.FFXIV.Client.Game.UI;
using XaiverDraw.Core;

namespace XaiverDraw;

// Read only, no placement, no raw offsets or packet interception. Game-owned slots A–D, 1–4.
internal static class NativeWaymarkReader
{
    internal static unsafe IReadOnlyList<MapWaymark> Read(bool enabled,MapIdentity before,Func<MapIdentity> current,Func<bool> active)
    {
        if(!enabled)return [];
        try
        {
            if(!MapFieldWaymarks.SameContext(active(),before,current()))return [];
            var controller=MarkingController.Instance();
            if(controller==null)return [];
            var slots=controller->FieldMarkers;
            if(slots.Length!=MapFieldWaymarks.Count)return [];
            var result=new List<MapWaymark>(MapFieldWaymarks.Count);
            for(int i=0;i<MapFieldWaymarks.Count;i++)
            {
                var marker=slots[i];
                if(MapFieldWaymarks.FromNative(i,marker.Active,marker.X,marker.Y,marker.Z) is {} mark)
                    result.Add(mark);
            }
            return MapFieldWaymarks.SameContext(active(),before,current())?MapFieldWaymarks.Normalize(result):[];
        }
        catch(Exception){return [];}
    }
}
