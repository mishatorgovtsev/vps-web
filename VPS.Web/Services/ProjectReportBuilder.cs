using ClosedXML.Excel;
using VPS.Web.Models;

namespace VPS.Web.Services;

/// <summary>
/// Формирует Excel-отчёт по проектам. Проекты должны быть загружены вместе с
/// Request.WorkType, Foreman и Stages.
/// </summary>
public static class ProjectReportBuilder
{
    private const string DateFormat = "dd.MM.yyyy";

    private static readonly XLColor HeaderFill = XLColor.FromHtml("#E8A020");
    private static readonly XLColor HeaderText = XLColor.FromHtml("#1A1205");
    private static readonly XLColor OverdueFill = XLColor.FromHtml("#FBE3E3");

    private static readonly string[] ProjectHeaders =
    {
        "№ проекта", "№ заявки", "Заказчик", "Тип заявителя", "Телефон", "Адрес объекта",
        "Вид работ", "Прораб", "Принят в работу", "Плановый срок", "Статус",
        "Этапов завершено", "Просрочен", "Просрочка, дн."
    };

    private static readonly string[] StageHeaders =
    {
        "№ проекта", "Заказчик", "Вид работ", "Прораб", "№ этапа", "Этап",
        "Длительность, дн.", "План", "Факт", "Статус", "Просрочка, дн."
    };

    public static byte[] Build(IReadOnlyList<Project> projects, DateTime generatedAt, string filterText)
    {
        var today = DateOnly.FromDateTime(generatedAt);

        using var workbook = new XLWorkbook();
        BuildSummary(workbook.Worksheets.Add("Сводка"), projects, generatedAt, today, filterText);
        BuildProjects(workbook.Worksheets.Add("Проекты"), projects, today);
        BuildStages(workbook.Worksheets.Add("Этапы"), projects, today);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void BuildSummary(
        IXLWorksheet ws, IReadOnlyList<Project> projects,
        DateTime generatedAt, DateOnly today, string filterText)
    {
        ws.Cell(1, 1).Value = "Отчёт по проектам подключения инженерных сетей";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        ws.Cell(2, 1).Value = "ООО «ВПС», г. Владимир";
        ws.Cell(3, 1).Value = $"Сформирован: {generatedAt:dd.MM.yyyy HH:mm}";
        ws.Cell(4, 1).Value = $"Фильтр: {filterText}";

        WriteHeader(ws, 6, new[] { "Показатель", "Значение" });

        var overdueProjects = projects.Count(p => p.IsOverdue(today));
        var overdueStages = projects
            .Where(p => p.Status != ProjectStatuses.Completed)
            .Sum(p => p.Stages.Count(s => s.IsOverdue(today)));

        var metrics = new (string Name, int Value)[]
        {
            ("Всего проектов", projects.Count),
            ($"Проектов в статусе «{ProjectStatuses.InProgress}»", projects.Count(p => p.Status == ProjectStatuses.InProgress)),
            ($"Проектов в статусе «{ProjectStatuses.OnHold}»", projects.Count(p => p.Status == ProjectStatuses.OnHold)),
            ($"Проектов в статусе «{ProjectStatuses.Completed}»", projects.Count(p => p.Status == ProjectStatuses.Completed)),
            ("Просроченных проектов", overdueProjects),
            ("Просроченных этапов", overdueStages)
        };

        var row = 7;
        foreach (var (name, value) in metrics)
        {
            ws.Cell(row, 1).Value = name;
            ws.Cell(row, 2).Value = value;
            row++;
        }

        row += 1;
        WriteHeader(ws, row, new[] { "Вид работ", "Проектов", "Из них просрочено" });
        row++;

        foreach (var group in projects.GroupBy(p => p.Request.WorkType.Name).OrderBy(g => g.Key))
        {
            ws.Cell(row, 1).Value = group.Key;
            ws.Cell(row, 2).Value = group.Count();
            ws.Cell(row, 3).Value = group.Count(p => p.IsOverdue(today));
            row++;
        }

        ws.Column(1).Width = 48;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 20;
    }

    private static void BuildProjects(IXLWorksheet ws, IReadOnlyList<Project> projects, DateOnly today)
    {
        WriteHeader(ws, 1, ProjectHeaders);

        var row = 2;
        foreach (var p in projects)
        {
            var request = p.Request;
            var done = p.Stages.Count(s => s.Status == StageStatuses.Completed);
            var overdue = p.IsOverdue(today);

            ws.Cell(row, 1).Value = p.ProjectId;
            ws.Cell(row, 2).Value = p.RequestId;
            ws.Cell(row, 3).Value = request.ApplicantName;
            ws.Cell(row, 4).Value = request.ApplicantType;
            ws.Cell(row, 5).Value = request.Phone;
            ws.Cell(row, 6).Value = request.ObjectAddress;
            ws.Cell(row, 7).Value = request.WorkType.Name;
            ws.Cell(row, 8).Value = p.Foreman?.FullName ?? "не назначен";
            SetDate(ws.Cell(row, 9), p.AcceptedAt);
            SetDate(ws.Cell(row, 10), p.Deadline());
            ws.Cell(row, 11).Value = p.Status;
            ws.Cell(row, 12).Value = $"{done} из {p.Stages.Count}";
            ws.Cell(row, 13).Value = overdue ? "Да" : "Нет";
            ws.Cell(row, 14).Value = p.MaxDaysOverdue(today);

            if (overdue)
                ws.Range(row, 1, row, ProjectHeaders.Length).Style.Fill.BackgroundColor = OverdueFill;

            row++;
        }

        Finish(ws, ProjectHeaders.Length, row - 1);
    }

    private static void BuildStages(IXLWorksheet ws, IReadOnlyList<Project> projects, DateOnly today)
    {
        WriteHeader(ws, 1, StageHeaders);

        var row = 2;
        foreach (var p in projects)
        {
            foreach (var stage in p.Stages.OrderBy(s => s.OrderNumber))
            {
                var overdue = stage.IsOverdue(today) && p.Status != ProjectStatuses.Completed;

                ws.Cell(row, 1).Value = p.ProjectId;
                ws.Cell(row, 2).Value = p.Request.ApplicantName;
                ws.Cell(row, 3).Value = p.Request.WorkType.Name;
                ws.Cell(row, 4).Value = p.Foreman?.FullName ?? "не назначен";
                ws.Cell(row, 5).Value = stage.OrderNumber;
                ws.Cell(row, 6).Value = stage.Name;
                ws.Cell(row, 7).Value = stage.DurationDays;
                SetDate(ws.Cell(row, 8), stage.PlannedDate);
                SetDate(ws.Cell(row, 9), stage.ActualDate);
                ws.Cell(row, 10).Value = stage.Status;
                ws.Cell(row, 11).Value = stage.DaysOverdue(today);

                if (overdue)
                    ws.Range(row, 1, row, StageHeaders.Length).Style.Fill.BackgroundColor = OverdueFill;

                row++;
            }
        }

        Finish(ws, StageHeaders.Length, row - 1);
    }

    private static void WriteHeader(IXLWorksheet ws, int row, string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(row, i + 1).Value = headers[i];

        var range = ws.Range(row, 1, row, headers.Length);
        range.Style.Font.Bold = true;
        range.Style.Font.FontColor = HeaderText;
        range.Style.Fill.BackgroundColor = HeaderFill;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
    }

    // Закрепление шапки, автофильтр и ширина колонок (не шире 45 символов)
    private static void Finish(IXLWorksheet ws, int columns, int lastRow)
    {
        ws.SheetView.FreezeRows(1);

        if (lastRow >= 2)
            ws.Range(1, 1, lastRow, columns).SetAutoFilter();

        ws.Columns(1, columns).AdjustToContents();
        foreach (var column in ws.ColumnsUsed())
        {
            if (column.Width > 45)
                column.Width = 45;
        }
    }

    private static void SetDate(IXLCell cell, DateTime value)
    {
        cell.Value = value;
        cell.Style.DateFormat.Format = DateFormat;
    }

    private static void SetDate(IXLCell cell, DateOnly? value)
    {
        if (!value.HasValue)
        {
            cell.Value = "—";
            return;
        }

        cell.Value = value.Value.ToDateTime(TimeOnly.MinValue);
        cell.Style.DateFormat.Format = DateFormat;
    }
}