using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;
using WebApplication2.Models.Extensions;
using WebApplication2.Models.Repositories;
using WebApplication2.Models.VNPay;
using WebApplication2.Services;

namespace WebApplication2.Controllers
{
    [Authorize]
    public class ShoppingCartController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVNPayServices _vnpayService;

        public ShoppingCartController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IProductRepository productRepository, IVNPayServices vnpayService)
        {
            _context = context;
            _userManager = userManager;
            _productRepository = productRepository;
            _vnpayService = vnpayService;
        }

        public async Task<IActionResult> Checkout()
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart == null || !cart.Items.Any())
            {
                return RedirectToAction("Index");
            }

            var order = new Order();
            var user = await _userManager.GetUserAsync(User);
            order.UserId = user.Id;
            order.OrderDate = DateTime.UtcNow;

            var productIds = cart.Items.Select(i => i.ProductId).ToList();
            var products = _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id);

            order.OrderDetails = cart.Items.Select(i => new OrderDetail
            {
                ProductId = i.ProductId,
                Price = i.Price,
                Product = products.ContainsKey(i.ProductId) ? products[i.ProductId] : null
            }).ToList();

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(Order order, string paymentMethod)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart == null || !cart.Items.Any())
            {
                return RedirectToAction("Index");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            order.UserId = user.Id;
            order.OrderDate = DateTime.UtcNow;
            order.OrderDetails = cart.Items.Select(i => new OrderDetail
            {
                ProductId = i.ProductId,
                Price = i.Price
            }).ToList();

            decimal totalAmount = cart.Items.Sum(i => i.Price);
            // gán cố định để test


            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Cart");

            if (paymentMethod == "VNPAY")
            {
                var paymentInfo = new PaymentInformationModel
                {
                    OrderId = order.Id.ToString(),
                    Amount = (int)totalAmount,
                    OrderDescription = $"Thanh toán đơn hàng #{order.Id}",
                    OrderType = "billpayment",
                    ReturnUrl = Url.Action("Xong", "ShoppingCart", null, Request.Scheme)
                };

                var paymentUrl = _vnpayService.CreatePaymentUrl(paymentInfo, HttpContext);
                return Redirect(paymentUrl);
            }

            return RedirectToAction("OrderCompleted", new { id = order.Id });
        }

        public async Task<IActionResult> Xong()
        {
            var response = _vnpayService.PaymentExecute(Request.Query);

            if (response != null && response.VnPayResponseCode == "00")
            {
                var orderId = int.Parse(response.OrderId);
                var order = await _context.Orders.FindAsync(orderId);
                if (order != null)
                {
                    order.Notes = "Đã thanh toán";
                    _context.Orders.Update(order);
                    await _context.SaveChangesAsync();
                }
                return View("ThanhCong", response);
            }
            else
            {
                return View("ThatBai", response);
            }
        }

        public async Task<IActionResult> AddToCart(int productId)
        {
            var product = await GetProductFromDatabase(productId);

            var cartItem = new CartItem
            {
                ProductId = productId,
                Name = product.Name,
                Price = product.Price
            };

            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            cart.AddItem(cartItem);

            HttpContext.Session.SetObjectAsJson("Cart", cart);
            return RedirectToAction("Index");
        }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            return View(cart);
        }

        public IActionResult RemoveFromCart(int productId)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                cart.RemoveItem(productId);
                HttpContext.Session.SetObjectAsJson("Cart", cart);
            }
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> OrderCompleted(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order); // View: Views/ShoppingCart/OrderCompleted.cshtml
        }


        private async Task<Product> GetProductFromDatabase(int productId)
        {
            return await _productRepository.GetByIdAsync(productId);
        }
    }
}
