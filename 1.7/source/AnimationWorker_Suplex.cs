using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;

namespace Suplex;

public class AnimationWorker_Suplex : AnimationWorker_Keyframes
{
    private static readonly ConditionalWeakTable<Pawn, Geometry> geometryByPawn = new();
    private static readonly Func<Verse.Keyframe, Vector3> getOffset = frame => frame.offset;
    private static readonly Func<Vector3, Vector3, float, Vector3> interpolateOffset = Vector3.Lerp;

    internal static void SetGeometry(Pawn pawn, Vector3 travel, Rot4 facing, float angleSign, IntVec3? origin)
    {
        geometryByPawn.AddOrUpdate(pawn, new Geometry(travel, facing, angleSign, origin));
    }

    internal static void ClearGeometry(Pawn pawn) => geometryByPawn.Remove(pawn);

    public override Vector3 OffsetAtTick(int tick, AnimationDef def, PawnRenderNode node, AnimationPart part,
        PawnDrawParms parms)
    {
        if (!geometryByPawn.TryGetValue(parms.pawn, out Geometry geometry))
        {
            return base.OffsetAtTick(tick, def, node, part, parms);
        }
        Vector3 offset = GetKeyframeData(tick, part, getOffset, interpolateOffset);
        Vector3 fromOrigin = geometry.Origin.HasValue ? (geometry.Origin.Value - parms.pawn.Position).ToVector3() : Vector3.zero;
        return fromOrigin + offset.x * geometry.Right + offset.z * geometry.Travel
            + new Vector3(0f, offset.y * 0.1f, offset.y);
    }

    public override float AngleAtTick(int tick, AnimationDef def, PawnRenderNode node, AnimationPart part,
        PawnDrawParms parms)
    {
        float angle = base.AngleAtTick(tick, def, node, part, parms);
        return geometryByPawn.TryGetValue(parms.pawn, out Geometry geometry) ? angle * geometry.AngleSign : angle;
    }

    private sealed class Geometry(Vector3 travel, Rot4 facing, float angleSign, IntVec3? origin)
    {
        internal readonly Vector3 Travel = travel;
        internal readonly Vector3 Right = Vector3.right.RotatedBy(facing);
        internal readonly float AngleSign = angleSign;
        internal readonly IntVec3? Origin = origin;
    }
}
