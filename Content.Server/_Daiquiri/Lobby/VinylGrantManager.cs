using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Robust.Shared.ContentPack;
using Robust.Shared.IoC;
using Robust.Shared.Log;

namespace Content.Server._Daiquiri.Lobby;

/// <summary>
/// Daiquiri
/// Хранилище выданных пластинок, переживает перезапуск сервера.
/// </summary>
public sealed partial class VinylGrantManager : IVinylGrants
{
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private ILogManager _log = default!;

    private const string GrantsFileName = "vinyl_grants.json";

    private Dictionary<Guid, HashSet<string>>? _grants;
    private ISawmill? _sawmill;

    private ISawmill Sawmill => _sawmill ??= _log.GetSawmill("daiquiri.vinyl_grants");

    public bool HasGrant(Guid userId, string vinylId)
    {
        return Grants.TryGetValue(userId, out var vinyls) && vinyls.Contains(vinylId);
    }

    public HashSet<string> GetGrants(Guid userId)
    {
        return Grants.TryGetValue(userId, out var vinyls) ? new HashSet<string>(vinyls) : [];
    }

    public void Grant(Guid userId, string vinylId)
    {
        if (!Grants.TryGetValue(userId, out var vinyls))
        {
            vinyls = new HashSet<string>();
            Grants[userId] = vinyls;
        }
        vinyls.Add(vinylId);
        SaveGrants();
    }

    public void GrantMany(IEnumerable<Guid> userIds, string vinylId)
    {
        var any = false;
        foreach (var userId in userIds)
        {
            any = true;
            if (!Grants.TryGetValue(userId, out var vinyls))
            {
                vinyls = new HashSet<string>();
                Grants[userId] = vinyls;
            }
            vinyls.Add(vinylId);
        }

        if (any)
            SaveGrants();
    }

    private Dictionary<Guid, HashSet<string>> Grants
    {
        get
        {
            if (_grants == null)
                _grants = LoadGrants();
            return _grants;
        }
    }

    private string? GrantsPath()
    {
        var root = _resources.UserData.RootDir;
        return root == null ? null : Path.Combine(root, GrantsFileName);
    }

    private Dictionary<Guid, HashSet<string>> LoadGrants()
    {
        var path = GrantsPath();
        if (path == null || !File.Exists(path))
            return new Dictionary<Guid, HashSet<string>>();

        try
        {
            var json = File.ReadAllText(path);
            var data = JsonSerializer.Deserialize<Dictionary<Guid, HashSet<string>>>(json);
            if (data != null)
                return data;

            Sawmill.Error($"Vinyl grants file '{path}' contains no data; starting with empty grants.");
            BackupCorruptFile(path);
        }
        catch (Exception e)
        {
            Sawmill.Error($"Failed to read vinyl grants file '{path}': {e}");
            BackupCorruptFile(path);
        }

        return new Dictionary<Guid, HashSet<string>>();
    }

    private void BackupCorruptFile(string path)
    {
        try
        {
            var backup = $"{path}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmssfff}.bak";
            File.Copy(path, backup, overwrite: false);
            Sawmill.Warning($"Saved a backup of the unreadable vinyl grants file to '{backup}'.");
        }
        catch (Exception e)
        {
            Sawmill.Error($"Failed to back up unreadable vinyl grants file '{path}': {e}");
        }
    }

    private void SaveGrants()
    {
        var path = GrantsPath();
        if (path == null || _grants == null)
            return;

        string? tempPath = null;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            tempPath = $"{path}.tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(_grants));
            File.Move(tempPath, path, overwrite: true);
            tempPath = null;
        }
        catch (Exception e)
        {
            Sawmill.Error($"Failed to save vinyl grants to '{path}': {e}");
            if (tempPath != null)
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch (Exception cleanupError)
                {
                    Sawmill.Warning($"Failed to clean up temporary vinyl grants file '{tempPath}': {cleanupError}");
                }
            }
        }
    }
}
