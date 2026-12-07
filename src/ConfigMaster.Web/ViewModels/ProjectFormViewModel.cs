using System.ComponentModel.DataAnnotations;

namespace ConfigMaster.Web.ViewModels;

public sealed class ProjectFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Enter a project name.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 100 characters.")]
    [Display(Name = "Project name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;
}
