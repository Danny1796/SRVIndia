using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SRVIndia.Models;
using SRVIndia.Services;

namespace SRVIndia.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly ICatalogService _catalog;

        private const string FormSuccessKey = "FormSuccess";
        private const string FormErrorKey = "FormError";

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context, ICatalogService catalog)
        {
            _logger = logger;
            _context = context;
            _catalog = catalog;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeIndexViewModel
            {
                Banners = await _catalog.GetBannersAsync(),
                Products = await _catalog.GetActiveProductsAsync(),
                BuiltInStock = await _catalog.GetBuiltInStockAsync()
            };
            return View(model);
        }

        // GET: /Home/ProductDetail/5 — products added from the admin panel
        public async Task<IActionResult> ProductDetail(int id)
        {
            var product = await _catalog.GetActiveProductAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        public IActionResult AboutUs()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult CookiePolicy()
        {
            return View();
        }

        public IActionResult Term_Condition()
        {
            return View();
        }

        public IActionResult Product()
        {
            return View();
        }
        public IActionResult UltraGuard()
        {
            return View();
        }
        public IActionResult UV()
        {
            return View();
        }

        public IActionResult AirGuard()
        {
            return View();
        }

        public IActionResult Hydrogelfilm()
        {
            return View();
        }

        public IActionResult Kinetic()
        {
            return View();
        }

        public IActionResult Antislippad()
        {
            return View();
        }

        public IActionResult Hydrogelfilmclear()
        {
            return View();
        }

        public IActionResult Cameralens()
        {
            return View();
        }
        public IActionResult Coming_soon()
        {
            return View();
        }
        public IActionResult Coming_soon1()
        {
            return View();
        }
        public IActionResult MagicGuard()
        {
            return View();
        }

        
        public IActionResult IProtect()
        {
            return View();

        }
        public IActionResult IpcaMEraLense()
        {
            return View();

        }
        public IActionResult HD_Clear()
        {
            return View();

        }
        public IActionResult HDPrivacy()
        {
            return View();

        }

        public IActionResult Graphix()
        {
            return View();

        }
        public IActionResult HHDClear()
        {
            return View();

        }
        public IActionResult MattPrivacy()
        {
            return View();

        }
        public IActionResult HMatt()
        {
            return View();

        }
        public IActionResult NanoMatt()
        {
            return View();

        }
        public IActionResult PrivacyGuard()
        {
            return View();

        }
        public IActionResult OriginalLether()
        {
            return View();

        }
        public IActionResult News_Letter()
        {
            return View();
        }
        // GET: Distributor Form
        public IActionResult DistributorForm()
        {
            return View();
        }

        // POST: Save Distributor Data
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DistributorForm(Distributor distributor)
        {
            if (!ModelState.IsValid)
            {
                // Show the form again with the user's data and the field messages
                ViewData[FormErrorKey] = "Please correct the highlighted fields and try again.";
                return View(distributor);
            }

            {
                Enquiries enquiry = new Enquiries
                {
                    IsReply = false, // Default value for new enquiries
                    CreatedAt = DateTime.Now,
                    PersonName = $"{distributor.FirstName} {distributor.LastName}".Trim(),
                    UserEmail = distributor.Email,
                    MobileNo = distributor.Mobile,
                    States = distributor.State,
                    City = distributor.City,
                    BusinessType = distributor.Distributorship,
                    UserMessage = distributor.Message
                };

                try
                {
                    _context.Add(enquiry);
                    await _context.SaveChangesAsync();

                    // Post/Redirect/Get: show the confirmation on a fresh, empty form
                    TempData[FormSuccessKey] = $"Thank you, {distributor.FirstName}! Your distributor application has been received. Our team will contact you shortly.";
                    return RedirectToAction(nameof(DistributorForm));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Saving distributor application failed.");
                    ViewData[FormErrorKey] = "Sorry, we couldn't submit your application right now. Please try again in a moment, or call us on +91 99202 16620.";
                    return View(distributor);
                }
            }
        }

        public IActionResult Culture()
        {
            return View();
        }
        public IActionResult Whysrv()
        {
            return View();
        }
        public IActionResult News()
        {
            return View();
        }
        public IActionResult Videos()
        {
            return View();
        }
        public IActionResult Whowe()
        {
            return View();
        }
        public IActionResult Mission()
        {
            return View();
        }
        public IActionResult EWaste()
        {
            return View();
        }
        public IActionResult Warranty()
        {
            return View();
        }
        public IActionResult ContactUs()
        {
            return View();
        }

        // POST: Enquiries/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveEnquiry(Enquiries enquiry)
        {
            if (string.IsNullOrWhiteSpace(enquiry.PersonName))
                ModelState.AddModelError(nameof(enquiry.PersonName), "Please enter your name.");
            if (string.IsNullOrWhiteSpace(enquiry.MobileNo) && string.IsNullOrWhiteSpace(enquiry.UserEmail))
                ModelState.AddModelError(nameof(enquiry.MobileNo), "Please enter a mobile number or email so we can reply.");

            if (!ModelState.IsValid)
            {
                ViewData[FormErrorKey] = "Please correct the highlighted fields and try again.";
                return View("ContactUs", enquiry);
            }

            try
            {
                enquiry.Id = 0;
                enquiry.IsReply = false; // Default value for new enquiries
                enquiry.CreatedAt = DateTime.Now;
                _context.Add(enquiry);
                await _context.SaveChangesAsync();

                // Post/Redirect/Get: show the confirmation on a fresh, empty form
                TempData[FormSuccessKey] = $"Thank you{(string.IsNullOrWhiteSpace(enquiry.PersonName) ? "" : ", " + enquiry.PersonName.Trim())}! Your enquiry has been sent. Our team will get back to you shortly.";
                return RedirectToAction(nameof(ContactUs));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving contact enquiry failed.");
                ViewData[FormErrorKey] = "Sorry, we couldn't send your enquiry right now. Please try again in a moment, or reach us on WhatsApp at +91 99202 16620.";
                return View("ContactUs", enquiry);
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
