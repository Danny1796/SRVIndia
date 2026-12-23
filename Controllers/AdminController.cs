using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;
using SRVIndia.Security;
using SRVIndia.Services;

namespace SRVIndia.Controllers
{
    // Every action requires a signed-in admin; each page action adds its own right below.
    [PageAccess]
    public class AdminController : Controller
    {
        private const string ProductFolder = "products";
        private const string BannerFolder = "banners";

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IPermissionService _permissions;
        private readonly ICatalogService _catalog;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ApplicationDbContext context, IWebHostEnvironment environment, IPermissionService permissions,
            ICatalogService catalog, ILogger<AdminController> logger)
        {
            _context = context;
            _environment = environment;
            _permissions = permissions;
            _catalog = catalog;
            _logger = logger;
        }

        // Landing page: available to every signed-in admin, shows only the pages they may open.
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.AllowedPages = await _permissions.GetAllowedPagesAsync();

            if (await _permissions.HasAccessAsync(AdminPages.Enquiries))
            {
                ViewBag.EnquiryCount = await _context.Enquiries.CountAsync();
                ViewBag.PendingReplyCount = await _context.Enquiries.CountAsync(e => !e.IsReply);
                ViewBag.RecentEnquiries = await _context.Enquiries.AsNoTracking()
                    .OrderByDescending(e => e.Id).Take(5).ToListAsync();
            }
            if (await _permissions.HasAccessAsync(AdminPages.Banners))
                ViewBag.BannerCount = await _context.MainBanners.CountAsync();
            if (await _permissions.HasAccessAsync(AdminPages.Products))
            {
                try { ViewBag.ProductCount = await _context.CatalogProducts.CountAsync(); }
                catch (Exception ex) { _logger.LogWarning(ex, "Products table not available."); }
            }
            if (await _permissions.HasAccessAsync(AdminPages.Stock))
            {
                try
                {
                    ViewBag.OutOfStockCount = await _context.CatalogProducts.CountAsync(p => p.StockStatus == StockStatuses.OutOfStock)
                        + await _context.ProductAvailabilities.CountAsync(a => a.StockStatus == StockStatuses.OutOfStock);
                }
                catch (Exception ex) { _logger.LogWarning(ex, "Stock tables not available."); }
            }
            if (await _permissions.HasAccessAsync(AdminPages.Users))
                ViewBag.UserCount = await _context.AdminUsers.CountAsync();

            return View();
        }

        // =====================================================================
        // PRODUCTS
        // =====================================================================

        // GET: Admin/Products — list of products created from the admin panel
        [PageAccess(AdminPages.Products)]
        public async Task<IActionResult> Products()
        {
            try
            {
                var products = await _context.CatalogProducts.AsNoTracking()
                    .OrderByDescending(p => p.Id).ToListAsync();
                return View(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load products.");
                ViewBag.DbError = "The products table could not be read. Please run Data/SQL/AddCatalogProducts.sql on the database.";
                return View(new List<CatalogProduct>());
            }
        }

        // =====================================================================
        // STOCK & AVAILABILITY
        // =====================================================================

        // GET: Admin/Stock — availability of every product shown on the website
        [PageAccess(AdminPages.Stock)]
        public async Task<IActionResult> Stock()
        {
            var rows = new List<StockRow>();
            try
            {
                var pages = await _context.ProductAvailabilities.AsNoTracking().ToListAsync();
                var byKey = pages.GroupBy(p => p.PageKey, StringComparer.OrdinalIgnoreCase)
                                 .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                var products = await _context.CatalogProducts.AsNoTracking().OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync();
                rows.AddRange(products.Select(p => new StockRow($"product:{p.Id}", p.Name, p.Category, p.MainImage, false, p.IsActive,
                    StockStatuses.Normalize(p.StockStatus), null, null, "ProductDetail", p.Id)));

                rows.AddRange(BuiltInProducts.Pages.Select(b =>
                {
                    byKey.TryGetValue(b.Action, out var a);
                    return new StockRow($"page:{b.Action}", b.Name, b.Category, null, true, true,
                        StockStatuses.Normalize(a?.StockStatus), a?.UpdatedAt, a?.UpdatedBy, b.Action, null);
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load stock status.");
                ViewBag.DbError = "Stock status could not be read. Please run Data/SQL/AddStockStatus.sql on the database.";
            }

            ViewBag.CanEdit = await _permissions.CanEditAsync(AdminPages.Stock);
            return View(rows.OrderBy(r => r.Category).ThenBy(r => r.Name).ToList());
        }

        // POST: Admin/SetStock — key "page:UltraGuard" or "product:5"; called by the Stock page (fetch) or a plain form post
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PageAccess(AdminPages.Stock, edit: true)]
        public async Task<IActionResult> SetStock(string key, string status)
        {
            var ajax = Request.Headers.XRequestedWith == "XMLHttpRequest";
            IActionResult Done(bool ok, string message)
            {
                if (ajax) return ok ? Json(new { ok, message, label = StockStatuses.Label(status) }) : BadRequest(new { ok, message });
                TempData[ok ? "Success" : "Error"] = message;
                return RedirectToAction(nameof(Stock));
            }

            if (!StockStatuses.IsValid(status)) return Done(false, "Unknown stock status.");
            var parts = (key ?? string.Empty).Split(':', 2);
            if (parts.Length != 2) return Done(false, "Unknown product.");

            try
            {
                string name;
                if (parts[0] == "product" && int.TryParse(parts[1], out var id))
                {
                    var product = await _context.CatalogProducts.FindAsync(id);
                    if (product == null) return Done(false, "That product no longer exists.");
                    product.StockStatus = status;
                    name = product.Name;
                }
                else if (parts[0] == "page" && BuiltInProducts.IsPage(parts[1]))
                {
                    var page = BuiltInProducts.Pages.First(p => p.Action.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
                    var row = await _context.ProductAvailabilities.FirstOrDefaultAsync(a => a.PageKey == page.Action);
                    if (row == null)
                    {
                        row = new ProductAvailability { PageKey = page.Action };
                        _context.ProductAvailabilities.Add(row);
                    }
                    row.StockStatus = status;
                    row.UpdatedAt = DateTime.Now;
                    row.UpdatedBy = User.Identity?.Name ?? "Admin";
                    name = page.Name;
                }
                else return Done(false, "Unknown product.");

                await _context.SaveChangesAsync();
                _catalog.Invalidate();
                return Done(true, $"\"{name}\" is now shown as {StockStatuses.Label(status).ToLowerInvariant()}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving stock status failed for {Key}.", key);
                return Done(false, "The stock status could not be saved. Please try again.");
            }
        }

        // GET: Admin/ProductUpload (add) or Admin/ProductUpload/5 (edit)
        [PageAccess(AdminPages.Products, edit: true)]
        public async Task<IActionResult> ProductUpload(int? id)
        {
            var model = new ProductFormModel();
            if (id.HasValue)
            {
                var product = await _context.CatalogProducts.AsNoTracking()
                    .Include(p => p.Features).Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == id.Value);
                if (product == null) return NotFound();

                model = new ProductFormModel
                {
                    Id = product.Id,
                    Name = product.Name,
                    Subtitle = product.Subtitle,
                    Category = product.Category,
                    IsActive = product.IsActive,
                    IsFeatured = product.IsFeatured,
                    StockStatus = StockStatuses.Normalize(product.StockStatus),
                    ShortDescription = product.ShortDescription,
                    SectionTitle = product.SectionTitle,
                    LongDescription = product.LongDescription,
                    ExistingMainImage = product.MainImage,
                    ExistingImages = product.Images.OrderBy(i => i.SortOrder).ToList(),
                    FeatureTitles = product.Features.OrderBy(f => f.SortOrder).Select(f => (string?)f.Title).ToList(),
                    FeatureDescriptions = product.Features.OrderBy(f => f.SortOrder).Select(f => f.Description).ToList()
                };
            }
            model.PadFeatures();
            return View(model);
        }

        // POST: Admin/ProductUpload
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(60 * 1024 * 1024)]
        [PageAccess(AdminPages.Products, edit: true)]
        public async Task<IActionResult> ProductUpload(ProductFormModel model)
        {
            CatalogProduct? product = null;
            if (model.Id.HasValue)
            {
                product = await _context.CatalogProducts
                    .Include(p => p.Features).Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == model.Id.Value);
                if (product == null) return NotFound();
            }

            // ---- Validation ----
            if (!string.IsNullOrEmpty(model.Category) && !ProductCategories.All.Contains(model.Category))
                ModelState.AddModelError(nameof(model.Category), "Please choose a valid category.");

            if (model.MainImageFile != null && model.MainImageFile.Length > 0)
            {
                var err = ImageUploader.Validate(model.MainImageFile);
                if (err != null) ModelState.AddModelError(nameof(model.MainImageFile), err);
            }
            else if (product == null)
            {
                ModelState.AddModelError(nameof(model.MainImageFile), "Please add a main image.");
            }

            var gallery = (model.GalleryFiles ?? new List<IFormFile>()).Where(f => f != null && f.Length > 0).ToList();
            foreach (var g in gallery)
            {
                var err = ImageUploader.Validate(g);
                if (err != null) ModelState.AddModelError(nameof(model.GalleryFiles), err);
            }

            if (!ModelState.IsValid)
            {
                model.ExistingMainImage = product?.MainImage;
                model.ExistingImages = product?.Images.OrderBy(i => i.SortOrder).ToList() ?? new List<CatalogProductImage>();
                model.PadFeatures();
                return View(model);
            }

            // ---- Save files ----
            var savedFiles = new List<string>();
            var filesToDeleteOnSuccess = new List<string>();
            try
            {
                string? newMain = null;
                if (model.MainImageFile != null && model.MainImageFile.Length > 0)
                {
                    newMain = await ImageUploader.SaveAsync(model.MainImageFile, _environment.WebRootPath, ProductFolder, ImageProfile.Product);
                    savedFiles.Add(newMain);
                }

                var isNew = product == null;
                if (product == null)
                {
                    product = new CatalogProduct
                    {
                        CreatedAt = DateTime.Now,
                        CreatedBy = User.Identity?.Name ?? "Admin"
                    };
                    _context.CatalogProducts.Add(product);
                }

                product.Name = model.Name.Trim();
                product.Subtitle = model.Subtitle?.Trim();
                product.Category = model.Category;
                product.IsActive = model.IsActive;
                product.IsFeatured = model.IsFeatured;
                product.StockStatus = StockStatuses.Normalize(model.StockStatus);
                product.ShortDescription = model.ShortDescription?.Trim();
                product.SectionTitle = model.SectionTitle?.Trim();
                product.LongDescription = model.LongDescription?.Trim();
                if (newMain != null)
                {
                    if (!string.IsNullOrEmpty(product.MainImage)) filesToDeleteOnSuccess.Add(product.MainImage);
                    product.MainImage = newMain;
                }

                // Features: replace with what was submitted (empty titles are skipped)
                _context.CatalogProductFeatures.RemoveRange(product.Features);
                product.Features.Clear();
                for (var i = 0; i < model.FeatureTitles.Count; i++)
                {
                    var title = model.FeatureTitles[i]?.Trim();
                    if (string.IsNullOrEmpty(title)) continue;
                    var desc = i < model.FeatureDescriptions.Count ? model.FeatureDescriptions[i]?.Trim() : null;
                    product.Features.Add(new CatalogProductFeature
                    {
                        Title = title.Length > 150 ? title[..150] : title,
                        Description = desc != null && desc.Length > 500 ? desc[..500] : desc,
                        SortOrder = i
                    });
                }

                // Gallery: remove ticked images, append new uploads
                foreach (var img in product.Images.Where(i => model.RemoveImageIds.Contains(i.Id)).ToList())
                {
                    filesToDeleteOnSuccess.Add(img.ImagePath);
                    product.Images.Remove(img);
                    _context.CatalogProductImages.Remove(img);
                }
                var order = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.SortOrder) + 1;
                foreach (var g in gallery)
                {
                    var path = await ImageUploader.SaveAsync(g, _environment.WebRootPath, ProductFolder, ImageProfile.Product);
                    savedFiles.Add(path);
                    product.Images.Add(new CatalogProductImage { ImagePath = path, SortOrder = order++ });
                }

                await _context.SaveChangesAsync();
                _catalog.Invalidate();

                foreach (var old in filesToDeleteOnSuccess)
                    ImageUploader.TryDelete(old, _environment.WebRootPath, ProductFolder);

                TempData["Success"] = isNew
                    ? $"\"{product.Name}\" was added{(product.IsActive ? " and is now live on the website" : " as a draft")}."
                    : $"\"{product.Name}\" was updated.";
                return RedirectToAction(nameof(Products));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving product failed.");
                foreach (var f in savedFiles) ImageUploader.TryDelete(f, _environment.WebRootPath, ProductFolder);

                ModelState.AddModelError(string.Empty, ex is ImageUploadException
                    ? ex.Message
                    : "The product could not be saved. Please try again. If this keeps happening, check that the scripts in Data/SQL have been run.");
                model.ExistingMainImage = model.Id.HasValue ? product?.MainImage : null;
                model.ExistingImages = new List<CatalogProductImage>();
                model.PadFeatures();
                return View(model);
            }
        }

        // POST: Admin/ToggleProduct/5 — publish / hide on the website
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PageAccess(AdminPages.Products, edit: true)]
        public async Task<IActionResult> ToggleProduct(int id)
        {
            var product = await _context.CatalogProducts.FindAsync(id);
            if (product == null) return NotFound();

            product.IsActive = !product.IsActive;
            await _context.SaveChangesAsync();
            _catalog.Invalidate();
            TempData["Success"] = product.IsActive ? $"\"{product.Name}\" is now live on the website." : $"\"{product.Name}\" is hidden from the website.";
            return RedirectToAction(nameof(Products));
        }

        // POST: Admin/DeleteProduct/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PageAccess(AdminPages.Products, edit: true)]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.CatalogProducts.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            var files = product.Images.Select(i => i.ImagePath).Append(product.MainImage).ToList();
            _context.CatalogProducts.Remove(product);
            await _context.SaveChangesAsync();
            _catalog.Invalidate();
            foreach (var f in files) ImageUploader.TryDelete(f, _environment.WebRootPath, ProductFolder);

            TempData["Success"] = $"\"{product.Name}\" was deleted.";
            return RedirectToAction(nameof(Products));
        }

        // =====================================================================
        // ENQUIRIES
        // =====================================================================

        [PageAccess(AdminPages.Enquiries)]
        public IActionResult Index()
        {
            // Fetches all enquiries from the database
            var enquiries = _context.Enquiries.OrderByDescending(e => e.Id).ToList();
            return View(enquiries);
        }

        // =====================================================================
        // BANNERS
        // =====================================================================

        [PageAccess(AdminPages.Banners)]
        public IActionResult UploadBanners()
        {
            // Send a new, empty single object for the form to bind to
            ViewBag.Banners = _context.MainBanners.AsNoTracking().OrderByDescending(b => b.Id).ToList();
            return View(new MainBanners());
        }

        // POST: Admin/UploadBanners
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(12 * 1024 * 1024)]
        [PageAccess(AdminPages.Banners, edit: true)]
        public async Task<IActionResult> UploadBanners(MainBanners model, IFormFile bannerFile)
        {
            var error = ImageUploader.Validate(bannerFile);
            if (error == null)
            {
                string? saved = null;
                try
                {
                    saved = await ImageUploader.SaveAsync(bannerFile, _environment.WebRootPath, BannerFolder, ImageProfile.Banner);

                    model.BannerImage = saved;
                    model.BannerTitle = string.IsNullOrWhiteSpace(model.BannerTitle) ? "SRV India" : model.BannerTitle.Trim();
                    model.CreatedAt = DateTime.Now;
                    model.CreatedBy = User.Identity?.Name ?? "Admin";

                    _context.MainBanners.Add(model);
                    await _context.SaveChangesAsync();
                    _catalog.Invalidate();

                    TempData["Success"] = "Banner uploaded. It is now showing in the website's home page slider.";
                    return RedirectToAction(nameof(UploadBanners));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Saving banner failed.");
                    ImageUploader.TryDelete(saved, _environment.WebRootPath, BannerFolder);
                    error = ex is ImageUploadException ? ex.Message : "The banner could not be saved. Please try again.";
                }
            }

            ModelState.AddModelError(string.Empty, error);
            ViewBag.Banners = _context.MainBanners.AsNoTracking().OrderByDescending(b => b.Id).ToList();
            return View(model);
        }

        // POST: Admin/DeleteBanner/5 — removes it from the website slider
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PageAccess(AdminPages.Banners, edit: true)]
        public async Task<IActionResult> DeleteBanner(int id)
        {
            var banner = await _context.MainBanners.FindAsync(id);
            if (banner == null) return NotFound();

            _context.MainBanners.Remove(banner);
            await _context.SaveChangesAsync();
            _catalog.Invalidate();
            ImageUploader.TryDelete(banner.BannerImage, _environment.WebRootPath, BannerFolder);

            TempData["Success"] = "Banner deleted and removed from the website.";
            return RedirectToAction(nameof(UploadBanners));
        }

        // POST: Admin/ToggleReply/5 — mark an enquiry as replied / not replied
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PageAccess(AdminPages.Enquiries, edit: true)]
        public async Task<IActionResult> ToggleReply(int id, string? returnUrl = null)
        {
            var enquiry = await _context.Enquiries.FindAsync(id);
            if (enquiry == null) return NotFound();

            enquiry.IsReply = !enquiry.IsReply;
            await _context.SaveChangesAsync();
            TempData["Success"] = enquiry.IsReply ? "Marked as replied." : "Marked as awaiting reply.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id });
        }


        // GET: Admin/Details/5
        [PageAccess(AdminPages.Enquiries)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var enquiry = await _context.Enquiries
                .FirstOrDefaultAsync(m => m.Id == id);

            if (enquiry == null)
            {
                return NotFound();
            }

            return View(enquiry);
        }
    }
}
