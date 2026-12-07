using System.ComponentModel.DataAnnotations;

namespace ConfigMaster.Web.ViewModels;

public sealed class FeatureFlagEditViewModel
{
    public Guid Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a flag key.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "Key must be between 2 and 64 characters.")]
    [RegularExpression(
        "^[a-z][a-z0-9_.-]*$",
        ErrorMessage = "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.")]
    [Display(Name = "Key")]
    public string Key { get; set; } = string.Empty;

    [Display(Name = "Enabled")]
    public bool Enabled { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;
}
