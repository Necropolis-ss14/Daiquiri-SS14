using System;
using Content.Shared._Daiquiri.Lobby;
using Robust.Client;
using Robust.Shared.Network;

namespace Content.Client._Daiquiri.Lobby;

public interface IClientVinylGrants
{
    event Action? Updated;

    void Initialize();
    bool IsGranted(string vinylId);
}

/// <summary>
/// Daiquiri
/// Выданные игроку пластинки, приходят с сервера.
/// </summary>
public sealed partial class ClientVinylGrants : IClientVinylGrants
{
    [Dependency] private IClientNetManager _netMgr = default!;
    [Dependency] private IBaseClient _client = default!;

    private HashSet<string> _granted = [];

    public event Action? Updated;

    public void Initialize()
    {
        _netMgr.RegisterNetMessage<MsgVinylGrants>(OnGrants);
        _client.RunLevelChanged += OnRunLevelChanged;
    }

    private void OnRunLevelChanged(object? sender, RunLevelChangedEventArgs e)
    {
        if (e.NewLevel is not (ClientRunLevel.Initialize or ClientRunLevel.Connecting))
            return;

        if (_granted.Count == 0)
            return;

        _granted.Clear();
        Updated?.Invoke();
    }

    private void OnGrants(MsgVinylGrants message)
    {
        _granted = new HashSet<string>(message.Vinyls);
        Updated?.Invoke();
    }

    public bool IsGranted(string vinylId) => _granted.Contains(vinylId);
}
