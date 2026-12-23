using System.ComponentModel.DataAnnotations;

namespace SRVIndia.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class AdminUserFormViewModel
    {
        public int? Id { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(50, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Only letters, numbers, dot, dash and underscore are allowed.")]
        public string Username { get; set; } = string.Empty;

        [EmailAddress, StringLength(150)]
        public string? Email { get; set; }

        /// <summary>Required when creating; optional when editing (blank = keep current password).</summary>
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string? Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string? ConfirmPassword { get; set; }

        [Required]
        public string Role { get; set; } = AdminRoles.Admin;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        /// <summary>Page key → <see cref="AccessLevels"/> value (None, Read or Edit) chosen in the form.</summary>
        public Dictionary<string, string> PageLevels { get; set; } = new();

        public string LevelFor(string pageKey) =>
            PageLevels.TryGetValue(pageKey, out var level) && AccessLevels.IsStored(level) ? level : AccessLevels.None;

        public bool IsEdit => Id.HasValue;
    }
}
