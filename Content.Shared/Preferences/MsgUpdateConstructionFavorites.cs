using Content.Shared.Construction.Prototypes;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Preferences;

/// <summary>
/// The client sends this to update their construction favorites.
/// </summary>
public sealed class MsgUpdateConstructionFavorites : NetMessage
{
    private const int MaxFavorites = 4096;

    public override MsgGroups MsgGroup => MsgGroups.Command;

    public List<ProtoId<ConstructionPrototype>> Favorites = [];

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        var length = buffer.ReadVariableInt32();
        if (length < 0 || length > MaxFavorites)
            throw new InvalidOperationException($"Invalid construction favorites count: {length}");

        Favorites.Clear();
        for (var i = 0; i < length; i++)
        {
            var favorite = buffer.ReadString();
            if (string.IsNullOrEmpty(favorite))
                throw new InvalidOperationException("Invalid construction favorite prototype id.");

            Favorites.Add(new ProtoId<ConstructionPrototype>(favorite));
        }
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.WriteVariableInt32(Favorites.Count);
        foreach (var favorite in Favorites)
        {
            buffer.Write(favorite);
        }
    }
}
