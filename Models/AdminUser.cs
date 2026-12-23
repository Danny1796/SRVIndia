using System.ComponentModel.DataAnnotations;

namespace SRVIndia.Models
{
    public static class AdminRoles
    {
        /// <summary>Full access to every admin page, including user management.</summary>
        public const string SuperAdmin = "SuperAdmin";

        /// <summary>Access only to the pages explicitly granted in <see cref="UserPermission"/>.</summary>
        public const string Admin = "Admin";

        public static readonly string[] All = { SuperAdmin, Admin };
    }

    public class AdminUser
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [StringLength(150)]
        public string? Email { get; set; }

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Role { get; set; } = AdminRoles.Admin;

        public bool IsActive { get; set; } = true;

        public int FailedLoginCount { get; set; }
        public DateTime? LockoutEndUtc { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastLoginAt { get; set; }

        public ICollection<UserPermission> Permissions { get; set; } = new List<UserPermission>();

        public bool IsSuperAdmin => Role == AdminRoles.SuperAdmin;
    }
}
