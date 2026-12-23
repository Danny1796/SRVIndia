namespace SRVIndia.Security
{
    public record AdminPage(string Key, string Title, string Description, string Icon, string Controller, string Action);

    /// <summary>
    /// Registry of every admin page that can be granted to a user.
    /// To protect a new page: add an entry here and put [PageAccess(AdminPages.X)] on its action(s).
    /// </summary>
    public static class AdminPages
    {
        public const string Enquiries = "Enquiries";
        public const string Banners = "Banners";
        public const string Products = "Products";
        public const string Stock = "Stock";
        public const string Users = "Users";

        public static readonly IReadOnlyList<AdminPage> All = new List<AdminPage>
        {
            new(Enquiries, "Enquiries", "View enquiries submitted from the website", "fa-envelope-open-text", "Admin", "Index"),
            new(Banners, "Banners", "Upload home page banners", "fa-images", "Admin", "UploadBanners"),
            new(Products, "Products", "Add and manage website products", "fa-box", "Admin", "Products"),
            new(Stock, "Stock & availability", "Mark products available, limited or out of stock", "fa-warehouse", "Admin", "Stock"),
            new(Users, "Users & Rights", "Create admin users and assign page rights", "fa-users-cog", "AdminUsers", "Index"),
        };

        /// <summary>Pages that can be granted to a regular Admin. User management stays SuperAdmin-only.</summary>
        public static IEnumerable<AdminPage> Grantable => All.Where(p => p.Key != Users);

        public static bool IsValidGrantable(string key) => Grantable.Any(p => p.Key == key);
    }
}
