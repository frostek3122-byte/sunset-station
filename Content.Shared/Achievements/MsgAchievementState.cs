using System.IO;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared.Achievements;

public sealed class MsgAchievementState : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    public AchievementSnapshot Snapshot = new([]);

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        var length = buffer.ReadVariableInt32();
        using var stream = new MemoryStream(length);
        buffer.ReadAlignedMemory(stream, length);
        Snapshot = serializer.Deserialize<AchievementSnapshot>(stream);
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(stream, Snapshot);
        var length = (int) stream.Length;
        buffer.WriteVariableInt32(length);
        buffer.Write(stream.GetBuffer().AsSpan(0, length));
    }
}
