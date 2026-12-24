using Content.Server.Administration;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Parallax;
using Content.Server.Shuttles.Components;
using Content.Server._Daiquiri.Planets;
using Content.Shared.Administration;
using Content.Shared.Atmos;
using Content.Shared.Gravity;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Shuttles.Components;
using Content.Server.Weather;
using Robust.Shared.Console;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Barotrauma;

[AdminCommand(AdminFlags.Admin)]
public sealed partial class BarotraumaMapCommand : LocalizedEntityCommands
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private BiomeSystem _biome = default!;
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private WeatherSystem _weather = default!;

    private const string BiomeId = "Barotrauma";
    private const string CarpMarkerId = "BarotraumaCarps";
    private const string WaterWeatherId = "WeatherBarotraumaWater";
    private const string PlanetName = "barotrauma-planet-name";
    private const float WaterTemperature = 4f;
    private static readonly Color MapLight = Color.FromHex("#2E5A66");

    public override string Command => "barotrauma";
    public override string Description => Loc.GetString("cmd-barotrauma-desc");
    public override string Help => Loc.GetString("cmd-barotrauma-help");

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1)
        {
            shell.WriteLine(Help);
            return;
        }

        if (!int.TryParse(args[0], out var mapInt))
        {
            shell.WriteError(Loc.GetString("cmd-barotrauma-map-parse"));
            return;
        }

        var mapId = new MapId(mapInt);
        var mapUid = _maps.GetMapOrInvalid(mapId);

        if (!mapUid.IsValid())
        {
            shell.WriteError(Loc.GetString("cmd-barotrauma-map-invalid", ("map", mapInt)));
            return;
        }

        int seed;

        if (args.Length >= 2)
        {
            if (!int.TryParse(args[1], out seed))
            {
                shell.WriteError(Loc.GetString("cmd-barotrauma-seed"));
                return;
            }
        }
        else
        {
            seed = new Random().Next();
        }

        if (!_prototype.TryIndex<BiomeTemplatePrototype>(BiomeId, out var biome))
        {
            shell.WriteError(Loc.GetString("cmd-barotrauma-biome", ("biome", BiomeId)));
            return;
        }

        _biome.EnsurePlanet(mapUid, biome, seed, mapLight: MapLight);

        if (EntityManager.TryGetComponent<BiomeComponent>(mapUid, out var biomeComponent))
            _biome.AddMarkerLayer(mapUid, biomeComponent, CarpMarkerId);

        if (EntityManager.TryGetComponent<GravityComponent>(mapUid, out var gravity))
        {
            gravity.Enabled = false;
            gravity.Inherent = false;
            EntityManager.Dirty(mapUid, gravity);
        }

        var moles = new float[Atmospherics.AdjustedNumberOfGases];
        moles[(int) Gas.Water] = Atmospherics.MolesCellStandard * 2f;
        _atmos.SetMapAtmosphere(mapUid, false, new GasMixture(moles, Atmospherics.T0C + WaterTemperature));

        _metaData.SetEntityName(mapUid, Loc.GetString(PlanetName));

        var destination = EntityManager.EnsureComponent<FTLDestinationComponent>(mapUid);
        destination.Enabled = true;
        destination.BeaconsOnly = true;
        EntityManager.Dirty(mapUid, destination);

        EntityManager.EnsureComponent<FTLBeaconComponent>(mapUid);

        var planetMap = EntityManager.EnsureComponent<PlanetMapComponent>(mapUid);
        planetMap.Planet = string.Empty;
        planetMap.Arrivals = 1;

        if (!_maps.IsInitialized(mapId))
            _maps.InitializeMap(mapId);

        _weather.TrySetWeather(mapId, WaterWeatherId, out _);

        shell.WriteLine(Loc.GetString("cmd-barotrauma-done", ("map", mapInt), ("seed", seed)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
            return CompletionResult.FromHintOptions(CompletionHelper.MapIds(EntityManager), Loc.GetString("cmd-barotrauma-hint-map"));

        if (args.Length == 2)
            return CompletionResult.FromHint(Loc.GetString("cmd-barotrauma-hint-seed"));

        return CompletionResult.Empty;
    }
}