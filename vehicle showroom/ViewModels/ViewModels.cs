using System.ComponentModel.DataAnnotations;
using vehicle_showroom.Areas.Identity.Data;
using vehicle_showroom.Models;

namespace vehicle_showroom.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a phone number.")]
        [Phone, StringLength(30)]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a delivery address.")]
        [StringLength(500, MinimumLength = 10, ErrorMessage = "Please enter a complete address.")]
        [Display(Name = "Delivery Address")]
        public string Address { get; set; } = string.Empty;

        public List<CartItem> Items { get; set; } = new();

        public decimal Total => Items.Sum(i => i.Vehicle.Price * i.Quantity);
    }

    public class ShowroomFilterViewModel
    {
        public string? Q { get; set; }
        public string? Category { get; set; }
        public string? FuelType { get; set; }
        public string? Transmission { get; set; }
        public decimal? MaxPrice { get; set; }
        public string Sort { get; set; } = "newest";

        public List<Vehicle> Vehicles { get; set; } = new();
        public List<string> Brands { get; set; } = new();

        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(Q) || !string.IsNullOrWhiteSpace(Category) ||
            !string.IsNullOrWhiteSpace(FuelType) || !string.IsNullOrWhiteSpace(Transmission) ||
            MaxPrice.HasValue;
    }

    public class EmployeeInputModel
    {
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? PhoneNumber { get; set; }

        [Required]
        public string EmployeeRole { get; set; } = "Sales Executive";

        [Required, StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        public static readonly string[] Roles =
            { "Sales Executive", "Service Advisor", "Registration Officer", "Showroom Staff" };
    }

    public class UserRoleRow
    {
        public ApplicationUser User { get; set; } = null!;
        public IList<string> Roles { get; set; } = new List<string>();
    }

    public class DashboardViewModel
    {
        public int TotalVehicles { get; set; }
        public int LowStockVehicles { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int PendingBills { get; set; }
        public int OpenServiceRequests { get; set; }
        public decimal Revenue { get; set; }
        public List<Order> RecentOrders { get; set; } = new();
        public List<Vehicle> LatestVehicles { get; set; } = new();
    }

    public class ReportsViewModel
    {
        public int TotalVehicles { get; set; }
        public int AvailableVehicles { get; set; }
        public int UnavailableVehicles { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal OutstandingAmount { get; set; }
        public int PendingBills { get; set; }
        public List<(string Label, int Count, decimal Amount)> SalesByCategory { get; set; } = new();
        public List<(string Label, int Count)> OrdersByStatus { get; set; } = new();
        public List<(string VehicleName, int Units, decimal Amount)> TopVehicles { get; set; } = new();
    }
}
