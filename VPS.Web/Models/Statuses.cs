namespace VPS.Web.Models;

public static class UserRoles
{
    public const string Manager = "manager";
    public const string Foreman = "foreman";
}

public static class ApplicantTypes
{
    public const string Individual = "Физ.лицо";
    public const string Legal = "Юр.лицо";

    public static readonly string[] All = { Individual, Legal };
}

public static class RequestStatuses
{
    public const string New = "Новая";
    public const string Accepted = "Принята";
    public const string Rejected = "Отклонена";
}

public static class ProjectStatuses
{
    public const string InProgress = "В работе";
    public const string Completed = "Завершён";
    public const string OnHold = "Приостановлен";
}

public static class StageStatuses
{
    public const string NotStarted = "Не начат";
    public const string InProgress = "В работе";
    public const string Completed = "Завершён";
}

public static class EmploymentStatuses
{
    public const string Working = "Работает";
    public const string Dismissed = "Уволен";
}