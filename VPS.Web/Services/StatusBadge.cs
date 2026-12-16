using VPS.Web.Models;

namespace VPS.Web.Services;

/// <summary>CSS-класс бейджа для статуса заявки, проекта или этапа.</summary>
public static class StatusBadge
{
    public static string Css(string status) => status switch
    {
        RequestStatuses.Accepted or StageStatuses.Completed => "badge badge--success",
        RequestStatuses.Rejected => "badge badge--error",
        RequestStatuses.New or StageStatuses.InProgress => "badge badge--accent",
        _ => "badge badge--muted"
    };
}