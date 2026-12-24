using System.Text.Json;

namespace XaiverDraw.Core;

// Splatoon comparison 6 and 4 use distinct public/native identity namespaces.
// A conservative allowlist: known cosmetic settings may differ; unknown semantics never do.
public static class SplatoonNpcRule
{
    static HashSet<string> Keys(string names)=>new(names.Split(' ',StringSplitOptions.RemoveEmptyEntries),StringComparer.Ordinal);
    static readonly HashSet<string> LayoutMeta=Keys("Name Description Group InternationalName InternationalDescription Enabled ZoneLockH ElementsL DefaultConfigurationName DisableDisabling FreezeDisplayDelay");
    static readonly HashSet<string> LayoutNeutral=Keys("IsZoneBlacklist ConditionalAnd Nodraw JobLock JobLockH DisableInDuty UseTriggers UseDistanceLimit Phase Freezing Scenes Subconfigurations Triggers ProjectionState ForcedProjectorActions BlacklistedProjectorActions");
    static readonly HashSet<string> ShapeMeta=Keys("Name InternationalName Enabled type radius coneAngleMin coneAngleMax refActorComparisonType refActorNPCNameID refActorNPCID refActorRequireCast refActorCastId includeRotation offX offY offZ AdditionalRotation refX refY refZ color Filled fillIntensity overrideFillColor originFillColor endFillColor overlayBGColor overlayTextColor overlayVOffset overlayFScale thicc overlayText overlayTextIntl overlayPlaceholders castAnimation animationColor pulseSize pulseFrequency mechanicType FillStep LegacyFill RenderEngineKind faceplayer");
    static readonly HashSet<string> ShapeNeutral=Keys("refActorType refActorComparisonAnd refActorCastReverse refActorUseCastTime refActorUseOvercast refActorRequireBuff refActorObjectLife refActorTargetingYou refTargetYou refActorRequireAllBuffs refActorRequireBuffsInvert refActorUseBuffTime refActorUseBuffParam refActorBuffTimeMin refActorBuffTimeMax refActorCastTimeMin refActorCastTimeMax refActorIsTetherInvert refActorIsTetherLive refActorIsTetherSource refActorTetherParam1 refActorTetherParam2 refActorTetherParam3 refActorTetherTimeMin refActorTetherTimeMax refActorTether refActorUseTransformation refMark refMarkID refActorNamePlateIconID LimitDistance LimitDistanceInvert LimitRotation DistanceMax DistanceMin DistanceSourceX DistanceSourceY DistanceSourceZ UseDistanceSourcePlaceholder RotationOverride RotationOverrideFaceMode FaceMe FaceInvert Nodraw Conditional ConditionalInvert ConditionalReset includeHitbox includeOwnHitbox UseHitboxRadius Donut TargetAlteration onlyTargetable onlyUnTargetable onlyVisible tether ExtraTetherLength MapEffects MapEffectAnd MapEffectInvert AnimationIds AnimationInverted Enumeration UsePlaceholderAsRefPosition UsePlaceholderAsOffPosition ObjectKinds UseCastTarget UseCastPosition UseCastRotation IsDead IsCapturing EnablePointerLine PairingMode CastFractionOverride LineEndA LineEndB LineAddHitboxLengthX LineAddHitboxLengthY LineAddHitboxLengthZ LineAddHitboxLengthXA LineAddHitboxLengthYA LineAddHitboxLengthZA LineAddPlayerHitboxLengthX LineAddPlayerHitboxLengthY LineAddPlayerHitboxLengthZ LineAddPlayerHitboxLengthXA LineAddPlayerHitboxLengthYA LineAddPlayerHitboxLengthZA");
    static bool Neutral(JsonElement e)=>e.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.False=>true,
        JsonValueKind.Number=>e.TryGetDouble(out var n)&&n==0,
        JsonValueKind.Array=>e.GetArrayLength()==0,
        _=>false
    };
    static bool Allow(JsonElement e,HashSet<string> meta,HashSet<string> neutral,bool layout=false)
    {
        foreach(var p in e.EnumerateObject())
        {
            if(meta.Contains(p.Name))continue;
            if(layout&&p.Name=="DCond")
            {
                // source 0 = unrestricted; 5 is excluded until combat-condition coverage implemented.
                if(p.Value.ValueKind==JsonValueKind.Number&&p.Value.TryGetInt32(out int n)&&n==0)continue;
                return false;
            }
            if(!neutral.Contains(p.Name)||!Neutral(p.Value))return false;
        }
        return true;
    }
    public static bool LayoutSafe(JsonElement l,JsonElement elements)
        =>Allow(l,LayoutMeta,LayoutNeutral,true)&&elements.EnumerateArray().All(e=>e.ValueKind==JsonValueKind.Object&&
            new[]{"Conditional","ConditionalInvert","ConditionalReset"}.All(k=>!e.TryGetProperty(k,out var p)||p.ValueKind==JsonValueKind.False));
    public static Rule? TryDraft(JsonElement e,uint zone,uint[] ids,Rule? sketch)
    {
        if(sketch is null||!Allow(e,ShapeMeta,ShapeNeutral)||ids.Length!=1||
           !e.TryGetProperty("refActorCastId",out var rawIds)||rawIds.GetArrayLength()!=1||
           !e.TryGetProperty("refActorRequireCast",out var cast)||cast.ValueKind!=JsonValueKind.True||
           !e.TryGetProperty("refActorComparisonType",out var cmp)||!cmp.TryGetInt32(out int c)||c is not (4 or 6)||
           !e.TryGetProperty(c==6?"refActorNPCNameID":"refActorNPCID",out var name)||!name.TryGetUInt32(out uint npc)||npc==0||
           (e.TryGetProperty(c==6?"refActorNPCID":"refActorNPCNameID",out var other)&&!Neutral(other))||
           !e.TryGetProperty("type",out var type)||!type.TryGetInt32(out int t)||t is not (1 or 4)||
           t==4&&(!e.TryGetProperty("includeRotation",out var rotation)||rotation.ValueKind!=JsonValueKind.True))
            return null;
        bool TryNumber(string k,out float value)
        {
            value=0;
            return !e.TryGetProperty(k,out var v)||(v.ValueKind==JsonValueKind.Number&&v.TryGetSingle(out value)&&float.IsFinite(value));
        }
        if(!TryNumber("offX",out float x)||!TryNumber("offY",out float y)||!TryNumber("offZ",out float z)||
           !TryNumber("AdditionalRotation",out float extra)||!TryNumber("refX",out _)||!TryNumber("refY",out _)||!TryNumber("refZ",out _))return null;
        bool rotated=false;
        if(e.TryGetProperty("includeRotation",out var rot))
        {
            if(rot.ValueKind is not (JsonValueKind.True or JsonValueKind.False))return null;
            rotated=rot.GetBoolean();
        }
        // refX/Y/Z is unused by the source actor-centered circle/fan renderer, not a fixed location.
        // A nonrotated circle ignores AdditionalRotation; conservatively reject rather than silently alter it.
        if(!rotated&&extra!=0)return null;
        // Retain old zero-offset catalog identity to avoid duplicating old rule keys.
        bool rotateOffset=rotated&&(x!=0||y!=0||z!=0||extra!=0);
        var result=sketch with{Territory=zone,Action=ids[0],RequiredNpcNameId=c==6?npc:0,RequiredNativeNpcId=c==4?npc:0,
             NpcOffX=x,NpcOffY=y,NpcOffZ=z,NpcExtraRadians=extra,NpcRotateOffset=rotateOffset,Enabled=false,
             Label=c==6?$"NPC {npc} 技能 {ids[0]}":$"原生 NPC {npc} 技能 {ids[0]}",Module="本機 Splatoon"};
        return result.Valid?result:null;
    }
    public static Rule? SaveCandidate(Rule rule,bool sheetsValid,IReadOnlyList<Rule> existing,bool nativeObserved=false)
    {
        if(!sheetsValid||!rule.Valid||!rule.HasNpcMatcher||(rule.RequiredNativeNpcId!=0&&!nativeObserved)||existing.Count>=DrawEngine.MaxRules||
           existing.Count(r=>r.Territory==rule.Territory&&r.Action==rule.Action)>=8||
           existing.Any(r=>r with{Enabled=false}==rule with{Enabled=false}))return null;
        return rule with{Enabled=false};
    }
}
