namespace BIRa.Services;

/// <summary>
/// Exports a set of deadlines as an RFC 5545 iCalendar (.ics) string.
/// Each deadline becomes a VEVENT with a 7-day reminder alarm.
/// </summary>
public static class IcsExporter
{
    public static string ToIcs(IEnumerable<BIRa.Models.Deadline> deadlines, string businessName)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("BEGIN:VCALENDAR");
        sb.AppendLine("VERSION:2.0");
        sb.AppendLine("PRODID:-//BIRa//PH Tax Calendar//EN");
        sb.AppendLine("CALSCALE:GREGORIAN");
        sb.AppendLine("METHOD:PUBLISH");
        sb.AppendLine(Fold($"X-WR-CALNAME:BIRa – {Escape(businessName)}"));
        sb.AppendLine("X-WR-TIMEZONE:Asia/Manila");

        foreach (var d in deadlines)
        {
            var uid = $"bira-{d.BusinessId}-{d.Id}@bira.app";
            var dateStr = d.DueDate.ToString("yyyyMMdd");
            var endDateStr = d.DueDate.AddDays(1).ToString("yyyyMMdd");
            var summary = Fold($"SUMMARY:{Escape(d.FormCode)} – {Escape(d.Title)} ({Escape(businessName)})");
            var note = d.AdjustmentNote is not null ? $"\\n({Escape(d.AdjustmentNote)})" : "";
            var customNote = !string.IsNullOrWhiteSpace(d.CustomNote) ? $"\\nNote: {Escape(d.CustomNote)}" : "";
            var reqs = d.Requirements.Count > 0
                ? $"\\n\\nWhat you'll need:\\n{string.Join("\\n", d.Requirements.Select(Escape))}"
                : "";
            var desc = Fold($"DESCRIPTION:{Escape(d.Title)} – {Escape(d.Period)}{note}{customNote}{reqs}");

            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:{uid}");
            sb.AppendLine($"DTSTART;VALUE=DATE:{dateStr}");
            sb.AppendLine($"DTEND;VALUE=DATE:{endDateStr}");
            sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}");
            sb.AppendLine(summary);
            sb.AppendLine(desc);
            sb.AppendLine("BEGIN:VALARM");
            sb.AppendLine("TRIGGER:-P7D");
            sb.AppendLine("ACTION:DISPLAY");
            sb.AppendLine(Fold($"DESCRIPTION:Filing due in 7 days: {Escape(d.FormCode)} {Escape(d.Period)}"));
            sb.AppendLine("END:VALARM");
            sb.AppendLine("END:VEVENT");
        }

        sb.AppendLine("END:VCALENDAR");
        return sb.ToString();
    }

    private static string Escape(string s) =>
        s.Replace("\\", "\\\\").Replace(",", "\\,").Replace(";", "\\;").Replace("\r\n", "\\n").Replace("\n", "\\n");

    // iCal lines must not exceed 75 octets; fold at 72 chars.
    private static string Fold(string line)
    {
        if (line.Length <= 75) return line;
        var sb = new System.Text.StringBuilder();
        int i = 0;
        const int max = 72;
        while (i < line.Length)
        {
            if (i > 0) sb.Append("\r\n ");
            sb.Append(line.AsSpan(i, Math.Min(max, line.Length - i)));
            i += max;
        }
        return sb.ToString();
    }
}
