using System.IO;
using System.Text;
using SedentaryBreakTracker.App.Models;

namespace SedentaryBreakTracker.App.Services;

public interface IMarkdownReportService
{
    string GenerateDailyReport(WorkSession session, AppSettings settings);
    DailySummary BuildSummary(WorkSession session, AppSettings settings);
}

public class MarkdownReportService : IMarkdownReportService
{
    public string GenerateDailyReport(WorkSession session, AppSettings settings)
    {
        Directory.CreateDirectory(settings.ExportFolder);
        var date = session.Date.ToString("yyyy-MM-dd");
        var filePath = Path.Combine(settings.ExportFolder, $"{date}_move_snack.md");
        var summary = BuildSummary(session, settings);
        var content = BuildMarkdown(session, summary, settings);
        File.WriteAllText(filePath, content, Encoding.UTF8);
        return filePath;
    }

    public DailySummary BuildSummary(WorkSession session, AppSettings settings)
    {
        var workBlocks = session.Blocks.Where(x => x.Type == BlockType.Work).ToList();
        var ellipticalBlocks = session.Blocks.Where(x => x.Type == BlockType.Elliptical).ToList();
        var completedWorkMinutes = (int)Math.Round(workBlocks.Where(x => x.ConfirmedByUser).Sum(x => x.ActualDuration.TotalMinutes));
        var completedEllipticalMinutes = (int)Math.Round(ellipticalBlocks.Where(x => x.ConfirmedByUser).Sum(x => x.ActualDuration.TotalMinutes));
        var totalPlannedMinutes = (settings.WorkMinutes * settings.Cycles) + (settings.EllipticalMinutes * settings.Cycles);
        var totalCompletedMinutes = completedWorkMinutes + completedEllipticalMinutes;

        return new DailySummary
        {
            PlannedWorkMinutes = settings.WorkMinutes * settings.Cycles,
            CompletedWorkMinutes = completedWorkMinutes,
            PlannedEllipticalMinutes = settings.EllipticalMinutes * settings.Cycles,
            CompletedEllipticalMinutes = completedEllipticalMinutes,
            EstimatedCaloriesBurned = (int)Math.Round(completedEllipticalMinutes * 8.0),
            CompletedCycles = Enumerable.Range(1, settings.Cycles)
                .Count(cycle => session.Blocks.Count(x => x.CycleNumber == cycle && x.ConfirmedByUser) == 2),
            CompliancePercentage = totalPlannedMinutes == 0 ? 0 : (double)totalCompletedMinutes / totalPlannedMinutes * 100
        };
    }

    private string BuildMarkdown(WorkSession session, DailySummary summary, AppSettings settings)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Registro diario - Move Snack");
        builder.AppendLine();
        builder.AppendLine("## Fecha");
        builder.AppendLine();
        builder.AppendLine(session.Date.ToString("yyyy-MM-dd"));
        builder.AppendLine();
        builder.AppendLine("## Jornada");
        builder.AppendLine();
        builder.AppendLine($"- Bloques de trabajo: {settings.Cycles}");
        builder.AppendLine($"- Minutos por trabajo: {settings.WorkMinutes}");
        builder.AppendLine($"- Minutos por eliptica: {settings.EllipticalMinutes}");
        builder.AppendLine($"- Inicio: {FormatDateTime(session.StartedAt)}");
        builder.AppendLine($"- Finalizacion: {FormatDateTime(session.FinishedAt)}");
        builder.AppendLine($"- Duracion total: {FormatDuration((session.FinishedAt ?? DateTime.Now) - (session.StartedAt ?? DateTime.Now))}");
        builder.AppendLine();
        builder.AppendLine("## Resumen");
        builder.AppendLine();
        builder.AppendLine("| Metrica | Resultado |");
        builder.AppendLine("|---|---:|");
        builder.AppendLine($"| Ciclos planificados | {settings.Cycles} |");
        builder.AppendLine($"| Ciclos completados | {summary.CompletedCycles} |");
        builder.AppendLine($"| Minutos de trabajo planificados | {summary.PlannedWorkMinutes} |");
        builder.AppendLine($"| Minutos de trabajo completados | {summary.CompletedWorkMinutes} |");
        builder.AppendLine($"| Minutos de eliptica planificados | {summary.PlannedEllipticalMinutes} |");
        builder.AppendLine($"| Minutos de eliptica completados | {summary.CompletedEllipticalMinutes} |");
        builder.AppendLine($"| Calorias aproximadas quemadas | {summary.EstimatedCaloriesBurned} kcal |");
        builder.AppendLine($"| Cumplimiento total | {summary.CompliancePercentage:F1}% |");
        builder.AppendLine();
        builder.AppendLine("## Detalle por ciclo");
        builder.AppendLine();
        builder.AppendLine("| Ciclo | Trabajo | Eliptica | Inicio ciclo | Fin ciclo | Inicio trabajo | Fin trabajo | Inicio eliptica | Fin eliptica | Estado |");
        builder.AppendLine("|---:|---|---|---|---|---|---|---|---|---|");

        for (var cycle = 1; cycle <= settings.Cycles; cycle++)
        {
            var work = session.Blocks.FirstOrDefault(x => x.CycleNumber == cycle && x.Type == BlockType.Work);
            var elliptical = session.Blocks.FirstOrDefault(x => x.CycleNumber == cycle && x.Type == BlockType.Elliptical);
            var state = work?.ConfirmedByUser == true && elliptical?.ConfirmedByUser == true
                ? "Completado"
                : elliptical?.Status == BlockStatus.Active || work?.Status == BlockStatus.Active
                    ? "En progreso"
                    : "Pendiente";

            builder.AppendLine(
                $"| {cycle} | {FormatBlock(work)} | {FormatBlock(elliptical)} | {FormatTime(work?.StartedAt)} | {FormatTime(elliptical?.FinishedAt ?? work?.FinishedAt)} | {FormatTime(work?.StartedAt)} | {FormatTime(work?.FinishedAt)} | {FormatTime(elliptical?.StartedAt)} | {FormatTime(elliptical?.FinishedAt)} | {state} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Observaciones del dia");
        builder.AppendLine();
        builder.AppendLine("- Energia percibida:");
        builder.AppendLine("- Dolor de espalda/cuello:");
        builder.AppendLine("- Nivel de concentracion:");
        builder.AppendLine($"- Comentarios: {session.DailyNotes}");
        builder.AppendLine();
        builder.AppendLine("## Mensaje final");
        builder.AppendLine();
        builder.AppendLine("Buen trabajo. Cada pausa activa cuenta para reducir el sedentarismo y mejorar tu salud metabolica.");

        return builder.ToString();
    }

    private static string FormatBlock(SessionBlock? block)
    {
        if (block is null)
        {
            return "-";
        }

        return block.ConfirmedByUser
            ? $"[x] {(int)Math.Round(block.ActualDuration.TotalMinutes)} min"
            : block.Status == BlockStatus.AwaitingConfirmation
                ? $"[~] {(int)Math.Round(block.ActualDuration.TotalMinutes)} min"
                : "[ ]";
    }

    private static string FormatDateTime(DateTime? value) => value?.ToString("HH:mm") ?? "-";
    private static string FormatTime(DateTime? value) => value?.ToString("HH:mm") ?? "-";
    private static string FormatDuration(TimeSpan span) => $"{(int)span.TotalHours}h {span.Minutes:D2}m";
}
