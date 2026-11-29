namespace BIRa.Models;

/// <summary>User's notification preferences.</summary>
public class NotificationPrefs
{
    public int DaysBeforeDue { get; set; } = 7;
    public bool EmailEnabled { get; set; }
}
