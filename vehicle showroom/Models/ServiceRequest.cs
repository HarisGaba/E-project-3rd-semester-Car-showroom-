using System.ComponentModel.DataAnnotations;

namespace vehicle_showroom.Models
{
    public class ServiceRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a phone number.")]
        [Phone, StringLength(30)]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress, StringLength(256)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Please enter your vehicle.")]
        [StringLength(120)]
        [Display(Name = "Vehicle Name")]
        public string VehicleName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a service type.")]
        [Display(Name = "Service Type")]
        public string ServiceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please describe the request.")]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        public string Status { get; set; } = ServiceStatuses.Pending;

        public DateTime RequestDate { get; set; } = DateTime.Now;

        /// <summary>Set when the request was submitted by a signed-in customer.</summary>
        public string? UserId { get; set; }

        public static readonly string[] ServiceTypes =
        {
            "Vehicle Inspection", "Maintenance", "Car Detailing",
            "Registration Support", "Delivery Preparation", "General Support"
        };
    }
}
