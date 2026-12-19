using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class NTTimesUiMessageEvent : CartridgeMessageEvent
{
    public readonly NTTimesUiAction Action;
    public readonly string ArticleId;
    public readonly string Title;
    public readonly string Subtitle;
    public readonly string Body;
    public readonly string Section;
    public readonly string ImageId;
    public readonly string ApplicationId;
    public readonly string ApplicantName;
    public readonly string ApplicantPosition;
    public readonly string ApplicantDepartment;
    public readonly string ApplicantExperience;
    public readonly string ApplicantReason;
    public readonly string ApplicantSample;
    public readonly bool Approve;

    public NTTimesUiMessageEvent(
        NTTimesUiAction action,
        string articleId = "",
        string title = "",
        string subtitle = "",
        string body = "",
        string section = "station",
        string imageId = "",
        string applicationId = "",
        string applicantName = "",
        string applicantPosition = "",
        string applicantDepartment = "",
        string applicantExperience = "",
        string applicantReason = "",
        string applicantSample = "",
        bool approve = false)
    {
        Action = action;
        ArticleId = articleId;
        Title = title;
        Subtitle = subtitle;
        Body = body;
        Section = section;
        ImageId = imageId;
        ApplicationId = applicationId;
        ApplicantName = applicantName;
        ApplicantPosition = applicantPosition;
        ApplicantDepartment = applicantDepartment;
        ApplicantExperience = applicantExperience;
        ApplicantReason = applicantReason;
        ApplicantSample = applicantSample;
        Approve = approve;
    }
}

[Serializable, NetSerializable]
public enum NTTimesUiAction
{
    Hello,
    SaveArticle,
    DeleteArticle,
    SubmitApplication,
    ReviewApplication,
}

[Serializable, NetSerializable]
public sealed class NTTimesUiState : BoundUserInterfaceState
{
    public List<NTTimesArticleInfo> Articles;
    public List<NTTimesApplicationInfo> Applications;
    public bool IsEditor;
    public bool IsAdmin;
    public string ViewerName;
    public string? Notice;
    public bool Success;

    public NTTimesUiState(
        List<NTTimesArticleInfo> articles,
        List<NTTimesApplicationInfo> applications,
        bool isEditor,
        bool isAdmin,
        string viewerName,
        string? notice = null,
        bool success = false)
    {
        Articles = articles;
        Applications = applications;
        IsEditor = isEditor;
        IsAdmin = isAdmin;
        ViewerName = viewerName;
        Notice = notice;
        Success = success;
    }
}

[Serializable, NetSerializable]
public sealed class NTTimesArticleInfo
{
    public string Id;
    public string Title;
    public string Subtitle;
    public string Body;
    public string Section;
    public string ImageId;
    public string AuthorName;
    public long Created;
    public bool CanDelete;

    public NTTimesArticleInfo(
        string id,
        string title,
        string subtitle,
        string body,
        string section,
        string imageId,
        string authorName,
        long created,
        bool canDelete)
    {
        Id = id;
        Title = title;
        Subtitle = subtitle;
        Body = body;
        Section = section;
        ImageId = imageId;
        AuthorName = authorName;
        Created = created;
        CanDelete = canDelete;
    }
}

[Serializable, NetSerializable]
public sealed class NTTimesApplicationInfo
{
    public string Id;
    public string CKey;
    public string Name;
    public string Position;
    public string Department;
    public string Experience;
    public string Reason;
    public string Sample;
    public string Status;
    public long Created;

    public NTTimesApplicationInfo(
        string id,
        string ckey,
        string name,
        string position,
        string department,
        string experience,
        string reason,
        string sample,
        string status,
        long created)
    {
        Id = id;
        CKey = ckey;
        Name = name;
        Position = position;
        Department = department;
        Experience = experience;
        Reason = reason;
        Sample = sample;
        Status = status;
        Created = created;
    }
}
