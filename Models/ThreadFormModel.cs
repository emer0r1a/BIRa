using System.ComponentModel.DataAnnotations;

namespace BIRa.Models;

/// Fields on the "ask about your situation" form.
public class ThreadFormModel : IValidatableObject
{
    public const int MaxTags = 3;

    [Required(ErrorMessage = "Give your question a short title.")]
    [StringLength(120, MinimumLength = 10, ErrorMessage = "Use 10 to 120 characters so people can find it.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Describe your situation.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Add a bit more detail (at least 20 characters).")]
    public string Body { get; set; } = "";

    public List<string> Tags { get; set; } = new();

    /// Share the business's regime and tax type with the question.
    public bool IncludeContext { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags.Count == 0)
        {
            yield return new ValidationResult("Pick at least one scenario tag.", new[] { nameof(Tags) });
        }
    }
}
