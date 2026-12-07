using System.ComponentModel.DataAnnotations;

namespace ConfigMaster.Web.ViewModels;

public sealed class ConfigEntryEditViewModel
{
    public Guid Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a configuration key.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "Key must be between 2 and 64 characters.")]
    [RegularExpression(
        "^[a-z][a-z0-9_.-]*$",
        ErrorMessage = "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.")]
    [Display(Name = "Key")]
    public string Key { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a configuration value.")]
    [StringLength(4096, MinimumLength = 1, ErrorMessage = "Value must be between 1 and 4096 characters.")]
    [Display(Name = "Value")]
    public string Value { get; set; } = string.Empty;

    public int MaxValueLength { get; set; }
}
