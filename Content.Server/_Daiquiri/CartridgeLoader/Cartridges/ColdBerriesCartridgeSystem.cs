using System.Linq;
using System.Numerics;
using Content.Server.Administration.Logs;
using Content.Server.CartridgeLoader;
using Content.Server.Chat.Managers;
using Content.Server.Station.Systems;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared._Daiquiri.ColdBerries;
using Content.Shared._NullLink;
using Content.Shared.Access.Systems;
using Content.Shared.CartridgeLoader;
using Content.Shared.Database;
using Content.Shared.Delivery;
using Content.Shared.FingerprintReader;
using Content.Shared.Forensics.Components;
using Content.Shared.Labels.EntitySystems;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared._Starlight.Cargo.Mailboxes;
using Robust.Server.Player;
using Robust.Shared.Containers;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class ColdBerriesCartridgeSystem : EntitySystem
{
    private const string CreditsResource = "credits";
    private const string ParcelPrototype = "ColdBerriesPackage";
    private const string MailContainer = "mail_storage";

    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private ISharedNullLinkPlayerResourcesManager _playerResources = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private SharedIdCardSystem _idCard = default!;
    [Dependency] private LabelSystem _label = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private FingerprintReaderSystem _fingerprints = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private IChatManager _chat = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ColdBerriesCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
    }

    private void OnUiMessage(EntityUid uid, ColdBerriesCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not ColdBerriesUiMessageEvent message)
            return;

        if (!_playerManager.TryGetSessionByEntity(args.Actor, out var session))
            return;

        if (!TryGetEntity(args.LoaderUid, out var loaderUid) || loaderUid is not { } loader)
            return;

        switch (message.Action)
        {
            case ColdBerriesUiAction.RequestBalance:
                SendState(loader, session, true, string.Empty);
                break;
            case ColdBerriesUiAction.Buy:
                Buy(loader, session, args.Actor, message.ProductId);
                break;
        }
    }

    private void Buy(EntityUid loader, ICommonSession session, EntityUid actor, string productId)
    {
        if (!_proto.TryIndex(productId, out ColdBerriesProductPrototype? product))
        {
            SendState(loader, session, false, "coldberries-error-unavailable");
            return;
        }

        if (product.Price <= 0)
        {
            SendState(loader, session, false, "coldberries-error-unavailable");
            return;
        }

        if (!_proto.HasIndex<EntityPrototype>(product.Product))
        {
            SendState(loader, session, false, "coldberries-error-unavailable");
            return;
        }

        if (!_playerResources.TryGetResource(session, CreditsResource, out var rawBalance) ||
            rawBalance < product.Price)
        {
            SendState(loader, session, false, "coldberries-error-insufficient");
            return;
        }

        if (!_playerResources.TryUpdateResource(session, CreditsResource, -product.Price, source: "Покупка ColdBerries"))
        {
            SendState(loader, session, false, "coldberries-error-insufficient");
            return;
        }

        var recipient = GetRecipientName(actor);
        var job = GetJobId(actor);
        var jobTitle = GetRecipientJobTitle(actor, job);
        var station = _station.GetOwningStation(actor);
        var coords = Transform(actor).Coordinates;

        var teleporter = FindMailTeleporter(actor, station);
        var parcelCoords = teleporter is { } teleporterUid ? Transform(teleporterUid).Coordinates : coords;

        var parcel = Spawn(ParcelPrototype, parcelCoords);
        var delivery = EnsureComp<DeliveryComponent>(parcel);
        delivery.RecipientName = recipient;
        delivery.RecipientJobId = job?.Id ?? string.Empty;
        delivery.RecipientJobTitle = jobTitle;
        delivery.RecipientStation = station;
        delivery.SystemDeliverySpawn = true;
        delivery.IsLocked = true;
        delivery.Rewarded = true;
        delivery.WasPenalized = true;
        Dirty(parcel, delivery);
        _label.Label(parcel, recipient);

        if (TryComp<FingerprintComponent>(actor, out var fingerprint) &&
            !string.IsNullOrWhiteSpace(fingerprint.Fingerprint) &&
            TryComp<FingerprintReaderComponent>(parcel, out var reader))
        {
            _fingerprints.AddAllowedFingerprint((parcel, reader), fingerprint.Fingerprint);
        }

        var item = Spawn(product.Product, Transform(parcel).Coordinates);

        if (!_container.TryGetContainer(parcel, delivery.Container, out var container) ||
            !_container.Insert(item, container))
        {
            QueueDel(parcel);
            QueueDel(item);

            _playerResources.TryUpdateResource(session, CreditsResource, product.Price, source: "Возврат ColdBerries");
            SendState(loader, session, false, "coldberries-error-unavailable");
            return;
        }

        var deliveredToTeleporter = teleporter != null;
        var deliveredToMailbox = false;

        if (!deliveredToTeleporter)
        {
            var mailbox = FindMailbox(actor, job, station);
            deliveredToMailbox = mailbox is { } box &&
                _container.TryGetContainer(box, MailContainer, out var mailboxContainer) &&
                _container.Insert(parcel, mailboxContainer);
        }

        _adminLogger.Add(
            LogType.Action,
            LogImpact.Medium,
            $"{ToPrettyString(actor):player} bought {product.Product} for {product.Price} credits via ColdBerries " +
            $"(teleporter: {deliveredToTeleporter}, mailbox: {deliveredToMailbox})");

        var location = deliveredToTeleporter
            ? "coldberries-location-teleporter"
            : deliveredToMailbox
                ? "coldberries-location-mailbox"
                : "coldberries-location-floor";

        var itemName = Loc.GetString(_proto.Index<EntityPrototype>(product.Product).Name);

        _chat.SendAdminAlert(Loc.GetString(
            "coldberries-admin-purchase",
            ("character", recipient),
            ("account", session.Name),
            ("item", itemName),
            ("price", product.Price),
            ("location", Loc.GetString(location))));

        var message = deliveredToTeleporter
            ? "coldberries-purchase-success-teleporter"
            : deliveredToMailbox
                ? "coldberries-purchase-success"
                : "coldberries-purchase-success-floor";

        SendState(loader, session, true, message);
    }

    private EntityUid? FindMailTeleporter(EntityUid actor, EntityUid? station)
    {
        if (station is not { } stationUid)
            return null;

        var actorPosition = Transform(actor).WorldPosition;
        EntityUid? best = null;
        var bestDistance = float.MaxValue;

        var query = EntityQueryEnumerator<DeliverySpawnerComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (_station.GetOwningStation(uid) != stationUid)
                continue;

            var position = Transform(uid).WorldPosition;
            var distance = (position - actorPosition).LengthSquared();
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = uid;
        }

        return best;
    }

    private EntityUid? FindMailbox(
        EntityUid actor,
        ProtoId<JobPrototype>? job,
        EntityUid? station)
    {
        if (job is null)
            return null;

        var departments = new List<string>();

        if (_jobs.TryGetPrimaryDepartment(job.Value, out var primary))
            departments.Add(primary.ID);

        if (_jobs.TryGetAllDepartments(job.Value, out var all))
        {
            foreach (var department in all)
            {
                if (!departments.Contains(department.ID))
                    departments.Add(department.ID);
            }
        }

        if (departments.Count == 0)
            return null;

        var query = EntityQueryEnumerator<MailBoxComponent>();
        while (query.MoveNext(out var boxUid, out var box))
        {
            if (!departments.Contains(box.Department.Id))
                continue;

            if (station is { } ownedStation && _station.GetOwningStation(boxUid) != ownedStation)
                continue;

            if (!_container.TryGetContainer(boxUid, MailContainer, out _))
                continue;

            return boxUid;
        }

        return null;
    }

    private string GetRecipientName(EntityUid actor)
    {
        _playerManager.TryGetSessionByEntity(actor, out var session);
        var ckey = session?.Name;

        var candidates = new List<string>();

        if (_mind.TryGetMind(actor, out _, out var mind) &&
            !string.IsNullOrWhiteSpace(mind.CharacterName))
            candidates.Add(mind.CharacterName);

        if (_idCard.TryFindIdCard(actor, out var idCard) &&
            !string.IsNullOrWhiteSpace(idCard.Comp.FullName))
            candidates.Add(idCard.Comp.FullName);

        var entityName = Name(actor);
        if (!string.IsNullOrWhiteSpace(entityName))
            candidates.Add(entityName);

        foreach (var candidate in candidates)
        {
            if (!LooksLikeCKey(candidate, ckey))
                return candidate;
        }

        return candidates.Count > 0 ? candidates[0] : Loc.GetString("delivery-recipient-no-name");
    }

    private string? GetRecipientJobTitle(EntityUid actor, ProtoId<JobPrototype>? job)
    {
        if (job is { } jobId)
            return _proto.Index(jobId).LocalizedName;

        if (_idCard.TryFindIdCard(actor, out var idCard) &&
            !string.IsNullOrWhiteSpace(idCard.Comp.LocalizedJobTitle))
            return idCard.Comp.LocalizedJobTitle;

        return null;
    }

    private static bool LooksLikeCKey(string name, string? ckey)
    {
        return !string.IsNullOrWhiteSpace(ckey) &&
               name.Equals(ckey, StringComparison.OrdinalIgnoreCase);
    }

    private ProtoId<JobPrototype>? GetJobId(EntityUid actor)
    {
        if (_mind.TryGetMind(actor, out var mindId, out _) &&
            _jobs.MindTryGetJobId(mindId, out var job))
            return job;

        if (_idCard.TryFindIdCard(actor, out var idCard) &&
            idCard.Comp.JobPrototype is { } cardJob)
            return cardJob;

        return null;
    }

    private void SendState(
        EntityUid loader,
        ICommonSession session,
        bool success,
        string message,
        string productId = "")
    {
        var balance = 0;
        if (_playerResources.TryGetResource(session, CreditsResource, out var credits) && credits is { } value)
            balance = (int) value;

        _cartridgeLoader.UpdateCartridgeUiState(
            loader,
            new ColdBerriesUiState(balance, success, message, productId));
    }
}
