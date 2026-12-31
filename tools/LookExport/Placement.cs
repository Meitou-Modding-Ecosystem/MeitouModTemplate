using System.Numerics;
using Meitou.Data.Characters;

namespace LookExport;

/// <summary>
/// Where an attached part sits on its bone, as Meitou's renderer places it (CharacterContent.AttachToBone): the attachment point's turn, then its
/// position plus the part's own offset, after the part's local placement. Row vectors (System.Numerics), the game's units and axes.
/// </summary>
static class Placement
{
    /// <summary>
    /// The part's offset in its bone's frame: <paramref name="point"/> null puts it at the bone's origin (a bone the skeleton lacks: the root).
    /// </summary>
    public static Matrix4x4 Offset(AttachmentPoint? point, Vector3 pointOffset, Matrix4x4? local)
    {
        var offset = point is null
            ? Matrix4x4.Identity
            : Matrix4x4.CreateFromQuaternion(point.Rotation) * Matrix4x4.CreateTranslation(point.Position + pointOffset);
        return local is { } l ? l * offset : offset;
    }

    /// <summary>
    /// The offset split into position, turn (w x y z) and scale.
    /// </summary>
    public static (float[] Position, float[] Rotation, float[] Scale) Split(Matrix4x4 offset)
    {
        if (!Matrix4x4.Decompose(offset, out var scale, out var turn, out var position))
            throw new InvalidOperationException("an attached part's offset is not a turn, a scale and a move");

        turn = Quaternion.Normalize(turn);
        if (turn.W < 0) turn = -turn;
        return ([position.X, position.Y, position.Z], [turn.W, turn.X, turn.Y, turn.Z], [scale.X, scale.Y, scale.Z]);
    }
}
