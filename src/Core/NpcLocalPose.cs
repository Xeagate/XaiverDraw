using System.Numerics;

namespace XaiverDraw.Core;
// Source evidence: Splatoon DirectX11 renderer circle and fan anchor transforms;
// independently expressed using X/Z world positions and actor yaw.
public static class NpcLocalPose
{
    public static bool TryApply(Rule r,Vector3 center,float yaw,out Vector3 p,out float facing)
    {
        p=center;facing=yaw;
        if(!r.NpcMatcherValid||!DrawEngine.IsFinite(center)||!float.IsFinite(yaw))return false;
        if(!r.HasNpcMatcher)return true;
        if(!r.NpcRotateOffset)
        {
            p+=new Vector3(r.NpcOffX,r.NpcOffZ,r.NpcOffY);
        }
        else
        {
            // Circle AdditionalRotation rotates the offset; fan AdditionalRotation changes only direction.
            float offsetYaw=yaw-(r.Shape==Shape.Circle?r.NpcExtraRadians:0);
            float x=-r.NpcOffX,z=r.NpcOffY;
            p+=new Vector3(x*MathF.Cos(offsetYaw)+z*MathF.Sin(offsetYaw),r.NpcOffZ,
                           -x*MathF.Sin(offsetYaw)+z*MathF.Cos(offsetYaw));
            if(r.Shape==Shape.Cone)facing=yaw-r.NpcExtraRadians;
        }
        return DrawEngine.IsFinite(p)&&float.IsFinite(facing);
    }
}
