using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using vehicle_showroom.Areas.Identity.Data;
using vehicle_showroom.Models;
using vehicle_showroom.Services;
using vehicle_showroom.ViewModels;

namespace vehicle_showroom.Controllers
{
    /// <summary>
    /// Back-office. Admins see everything; Employees get Dashboard, Sales Orders,
    /// Service Orders and Vehicle Registration. Admin-only actions carry their own attribute.
    /// </summary>
    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee)]
    public class AdminController : Controller
    {
        private const string SeedAdminEmail = "admin@showroom.com";

        private readonly VehicleShowroomContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IImageStorageService _images;
        private readonly IOrderService _orders;

        public AdminController(
            VehicleShowroomContext context,
            UserManager<ApplicationUser> userManager,
            IImageStorageService images,
            IOrderService orders)
        {
            _context = context;
            _userManager = userManager;
            _images = images;
            _orders = orders;
        }

        private IQueryable<ApplicationUser> CustomerUsers =>
            _context.Users.Where(u => u.UserRole == "Customer" && u.Email != SeedAdminEmail);

        // ───────────────────────── Dashboard ─────────────────────────

        public async Task<IActionResult> Dashboard()
        {
            var model = new DashboardViewModel
            {
                TotalVehicles = await _context.Vehicles.SumAsync(v => (int?)v.StockQuantity) ?? 0,
                LowStockVehicles = await _context.Vehicles.CountAsync(v => v.StockQuantity <= 1),
                TotalCustomers = await CustomerUsers.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync(),
                PendingOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatuses.Pending),
                PendingBills = await _context.Orders.CountAsync(o =>
                    o.PaymentStatus != PaymentStatuses.Paid && o.OrderStatus != OrderStatuses.Cancelled),
                OpenServiceRequests = await _context.ServiceRequests.CountAsync(s =>
                    s.Status == ServiceStatuses.Pending || s.Status == ServiceStatuses.InProgress),
                Revenue = await _context.Orders
                    .Where(o => o.PaymentStatus == PaymentStatuses.Paid)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                RecentOrders = await _context.Orders
                    .Include(o => o.Vehicle)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(6)
                    .ToListAsync(),
                LatestVehicles = await _context.Vehicles
                    .OrderByDescending(v => v.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        // ───────────────────────── Inventory ─────────────────────────

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Vehicles(string? q, string? status)
        {
            var query = _context.Vehicles.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(v => v.VehicleName.Contains(term) || v.Brand.Contains(term) || v.Model.Contains(term));
            }

            query = status switch
            {
                "available" => query.Where(v => v.IsAvailable && v.StockQuantity > 0),
                "out" => query.Where(v => v.StockQuantity == 0),
                "featured" => query.Where(v => v.IsFeatured),
                _ => query
            };

            ViewBag.Q = q;
            ViewBag.Status = status;

            return View(await query.OrderByDescending(v => v.CreatedAt).ToListAsync());
        }

        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult AddVehicle()
        {
            return View(new Vehicle { StockQuantity = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> AddVehicle(Vehicle vehicle, IFormFile? vehicleImage)
        {
            ValidateVehicleOptions(vehicle);

            if (!ModelState.IsValid)
            {
                return View(vehicle);
            }

            if (vehicleImage is { Length: > 0 })
            {
                var (url, error) = await _images.SaveVehicleImageAsync(vehicleImage);
                if (error != null)
                {
                    ModelState.AddModelError("vehicleImage", error);
                    return View(vehicle);
                }

                vehicle.ImageUrl = url;
            }

            vehicle.Id = 0;
            vehicle.IsAvailable = vehicle.StockQuantity > 0;
            vehicle.CreatedAt = DateTime.Now;

            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();

            TempData.Success($"{vehicle.VehicleName} added to inventory.");
            return RedirectToAction(nameof(Vehicles));
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> EditVehicle(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            return vehicle == null ? NotFound() : View(vehicle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> EditVehicle(int id, Vehicle vehicle, IFormFile? vehicleImage, bool removeImage = false)
        {
            var existing = await _context.Vehicles.FindAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            ValidateVehicleOptions(vehicle);

            if (!ModelState.IsValid)
            {
                vehicle.Id = id;
                vehicle.ImageUrl = existing.ImageUrl;
                return View(vehicle);
            }

            if (vehicleImage is { Length: > 0 })
            {
                var (url, error) = await _images.SaveVehicleImageAsync(vehicleImage);
                if (error != null)
                {
                    ModelState.AddModelError("vehicleImage", error);
                    vehicle.Id = id;
                    vehicle.ImageUrl = existing.ImageUrl;
                    return View(vehicle);
                }

                _images.DeleteVehicleImage(existing.ImageUrl);
                existing.ImageUrl = url;
            }
            else if (removeImage)
            {
                _images.DeleteVehicleImage(existing.ImageUrl);
                existing.ImageUrl = null;
            }

            existing.VehicleName = vehicle.VehicleName;
            existing.Brand = vehicle.Brand;
            existing.Model = vehicle.Model;
            existing.Year = vehicle.Year;
            existing.Price = vehicle.Price;
            existing.Category = vehicle.Category;
            existing.FuelType = vehicle.FuelType;
            existing.Transmission = vehicle.Transmission;
            existing.Color = vehicle.Color;
            existing.StockQuantity = vehicle.StockQuantity;
            existing.Description = vehicle.Description;
            existing.IsFeatured = vehicle.IsFeatured;
            existing.IsAvailable = vehicle.StockQuantity > 0;

            await _context.SaveChangesAsync();

            TempData.Success($"{existing.VehicleName} updated.");
            return RedirectToAction(nameof(Vehicles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null)
            {
                return NotFound();
            }

            var hasOrders = await _context.Orders.AnyAsync(o => o.VehicleId == id);

            if (hasOrders)
            {
                // Keep the record so invoices and order history stay intact; just pull it from sale.
                vehicle.StockQuantity = 0;
                vehicle.IsAvailable = false;
                vehicle.IsFeatured = false;
                _context.CartItems.RemoveRange(_context.CartItems.Where(c => c.VehicleId == id));
                await _context.SaveChangesAsync();

                TempData.Info($"{vehicle.VehicleName} has sales history, so it was archived (out of stock) instead of deleted.");
                return RedirectToAction(nameof(Vehicles));
            }

            var imageUrl = vehicle.ImageUrl;
            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync();
            _images.DeleteVehicleImage(imageUrl);

            TempData.Success($"{vehicle.VehicleName} deleted.");
            return RedirectToAction(nameof(Vehicles));
        }

        private void ValidateVehicleOptions(Vehicle vehicle)
        {
            if (!VehicleOptions.Categories.Contains(vehicle.Category))
                ModelState.AddModelError(nameof(Vehicle.Category), "Choose a category.");
            if (!VehicleOptions.FuelTypes.Contains(vehicle.FuelType))
                ModelState.AddModelError(nameof(Vehicle.FuelType), "Choose a fuel type.");
            if (!VehicleOptions.Transmissions.Contains(vehicle.Transmission))
                ModelState.AddModelError(nameof(Vehicle.Transmission), "Choose a transmission.");
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> PurchaseOrders()
        {
            var vehicles = await _context.Vehicles
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            return View(vehicles);
        }

        // ───────────────────────── Sales & service ─────────────────────────

        public async Task<IActionResult> VehicleRegistration(string? q)
        {
            var query = _context.Orders
                .Include(o => o.Vehicle)
                .Where(o => o.OrderStatus != OrderStatuses.Cancelled);

            query = ApplyOrderSearch(query, q);
            ViewBag.Q = q;

            return View(await query.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        public async Task<IActionResult> SalesOrders(string? q, string? status, string? payment)
        {
            var query = _context.Orders.Include(o => o.Vehicle).AsQueryable();

            query = ApplyOrderSearch(query, q);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(o => o.OrderStatus == status);
            if (!string.IsNullOrWhiteSpace(payment))
                query = query.Where(o => o.PaymentStatus == payment);

            ViewBag.Q = q;
            ViewBag.Status = status;
            ViewBag.Payment = payment;

            return View(await query.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        private static IQueryable<Order> ApplyOrderSearch(IQueryable<Order> query, string? q)
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return query;
            }

            var term = q.Trim();
            var digits = new string(term.Where(char.IsDigit).ToArray());
            var hasId = int.TryParse(digits, out var id);

            return query.Where(o =>
                o.CustomerName.Contains(term) ||
                o.PhoneNumber.Contains(term) ||
                o.Vehicle.VehicleName.Contains(term) ||
                (hasId && o.Id == id));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string? paymentStatus, string? orderStatus, string? returnPage)
        {
            // Payment changes are a billing (admin) responsibility.
            if (!User.IsInRole(AppRoles.Admin))
            {
                paymentStatus = null;
            }

            TempData.Result(await _orders.UpdateStatusAsync(id, paymentStatus, orderStatus));

            return returnPage switch
            {
                "Billing" when User.IsInRole(AppRoles.Admin) => RedirectToAction(nameof(Billing)),
                "Invoice" when User.IsInRole(AppRoles.Admin) => RedirectToAction(nameof(Invoice), new { id }),
                "VehicleRegistration" => RedirectToAction(nameof(VehicleRegistration)),
                _ => RedirectToAction(nameof(SalesOrders))
            };
        }

        public async Task<IActionResult> ServiceOrders(string? status)
        {
            var query = _context.ServiceRequests.AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(r => r.Status == status);
            }

            ViewBag.Status = status;
            return View(await query.OrderByDescending(r => r.RequestDate).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateServiceRequestStatus(int id, string status)
        {
            if (!ServiceStatuses.All.Contains(status))
            {
                TempData.Error("Invalid service status.");
                return RedirectToAction(nameof(ServiceOrders));
            }

            var request = await _context.ServiceRequests.FindAsync(id);
            if (request == null)
            {
                return NotFound();
            }

            request.Status = status;
            await _context.SaveChangesAsync();

            TempData.Success($"SRV-{id:0000} marked as {status}.");
            return RedirectToAction(nameof(ServiceOrders));
        }

        // ───────────────────────── Billing ─────────────────────────

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Billing(string? payment)
        {
            var query = _context.Orders.Include(o => o.Vehicle).AsQueryable();

            if (!string.IsNullOrWhiteSpace(payment))
            {
                query = query.Where(o => o.PaymentStatus == payment);
            }

            ViewBag.Payment = payment;
            return View(await query.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _context.Orders.Include(o => o.Vehicle).FirstOrDefaultAsync(o => o.Id == id);
            return order == null ? NotFound() : View(order);
        }

        // ───────────────────────── People ─────────────────────────

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Customers(string? q)
        {
            var query = CustomerUsers;

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(u => u.FullName.Contains(term) || u.Email!.Contains(term) || u.PhoneNumber!.Contains(term));
            }

            ViewBag.Q = q;
            ViewBag.CustomerOrderCounts = await _context.Orders
                .GroupBy(o => o.UserId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            return View(await query.OrderByDescending(u => u.JoiningDate).ToListAsync());
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Employees()
        {
            var employees = await _context.Users
                .Where(u => u.UserRole == "Employee")
                .OrderByDescending(u => u.JoiningDate)
                .ToListAsync();

            return View(employees);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> AddEmployee(EmployeeInputModel input)
        {
            if (!EmployeeInputModel.Roles.Contains(input.EmployeeRole))
            {
                ModelState.AddModelError(nameof(input.EmployeeRole), "Choose a valid role.");
            }

            if (!ModelState.IsValid)
            {
                TempData.Error(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return RedirectToAction(nameof(Employees));
            }

            if (await _userManager.FindByEmailAsync(input.Email) != null)
            {
                TempData.Error($"An account with {input.Email} already exists.");
                return RedirectToAction(nameof(Employees));
            }

            var employee = new ApplicationUser
            {
                UserName = input.Email,
                Email = input.Email,
                PhoneNumber = input.PhoneNumber,
                FullName = input.FullName.Trim(),
                UserRole = "Employee",
                EmployeeRole = input.EmployeeRole,
                JoiningDate = DateTime.Now,
                IsActive = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(employee, input.Password);

            if (!result.Succeeded)
            {
                TempData.Error(string.Join(" ", result.Errors.Select(e => e.Description)));
                return RedirectToAction(nameof(Employees));
            }

            await _userManager.AddToRoleAsync(employee, AppRoles.Employee);
            TempData.Success($"{employee.FullName} can now sign in to the employee panel.");

            return RedirectToAction(nameof(Employees));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> ToggleEmployeeStatus(string id)
        {
            var employee = await _userManager.FindByIdAsync(id);
            if (employee == null || employee.UserRole != "Employee")
            {
                return NotFound();
            }

            employee.IsActive = !employee.IsActive;
            await _userManager.UpdateAsync(employee);

            // Invalidate existing cookies so a disabled employee is signed out.
            await _userManager.UpdateSecurityStampAsync(employee);

            TempData.Success($"{employee.FullName} {(employee.IsActive ? "enabled" : "disabled")}.");
            return RedirectToAction(nameof(Employees));
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> UsersRoles()
        {
            var users = await _context.Users.OrderBy(u => u.Email).ToListAsync();
            var rows = new List<UserRoleRow>();

            foreach (var user in users)
            {
                rows.Add(new UserRoleRow { User = user, Roles = await _userManager.GetRolesAsync(user) });
            }

            return View(rows);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> ToggleUserActive(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Id == _userManager.GetUserId(User) || user.Email == SeedAdminEmail)
            {
                TempData.Error("You can't disable your own or the primary admin account.");
                return RedirectToAction(nameof(UsersRoles));
            }

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            await _userManager.UpdateSecurityStampAsync(user);

            TempData.Success($"{user.Email} {(user.IsActive ? "enabled" : "disabled")}.");
            return RedirectToAction(nameof(UsersRoles));
        }

        // ───────────────────────── Reports ─────────────────────────

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Reports()
        {
            var liveOrders = _context.Orders.Where(o => o.OrderStatus != OrderStatuses.Cancelled);

            var byCategory = await liveOrders
                .GroupBy(o => o.Vehicle.Category)
                .Select(g => new { g.Key, Count = g.Sum(o => o.Quantity), Amount = g.Sum(o => o.TotalAmount) })
                .OrderByDescending(x => x.Amount)
                .ToListAsync();

            var byStatus = await _context.Orders
                .GroupBy(o => o.OrderStatus)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync();

            var topVehicles = await liveOrders
                .GroupBy(o => o.Vehicle.VehicleName)
                .Select(g => new { g.Key, Units = g.Sum(o => o.Quantity), Amount = g.Sum(o => o.TotalAmount) })
                .OrderByDescending(x => x.Units)
                .Take(5)
                .ToListAsync();

            var model = new ReportsViewModel
            {
                TotalVehicles = await _context.Vehicles.CountAsync(),
                AvailableVehicles = await _context.Vehicles.CountAsync(v => v.IsAvailable),
                UnavailableVehicles = await _context.Vehicles.CountAsync(v => !v.IsAvailable),
                TotalCustomers = await CustomerUsers.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync(),
                CancelledOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatuses.Cancelled),
                TotalRevenue = await liveOrders.Where(o => o.PaymentStatus == PaymentStatuses.Paid)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                OutstandingAmount = await liveOrders.Where(o => o.PaymentStatus != PaymentStatuses.Paid)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                PendingBills = await liveOrders.CountAsync(o => o.PaymentStatus != PaymentStatuses.Paid),
                SalesByCategory = byCategory.Select(x => (x.Key, x.Count, x.Amount)).ToList(),
                OrdersByStatus = byStatus.Select(x => (x.Key, x.Count)).ToList(),
                TopVehicles = topVehicles.Select(x => (x.Key, x.Units, x.Amount)).ToList()
            };

            return View(model);
        }
    }
}
