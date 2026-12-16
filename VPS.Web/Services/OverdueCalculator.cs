using VPS.Web.Models;

namespace VPS.Web.Services;

/// <summary>
/// Расчёт просрочки. Просрочка нигде не хранится, а вычисляется от сегодняшней даты:
/// этап просрочен, если он не завершён и плановая дата раньше сегодняшней;
/// проект просрочен, если он не завершён и у него есть просроченный этап.
/// </summary>
public static class OverdueCalculator
{
    public static bool IsStageOverdue(string stageStatus, DateOnly plannedDate, DateOnly today) =>
        stageStatus != StageStatuses.Completed && plannedDate < today;

    public static bool IsOverdue(this ProjectStage stage, DateOnly today) =>
        IsStageOverdue(stage.Status, stage.PlannedDate, today);

    public static int DaysOverdue(this ProjectStage stage, DateOnly today) =>
        stage.IsOverdue(today) ? today.DayNumber - stage.PlannedDate.DayNumber : 0;

    public static bool IsOverdue(this Project project, DateOnly today) =>
        project.Status != ProjectStatuses.Completed
        && project.Stages.Any(s => s.IsOverdue(today));

    /// <summary>Плановый срок проекта: плановая дата последнего этапа.</summary>
    public static DateOnly? Deadline(this Project project) =>
        project.Stages.Count == 0 ? null : project.Stages.Max(s => s.PlannedDate);

    /// <summary>Максимальная просрочка среди этапов проекта (в днях).</summary>
    public static int MaxDaysOverdue(this Project project, DateOnly today) =>
        project.Status == ProjectStatuses.Completed || project.Stages.Count == 0
            ? 0
            : project.Stages.Max(s => s.DaysOverdue(today));
}