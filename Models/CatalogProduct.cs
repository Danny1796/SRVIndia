using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SRVIndia.Models
{
    /// <summary>A product created from the admin panel and shown on the public website.</summary>
    public class CatalogProduct
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Subtitle { get; set; }

        /// <summary>One of <see cref="ProductCategories.All"/>; decides where it appears in the Products menu.</summary>
        [Required, MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        /// <summary>Only active products are shown on the website (Draft = hidden).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Shown in the home page "Star products" section.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>One of <see cref="StockStatuses"/>: shown on the product page.</summary>
        [Required, MaxLength(20)]
        public string StockStatus { get; set; } = StockStatuses.InStock;

        [MaxLength(1000)]
        public string? ShortDescription { get; set; }

        [MaxLength(200)]
        public string? SectionTitle { get; set; }

        public string? LongDescription { get; set; }

        [Required, MaxLength(300)]
        public string MainImage { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        [MaxLength(100)]
        public string? CreatedBy { get; set; }

        public List<CatalogProductFeature> Features { get; set; } = new();
        public List<CatalogProductImage> Images { get; set; } = new();
    }

    public class CatalogProductFeature
    {
        public int Id { get; set; }
        public int CatalogProductId { get; set; }
        public CatalogProduct? Product { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public int SortOrder { get; set; }
    }

    public class CatalogProductImage
    {
        public int Id { get; set; }
        public int CatalogProductId { get; set; }
        public CatalogProduct? Product { get; set; }

        [Required, MaxLength(300)]
        public string ImagePath { get; set; } = string.Empty;

        public int SortOrder { get; set; }
    }

    /// <summary>Categories match the groups of the website's Products menu.</summary>
    public static class ProductCategories
    {
        public static readonly IReadOnlyList<string> All = new[]
        {
            "Screen Protector", "Hydrogel Film", "Cutting Machine", "Back Skin",
            "Camera Lens", "Nano Film", "Anti-Slip Pad", "Mobile Accessories"
        };
    }

    /// <summary>Admin add/edit form for <see cref="CatalogProduct"/>.</summary>
    public class ProductFormModel
    {
        public const int FeatureSlots = 4;

        public int? Id { get; set; }

        [Required(ErrorMessage = "Product name is required."), MaxLength(150)]
        [Display(Name = "Product name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Subtitle { get; set; }

        [Required(ErrorMessage = "Please choose a category."), MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        [Display(Name = "Star product")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Stock")]
        public string StockStatus { get; set; } = StockStatuses.InStock;

        [MaxLength(1000)]
        [Display(Name = "Short description")]
        public string? ShortDescription { get; set; }

        [MaxLength(200)]
        [Display(Name = "Section title")]
        public string? SectionTitle { get; set; }

        [Display(Name = "Description")]
        public string? LongDescription { get; set; }

        public List<string?> FeatureTitles { get; set; } = new();
        public List<string?> FeatureDescriptions { get; set; } = new();

        public IFormFile? MainImageFile { get; set; }
        public List<IFormFile>? GalleryFiles { get; set; }

        /// <summary>Existing image (edit mode).</summary>
        public string? ExistingMainImage { get; set; }
        public List<CatalogProductImage> ExistingImages { get; set; } = new();
        public List<int> RemoveImageIds { get; set; } = new();

        public void PadFeatures()
        {
            while (FeatureTitles.Count < FeatureSlots) FeatureTitles.Add(null);
            while (FeatureDescriptions.Count < FeatureSlots) FeatureDescriptions.Add(null);
        }
    }

    public class HomeIndexViewModel
    {
        public List<MainBanners> Banners { get; set; } = new();
        public List<CatalogProduct> Products { get; set; } = new();

        /// <summary>Stock status of built-in product pages, by page action.</summary>
        public IReadOnlyDictionary<string, string> BuiltInStock { get; set; } = new Dictionary<string, string>();
    }
}
