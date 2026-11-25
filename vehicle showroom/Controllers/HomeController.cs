using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using vehicle_showroom.Areas.Identity.Data;
using vehicle_showroom.Models;
using vehicle_showroom.Services;
using vehicle_showroom.ViewModels;

namespace vehicle_showroom.Controllers
{
    public class HomeController : Controller
    {
        private readonly VehicleShowroomContext _context;

        public HomeController(VehicleShowroomContext context)
        {
            _context = context;
        }

        private IQueryable<Vehicle> AvailableVehicles =>
            _context.Vehicles.AsNoTracking().Where(v => v.IsAvailable && v.StockQuantity > 0);

        private static IQueryable<Vehicle> ElectricOnly(IQueryable<Vehicle> query) =>
            query.Where(v => v.Category == "Electric" || v.FuelType == "Electric");

        public async Task<IActionResult> Index()
        {
            var featured = await AvailableVehicles
                .Where(v => v.IsFeatured)
                .OrderByDescending(v => v.CreatedAt)
                .Take(3)
                .ToListAsync();

            // Fall back to the newest stock so the homepage never shows an empty featured strip.
            if (featured.Count == 0)
            {
                featured = await AvailableVehicles
                    .OrderByDescending(v => v.CreatedAt)
                    .Take(3)
                    .ToListAsync();
            }

            ViewBag.ElectricVehicles = await ElectricOnly(AvailableVehicles)
                .OrderByDescending(v => v.CreatedAt)
                .Take(2)
                .ToListAsync();

            ViewBag.TotalVehicles = await _context.Vehicles.CountAsync();
            ViewBag.AvailableVehicles = await AvailableVehicles.CountAsync();

            return View(featured);
        }

        public async Task<IActionResult> Showroom([FromQuery] ShowroomFilterViewModel filter)
        {
            var query = AvailableVehicles;

            if (!string.IsNullOrWhiteSpace(filter.Q))
            {
                var term = filter.Q.Trim();
                query = query.Where(v =>
                    v.VehicleName.Contains(term) ||
                    v.Brand.Contains(term) ||
                    v.Model.Contains(term) ||
                    v.Color.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(filter.Category))
            {
                query = query.Where(v => v.Category == filter.Category);
            }

            if (!string.IsNullOrWhiteSpace(filter.FuelType))
            {
                query = query.Where(v => v.FuelType == filter.FuelType);
            }

            if (!string.IsNullOrWhiteSpace(filter.Transmission))
            {
                query = query.Where(v => v.Transmission == filter.Transmission);
            }

            if (filter.MaxPrice is > 0)
            {
                query = query.Where(v => v.Price <= filter.MaxPrice);
            }

            query = filter.Sort switch
            {
                "price-asc" => query.OrderBy(v => v.Price),
                "price-desc" => query.OrderByDescending(v => v.Price),
                "year-desc" => query.OrderByDescending(v => v.Year).ThenByDescending(v => v.CreatedAt),
                "name" => query.OrderBy(v => v.VehicleName),
                _ => query.OrderByDescending(v => v.CreatedAt)
            };

            filter.Vehicles = await query.ToListAsync();
            return View(filter);
        }

        public async Task<IActionResult> NewArrivals()
        {
            var vehicles = await AvailableVehicles
                .OrderByDescending(v => v.CreatedAt)
                .Take(9)
                .ToListAsync();

            return View(vehicles);
        }

        public async Task<IActionResult> Electric()
        {
            var vehicles = await ElectricOnly(AvailableVehicles)
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            return View(vehicles);
        }

        public async Task<IActionResult> VehicleDetails(int id)
        {
            // Sold-out vehicles stay viewable (e.g. from order history) but cannot be added to the cart.
            var vehicle = await _context.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);

            if (vehicle == null)
            {
                return NotFound();
            }

            ViewBag.Related = await AvailableVehicles
                .Where(v => v.Id != id && (v.Category == vehicle.Category || v.Brand == vehicle.Brand))
                .OrderByDescending(v => v.CreatedAt)
                .Take(3)
                .ToListAsync();

            return View(vehicle);
        }

        public async Task<IActionResult> Services()
        {
            var model = new ServiceRequest();

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _context.Users.FindAsync(User.FindFirstValue(ClaimTypes.NameIdentifier));
                if (user != null)
                {
                    model.CustomerName = user.FullName;
                    model.Email = user.Email;
                    model.PhoneNumber = user.PhoneNumber ?? string.Empty;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitServiceRequest(ServiceRequest serviceRequest)
        {
            if (!ServiceRequest.ServiceTypes.Contains(serviceRequest.ServiceType))
            {
                ModelState.AddModelError(nameof(ServiceRequest.ServiceType), "Please choose a valid service type.");
            }

            if (!ModelState.IsValid)
            {
                return View("Services", serviceRequest);
            }

            serviceRequest.Id = 0;
            serviceRequest.Status = ServiceStatuses.Pending;
            serviceRequest.RequestDate = DateTime.Now;
            serviceRequest.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            _context.ServiceRequests.Add(serviceRequest);
            await _context.SaveChangesAsync();

            TempData["ServiceRequestNo"] = $"SRV-{serviceRequest.Id:0000}";
            return RedirectToAction(nameof(ServiceRequestSuccess));
        }

        public IActionResult ServiceRequestSuccess()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [Route("Home/StatusCode/{code:int}")]
        public IActionResult StatusCodePage(int code)
        {
            ViewBag.Code = code;
            return View("StatusCode");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
