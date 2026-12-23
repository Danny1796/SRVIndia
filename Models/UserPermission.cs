using System.ComponentModel.DataAnnotations;

namespace SRVIndia.Models
{
    /// <summary>How much a user may do on a granted admin page.</summary>
    public static class AccessLevels
    {
        /// <summary>No row is stored for this level; used only by the user form.</summary>
        public const string None = "None";

        /// <summary>Can open and view the page, but cannot add, edit, hide or delete anything.</summary>
        public const string Read = "Read";

        /// <summary>Can view, add, edit, hide and delete.</summary>
        public const string Edit = "Edit";

        public static bool IsStored(string? level) => level == Read || level == Edit;
    }

    /// <summary>One row per admin page a (non-SuperAdmin) user is allowed to open.</summary>
    public class UserPermission
    {
        public int Id { get; set; }

        public int AdminUserId { get; set; }
        public AdminUser? AdminUser { get; set; }

        /// <summary>Key from <see cref="SRVIndia.Security.AdminPages"/>.</summary>
        [Required, StringLength(50)]
        public string PageKey { get; set; } = string.Empty;

        /// <summary><see cref="AccessLevels.Read"/> or <see cref="AccessLevels.Edit"/>.</summary>
        [Required, StringLength(10)]
        public string AccessLevel { get; set; } = AccessLevels.Edit;

        public bool CanEdit => AccessLevel == AccessLevels.Edit;
    }
}
