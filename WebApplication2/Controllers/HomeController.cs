using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebApplication2.Models;
using WebApplication2.Models.Repositories;


namespace WebApplication2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IProductRepository _productRepository;
        private readonly ApplicationDbContext _context;

        public HomeController(IProductRepository productRepository, ApplicationDbContext context)
        {
            _productRepository = productRepository;
            _context = context;
        }
        public IActionResult Search(string keyword)
        {
            var results = _context.Products
                .Where(p => p.Name.Contains(keyword))
                .ToList();

            return View("SearchResults", results);
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity.IsAuthenticated && TempData["HasShownWelcome"] == null)
            {
                TempData["PopupMessage"] = "Welcome to <strong>Yoshino Cosplay</strong>!";
                TempData["HasShownWelcome"] = true; // ??t flag ?? không hi?n th? l?n n?a
            }

            var list_product = await _productRepository.GetAllAsync();
            return View(list_product);
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        public IActionResult Phanloai(int categoryId)
        {
            var products = _context.Products
                .Where(p => p.CategoryId == categoryId)
                .ToList();

            var category = _context.Categories
                .FirstOrDefault(c => c.Id == categoryId);

            ViewBag.Name = category != null ? category.Name : "Không rõ";

            return View("Phanloai", products);
        }


        public IActionResult Chat()
        {
            return View("Chat");
        }

    }
}
