using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.CartridgeLoader;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared.Administration;
using Content.Shared.CartridgeLoader;
using Content.Shared.Database;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class NTTimesCartridgeSystem : EntitySystem
{
    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IAdminManager _admins = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private NTTimesManager _news = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NTTimesCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
    }

    private void OnUiMessage(EntityUid uid, NTTimesCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not NTTimesUiMessageEvent message)
            return;

        if (!_players.TryGetSessionByEntity(args.Actor, out var session))
            return;

        var loaderUid = GetEntity(args.LoaderUid);
        var isAdmin = _admins.HasAdminFlag(session, AdminFlags.Admin);
        string? notice = null;
        var success = false;

        switch (message.Action)
        {
            case NTTimesUiAction.Hello:
                break;

            case NTTimesUiAction.SaveArticle:
            {
                var ok = _news.TrySaveArticle(
                    session.Name,
                    MetaData(args.Actor).EntityName,
                    string.IsNullOrEmpty(message.ArticleId) ? null : message.ArticleId,
                    message.Title,
                    message.Subtitle,
                    message.Body,
                    message.Section,
                    message.ImageId,
                    out var error,
                    out var savedId);
                success = ok;
                notice = ok ? "nttimes-notice-saved" : error;
                if (ok)
                {
                    _adminLogger.Add(LogType.Action, LogImpact.Low,
                        $"{ToPrettyString(args.Actor)} saved NT Times article {savedId}");
                }
                break;
            }

            case NTTimesUiAction.DeleteArticle:
            {
                var ok = _news.TryDeleteArticle(message.ArticleId, isAdmin, out var error);
                success = ok;
                notice = ok ? "nttimes-notice-deleted" : error;
                if (ok)
                {
                    _adminLogger.Add(LogType.Action, LogImpact.Medium,
                        $"{ToPrettyString(args.Actor)} deleted NT Times article {message.ArticleId}");
                }
                break;
            }

            case NTTimesUiAction.SubmitApplication:
            {
                var ok = _news.TrySubmitApplication(
                    session.Name,
                    message.ApplicantName,
                    message.ApplicantPosition,
                    message.ApplicantDepartment,
                    message.ApplicantExperience,
                    message.ApplicantReason,
                    message.ApplicantSample,
                    out var error);
                success = ok;
                notice = ok ? "nttimes-notice-application-sent" : error;
                break;
            }

            case NTTimesUiAction.ReviewApplication:
            {
                if (!isAdmin)
                {
                    notice = "nttimes-error-not-admin";
                    break;
                }
                var ok = _news.TryReviewApplication(message.ApplicationId, message.Approve, out var error);
                success = ok;
                notice = ok
                    ? (message.Approve ? "nttimes-notice-approved" : "nttimes-notice-rejected")
                    : error;
                if (ok)
                {
                    _adminLogger.Add(LogType.Action, LogImpact.Medium,
                        $"{ToPrettyString(args.Actor)} {(message.Approve ? "approved" : "rejected")} NT Times editor application {message.ApplicationId}");
                }
                break;
            }
        }

        SendState(loaderUid, session, isAdmin, notice, success);
    }

    private void SendState(EntityUid loaderUid, ICommonSession session, bool isAdmin, string? notice = null, bool success = false)
    {
        var articles = _news.GetArticles()
            .OrderByDescending(a => a.Created)
            .Select(a => new NTTimesArticleInfo(
                a.Id,
                a.Title,
                a.Subtitle,
                a.Body,
                a.Section,
                a.ImageId,
                a.AuthorName,
                a.Created,
                isAdmin))
            .ToList();

        var applications = new List<NTTimesApplicationInfo>();
        if (isAdmin)
        {
            applications = _news.GetApplications()
                .OrderByDescending(a => a.Created)
                .Select(a => new NTTimesApplicationInfo(
                    a.Id,
                    a.CKey,
                    a.Name,
                    a.Position,
                    a.Department,
                    a.Experience,
                    a.Reason,
                    a.Sample,
                    a.Status,
                    a.Created))
                .ToList();
        }

        _cartridgeLoader.UpdateCartridgeUiState(
            loaderUid,
            new NTTimesUiState(
                articles,
                applications,
                _news.IsEditor(session.Name),
                isAdmin,
                session.Name,
                notice,
                success));
    }
}
