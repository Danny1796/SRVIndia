using System.ComponentModel.DataAnnotations;

namespace SRVIndia.Models
{
    /// <summary>Availability shown on product pages, set from Admin &gt; Stock &amp; availability.</summary>
    public static class StockStatuses
    {
        public const string InStock = "InStock";
        public const string LowStock = "LowStock";
        public const string OutOfStock = "OutOfStock";

        public static readonly IReadOnlyList<string> All = new[] { InStock, LowStock, OutOfStock };

        public static bool IsValid(string? status) => status != null && All.Contains(status);

        public static string Normalize(string? status) => IsValid(status) ? status! : InStock;

        /// <summary>Text shown on the website.</summary>
        public static string Label(string? status) => Normalize(status) switch
        {
            LowStock => "Limited stock",
            OutOfStock => "Out of stock",
            _ => "Available"
        };

        /// <summary>CSS modifier: in / low / out.</summary>
        public static string Css(string? status) => Normalize(status) switch
        {
            LowStock => "low",
            OutOfStock => "out",
            _ => "in"
        };

        public static string Icon(string? status) => Normalize(status) switch
        {
            LowStock => "fa-hourglass-half",
            OutOfStock => "fa-circle-xmark",
            _ => "fa-circle-check"
        };

        /// <summary>schema.org availability value for search engines.</summary>
        public static string SchemaUrl(string? status) => Normalize(status) switch
        {
            LowStock => "https://schema.org/LimitedAvailability",
            OutOfStock => "https://schema.org/OutOfStock",
            _ => "https://schema.org/InStock"
        };
    }

    /// <summary>Stock status of a built-in product page (the pages that are not in <see cref="CatalogProduct"/>).</summary>
    public class ProductAvailability
    {
        public int Id { get; set; }

        /// <summary>The page's action name in HomeController, e.g. "UltraGuard". Compared case-insensitively.</summary>
        [Required, StringLength(50)]
        public string PageKey { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string StockStatus { get; set; } = StockStatuses.InStock;

        public DateTime UpdatedAt { get; set; }

        [StringLength(100)]
        public string? UpdatedBy { get; set; }
    }

    /// <summary>One row on Admin &gt; Stock &amp; availability.</summary>
    /// <param name="Key">"page:{Action}" for built-in pages, "product:{Id}" for admin products.</param>
    public sealed record StockRow(string Key, string Name, string Category, string? Image, bool IsBuiltIn, bool IsLive,
        string Status, DateTime? UpdatedAt, string? UpdatedBy, string ViewUrlAction, int? ViewUrlId);

    public sealed record MenuGroup(string Title, string Icon, bool Soon, IReadOnlyList<(string Name, string Action)> Items);

    public sealed record BuiltInProduct(string Name, string Action, string Category);

    /// <summary>
    /// The product pages that are built into the website (one view each). Single source of truth for the
    /// Products menu and for the admin Stock page.
    /// </summary>
    public static class BuiltInProducts
    {
        public static readonly IReadOnlyList<MenuGroup> MenuGroups = new MenuGroup[]
        {
            new("Screen Protector", "fa-shield-halved", false, new[] {
                ("Ultra Guard", "UltraGuard"), ("I-Protect Glass (HD)", "IProtect"), ("Privacy Guard", "PrivacyGuard"),
                ("UV Screen Glass", "UV"), ("Magic Guard (HD)", "MagicGuard"), ("Air Guard (HD)", "AirGuard"), ("Border Less Glass", "Product") }),
            new("Hydrogel Film", "fa-layer-group", false, new[] {
                ("Hydrogel Film (HD Clear)", "HHDClear"), ("Hydrogel Film (Privacy)", "HDPrivacy"), ("Hydrogel Film (HD Matte)", "HMatt"),
                ("Hydrogel Film (Matte Privacy)", "MattPrivacy"), ("Hydrogel Film (Auto Repair)", "HD_Clear") }),
            new("Cutting Machine", "fa-gears", false, new[] {
                ("SRV Smart Kinetic", "Kinetic"), ("SRV Kinetic", "Kinetic") }),
            new("Back Skin", "fa-mobile-screen", false, new[] {
                ("SRV Original Leather", "OriginalLether"), ("SRV Graphix Leather", "Graphix") }),
            new("Camera Lens", "fa-camera", false, new[] {
                ("Camera Lens IPH", "IpcaMeraLense"), ("Camera Lens Sam", "Cameralens") }),
            new("Nano Film", "fa-film", false, new[] {
                ("Nano Guard Film (HD Clear)", "NanoMatt"), ("Nano Guard Film (HD Matte)", "NanoMatt") }),
            new("Anti-Slip Pad", "fa-hand", false, new[] {
                ("Professional Anti-Slip Pad", "Antislippad") }),
            new("Upcoming", "fa-rocket", true, new[] {
                ("Magic Guard (Privacy)", "Coming_soon1"), ("Matte Guard", "Coming_soon1"), ("Matte Privacy", "Coming_soon1"),
                ("UV Screen Glass Privacy", "Coming_soon1"), ("360 Privacy", "Coming_soon1"), ("300 CC BorderLess", "Coming_soon1"),
                ("300 CC BorderLess Privacy", "Coming_soon1"), ("Air Guard (Privacy)", "Coming_soon1") })
        };

        /// <summary>Names used on the Stock page where one page appears twice in the menu.</summary>
        private static readonly Dictionary<string, string> PageNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Kinetic"] = "SRV Kinetic Cutting Machine",
            ["NanoMatt"] = "Nano Guard Film"
        };

        /// <summary>One entry per real product page (upcoming placeholders excluded), plus pages not in the menu.</summary>
        public static readonly IReadOnlyList<BuiltInProduct> Pages = MenuGroups
            .Where(g => !g.Soon)
            .SelectMany(g => g.Items.Select(i => new BuiltInProduct(PageNames.GetValueOrDefault(i.Action, i.Name), i.Action, g.Title)))
            .Append(new BuiltInProduct("Hydrogel Film (Clear)", "Hydrogelfilmclear", "Hydrogel Film"))
            .DistinctBy(p => p.Action, StringComparer.OrdinalIgnoreCase)
            .ToList();

        public static bool IsPage(string? action) =>
            action != null && Pages.Any(p => p.Action.Equals(action, StringComparison.OrdinalIgnoreCase));
    }
}
