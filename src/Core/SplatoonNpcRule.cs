using System.Text.Json;

namespace XaiverDraw.Core;

// Only Splatoon comparison type 6 (NPC Name ID, IBattleNpc.NameId).
// A conservative allowlist: known cosmetic settings may differ; unknown semantics never do.
public static class SplatoonNpcRule
{
    static HashSet<string> Keys(string names)=>new(names.Split(' ',StringSplitOptions.RemoveEmptyEntries),StringComparer.Ordinal);
    static readonly HashSet<string> LayoutMeta=Keys("Name Description Group InternationalName InternationalDescription Enabled ZoneLockH ElementsL DefaultConfigurationName DisableDisabling FreezeDisplayDelay");
    static readonly HashSet<string> LayoutNeutral=Keys("IsZoneBlacklist ConditionalAnd Nodraw JobLock JobLockH DisableInDuty UseTriggers UseDistanceLimit Phase Freezing Scenes Subconfigurations Triggers ProjectionState ForcedProjectorActions BlacklistedProjectorActions");
    static readonly HashSet<string> ShapeMeta=Keys("Name InternationalName Enabled type radius coneAngleMin coneAngleMax refActorComparisonType refActorNPCNameID refActorRequireCast refActorCastId includeRotation color Filled fillIntensity overrideFillColor originFillColor endFillColor overlayBGColor overlayTextColor overlayVOffset overlayFScale thicc overlayText overlayTextIntl overlayPlaceholders castAnimation animationColor pulseSize pulseFrequency mechanicType FillStep LegacyFill RenderEngineKind faceplayer");
    static readonly HashSet<string> ShapeNeutral=Keys("refActorType refActorComparisonAnd refActorCastReverse refActorUseCastTime refActorUseOvercast refActorRequireBuff refActorObjectLife refActorTargetingYou refTargetYou refActorRequireAllBuffs refActorRequireBuffsInvert refActorUseBuffTime refActorUseBuffParam refActorBuffTimeMin refActorBuffTimeMax refActorCastTimeMin refActorCastTimeMax refActorIsTetherInvert refActorIsTetherLive refActorIsTetherSource refActorTetherParam1 refActorTetherParam2 refActorTetherParam3 refActorTetherTimeMin refActorTetherTimeMax refActorTether refActorUseTransformation refMark refMarkID refActorNamePlateIconID LimitDistance LimitDistanceInvert LimitRotation DistanceMax DistanceMin DistanceSourceX DistanceSourceY DistanceSourceZ UseDistanceSourcePlaceholder RotationOverride RotationOverrideFaceMode FaceMe FaceInvert Nodraw Conditional ConditionalInvert ConditionalReset includeHitbox includeOwnHitbox UseHitboxRadius Donut TargetAlteration onlyTargetable onlyUnTargetable onlyVisible tether ExtraTetherLength MapEffects MapEffectAnd MapEffectInvert AnimationIds AnimationInverted Enumeration UsePlaceholderAsRefPosition UsePlaceholderAsOffPosition ObjectKinds UseCastTarget UseCastPosition UseCastRotation IsDead IsCapturing EnablePointerLine PairingMode CastFractionOverride refX refY refZ offX offY offZ AdditionalRotation LineEndA LineEndB LineAddHitboxLengthX LineAddHitboxLengthY LineAddHitboxLengthZ LineAddHitboxLengthXA LineAddHitboxLengthYA LineAddHitboxLengthZA LineAddPlayerHitboxLengthX LineAddPlayerHitboxLengthY LineAddPlayerHitboxLengthZ LineAddPlayerHitboxLengthXA LineAddPlayerHitboxLengthYA LineAddPlayerHitboxLengthZA");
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
           !e.TryGetProperty("refActorComparisonType",out var cmp)||!cmp.TryGetInt32(out int c)||c!=6||
           !e.TryGetProperty("refActorNPCNameID",out var name)||!name.TryGetUInt32(out uint npc)||npc==0||
           !e.TryGetProperty("type",out var type)||!type.TryGetInt32(out int t)||t is not (1 or 4)||
           t==4&&(!e.TryGetProperty("includeRotation",out var rotation)||rotation.ValueKind!=JsonValueKind.True))
            return null;
        var result=sketch with{Territory=zone,Action=ids[0],RequiredNpcNameId=npc,Enabled=false,Label=$"NPC {npc} 技能 {ids[0]}",Module="本機 Splatoon"};
        return result.Valid?result:null;
    }
    public static Rule? SaveCandidate(Rule rule,bool sheetsValid,IReadOnlyList<Rule> existing)
    {
        if(!sheetsValid||!rule.Valid||rule.RequiredNpcNameId==0||existing.Count>=DrawEngine.MaxRules||
           existing.Count(r=>r.Territory==rule.Territory&&r.Action==rule.Action)>=8||
           existing.Any(r=>r with{Enabled=false}==rule with{Enabled=false}))return null;
        return rule with{Enabled=false};
    }
}
