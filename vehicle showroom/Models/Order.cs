using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace vehicle_showroom.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int VehicleId { get; set; }

        [ForeignKey("VehicleId")]
        public Vehicle Vehicle { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal TotalAmount { get; set; }

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = PaymentStatuses.Pending;

        public string OrderStatus { get; set; } = OrderStatuses.Pending;

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [NotMapped]
        public string OrderNumber => $"SO-{Id:0000}";
    }

    public static class OrderStatuses
    {
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Processing = "Processing";
        public const string Delivered = "Delivered";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, Confirmed, Processing, Delivered, Cancelled };
    }

    public static class PaymentStatuses
    {
        public const string Pending = "Pending";
        public const string Paid = "Paid";
        public const string Unpaid = "Unpaid";
        public const string Refunded = "Refunded";

        public static readonly string[] All = { Pending, Paid, Unpaid, Refunded };
    }

    public static class ServiceStatuses
    {
        public const string Pending = "Pending";
        public const string InProgress = "In Progress";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, InProgress, Completed, Cancelled };
    }

    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Employee = "Employee";
        public const string User = "User";

        public static readonly string[] All = { Admin, Employee, User };
    }

    /// <summary>Maps a status string to a CSS pill modifier used by both layouts.</summary>
    public static class StatusStyle
    {
        public static string For(string? status) => status switch
        {
            "Paid" or "Delivered" or "Completed" or "Active" => "success",
            "Confirmed" or "Processing" or "In Progress" => "info",
            "Cancelled" or "Unpaid" or "Disabled" => "danger",
            "Refunded" => "muted",
            _ => "warning"
        };
    }
}
