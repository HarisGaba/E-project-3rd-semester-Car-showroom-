using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using vehicle_showroom.Areas.Identity.Data;
using vehicle_showroom.Models;
using vehicle_showroom.Services;
using vehicle_showroom.ViewModels;

namespace vehicle_showroom.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly VehicleShowroomContext _context;
        private readonly IOrderService _orderService;

        public CartController(VehicleShowroomContext context, IOrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated user has no id claim.");

        private Task<List<CartItem>> LoadCartAsync() => _context.CartItems
            .Include(item => item.Vehicle)
            .Where(item => item.UserId == UserId)
            .OrderByDescending(item => item.AddedAt)
            .ToListAsync();

        public async Task<IActionResult> Index()
        {
            return View(await LoadCartAsync());
        }

        /// <summary>
        /// GET is only reached when an anonymous user is bounced back here after logging in.
        /// It never changes state; it sends them back to the vehicle so they can add it.
        /// </summary>
        [HttpGet]
        public IActionResult AddToCart(int vehicleId)
        {
            TempData.Info("You're signed in. Tap “Add to Cart” to reserve this vehicle.");
            return RedirectToAction("VehicleDetails", "Home", new { id = vehicleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("AddToCart")]
        public async Task<IActionResult> AddToCartPost(int vehicleId, string? returnUrl = null)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v =>
                v.Id == vehicleId && v.IsAvailable && v.StockQuantity > 0);

            if (vehicle == null)
            {
                TempData.Error("Sorry, that vehicle is no longer available.");
                return RedirectToAction("Showroom", "Home");
            }

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(item => item.UserId == UserId && item.VehicleId == vehicleId);

            if (existingItem != null)
            {
                if (existingItem.Quantity >= vehicle.StockQuantity)
                {
                    TempData.Error($"You already have all {vehicle.StockQuantity} available unit(s) of {vehicle.VehicleName} in your cart.");
                    return SafeRedirect(returnUrl);
                }

                existingItem.Quantity += 1;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = UserId,
                    VehicleId = vehicleId,
                    Quantity = 1,
                    AddedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            TempData.Success($"{vehicle.VehicleName} added to your cart.");

            return SafeRedirect(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IncreaseQuantity(int id)
        {
            var item = await _context.CartItems
                .Include(cartItem => cartItem.Vehicle)
                .FirstOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == UserId);

            if (item == null)
            {
                return RedirectToAction(nameof(Index));
            }

            if (item.Quantity < item.Vehicle.StockQuantity)
            {
                item.Quantity += 1;
                await _context.SaveChangesAsync();
            }
            else
            {
                TempData.Error($"Only {item.Vehicle.StockQuantity} unit(s) of {item.Vehicle.VehicleName} in stock.");
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DecreaseQuantity(int id)
        {
            var item = await _context.CartItems
                .FirstOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == UserId);

            if (item != null)
            {
                if (item.Quantity > 1)
                {
                    item.Quantity -= 1;
                }
                else
                {
                    _context.CartItems.Remove(item);
                    TempData.Info("Item removed from your cart.");
                }

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id, string? returnUrl = null)
        {
            var item = await _context.CartItems
                .FirstOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == UserId);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
                TempData.Info("Item removed from your cart.");
            }

            return returnUrl == null ? RedirectToAction(nameof(Index)) : SafeRedirect(returnUrl);
        }

        public async Task<IActionResult> Checkout()
        {
            var items = await LoadCartAsync();

            if (items.Count == 0)
            {
                TempData.Info("Your cart is empty. Add a vehicle to check out.");
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FindAsync(UserId);

            return View(new CheckoutViewModel
            {
                Items = items,
                CustomerName = user?.FullName ?? string.Empty,
                PhoneNumber = user?.PhoneNumber ?? string.Empty
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel input)
        {
            if (!ModelState.IsValid)
            {
                input.Items = await LoadCartAsync();
                if (input.Items.Count == 0)
                {
                    return RedirectToAction(nameof(Index));
                }

                return View(nameof(Checkout), input);
            }

            var (result, orderIds) = await _orderService.PlaceOrderAsync(UserId, input);

            if (!result.Succeeded)
            {
                TempData.Error(result.Message);
                return RedirectToAction(nameof(Index));
            }

            TempData["PlacedOrderIds"] = string.Join(",", orderIds);
            return RedirectToAction(nameof(OrderSuccess));
        }

        public async Task<IActionResult> OrderSuccess()
        {
            var ids = (TempData["PlacedOrderIds"] as string ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var id) ? id : 0)
                .Where(id => id > 0)
                .ToList();

            var orders = ids.Count == 0
                ? new List<Order>()
                : await _context.Orders
                    .Include(o => o.Vehicle)
                    .Where(o => ids.Contains(o.Id) && o.UserId == UserId)
                    .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> MyOrders()
        {
            var orders = await _context.Orders
                .Include(order => order.Vehicle)
                .Where(order => order.UserId == UserId)
                .OrderByDescending(order => order.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> TrackOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Vehicle)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id)
        {
            TempData.Result(await _orderService.CancelByCustomerAsync(id, UserId));
            return RedirectToAction(nameof(TrackOrder), new { id });
        }

        private IActionResult SafeRedirect(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
