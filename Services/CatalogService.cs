using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SRVIndia.Models;

namespace SRVIndia.Services
{
    /// <summary>
    /// Read side of admin-managed content (banners, products) for the public website.
    /// Results are cached briefly; the admin panel calls <see cref="Invalidate"/> after every change
    /// so new content appears immediately. If the database is unavailable or the tables have not
    /// been created yet, empty lists are returned so the public site keeps working.
    /// </summary>
    public interface ICatalogService
    {
        Task<List<MainBanners>> GetBannersAsync();
        Task<List<CatalogProduct>> GetActiveProductsAsync();
        Task<CatalogProduct?> GetActiveProductAsync(int id);

        /// <summary>Stock status of built-in product pages, keyed by page action (case-insensitive). Missing = in stock.</summary>
        Task<IReadOnlyDictionary<string, string>> GetBuiltInStockAsync();

        /// <summary>Stock status of one built-in product page (<see cref="StockStatuses.InStock"/> if never set).</summary>
        Task<string> GetBuiltInStockAsync(string pageKey);

        void Invalidate();
    }

    public class CatalogService : ICatalogService
    {
        private const string BannersKey = "catalog:banners";
        private const string ProductsKey = "catalog:products";
        private const string StockKey = "catalog:stock";
        private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(5);

        private readonly ApplicationDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CatalogService> _logger;

        public CatalogService(ApplicationDbContext db, IMemoryCache cache, ILogger<CatalogService> logger)
        {
            _db = db;
            _cache = cache;
            _logger = logger;
        }

        public async Task<List<MainBanners>> GetBannersAsync()
        {
            if (_cache.TryGetValue(BannersKey, out List<MainBanners>? cached) && cached != null) return cached;
            try
            {
                var list = await _db.MainBanners.AsNoTracking()
                    .Where(b => b.BannerImage != null && b.BannerImage != "")
                    .OrderByDescending(b => b.Id)
                    .ToListAsync();
                _cache.Set(BannersKey, list, CacheFor);
                return list;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load banners for the website.");
                return new List<MainBanners>();
            }
        }

        public async Task<List<CatalogProduct>> GetActiveProductsAsync()
        {
            if (_cache.TryGetValue(ProductsKey, out List<CatalogProduct>? cached) && cached != null) return cached;
            try
            {
                var list = await _db.CatalogProducts.AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();
                _cache.Set(ProductsKey, list, CacheFor);
                return list;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load products for the website. Has Data/SQL/AddCatalogProducts.sql been run?");
                return new List<CatalogProduct>();
            }
        }

        public async Task<CatalogProduct?> GetActiveProductAsync(int id)
        {
            try
            {
                return await _db.CatalogProducts.AsNoTracking()
                    .Include(p => p.Features.OrderBy(f => f.SortOrder))
                    .Include(p => p.Images.OrderBy(i => i.SortOrder))
                    .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load product {Id}.", id);
                return null;
            }
        }

        public async Task<IReadOnlyDictionary<string, string>> GetBuiltInStockAsync()
        {
            if (_cache.TryGetValue(StockKey, out IReadOnlyDictionary<string, string>? cached) && cached != null) return cached;
            try
            {
                var rows = await _db.ProductAvailabilities.AsNoTracking().ToListAsync();
                IReadOnlyDictionary<string, string> map = rows
                    .GroupBy(r => r.PageKey, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => StockStatuses.Normalize(g.First().StockStatus), StringComparer.OrdinalIgnoreCase);
                _cache.Set(StockKey, map, CacheFor);
                return map;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load stock status. Has Data/SQL/AddStockStatus.sql been run?");
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        public async Task<string> GetBuiltInStockAsync(string pageKey) =>
            (await GetBuiltInStockAsync()).TryGetValue(pageKey, out var status) ? status : StockStatuses.InStock;

        public void Invalidate()
        {
            _cache.Remove(BannersKey);
            _cache.Remove(ProductsKey);
            _cache.Remove(StockKey);
        }
    }
}
