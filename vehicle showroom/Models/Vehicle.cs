using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace vehicle_showroom.Models
{
    public class Vehicle
    {
        public const string PlaceholderImage = "/images/vehicle-placeholder.svg";

        public int Id { get; set; }

        [Required, StringLength(120)]
        [Display(Name = "Vehicle Name")]
        public string VehicleName { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Brand { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Model { get; set; } = string.Empty;

        [Range(1950, 2100, ErrorMessage = "Enter a valid model year.")]
        public int Year { get; set; } = DateTime.Now.Year;

        [Range(1, 999999999, ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Fuel Type")]
        public string FuelType { get; set; } = string.Empty;

        [Required]
        public string Transmission { get; set; } = string.Empty;

        [Required, StringLength(40)]
        public string Color { get; set; } = string.Empty;

        [Range(0, 10000)]
        [Display(Name = "Stock Quantity")]
        public int StockQuantity { get; set; }

        [Required, StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public bool IsAvailable { get; set; }

        [Display(Name = "Featured")]
        public bool IsFeatured { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [NotMapped]
        public string DisplayImage => string.IsNullOrWhiteSpace(ImageUrl) ? PlaceholderImage : ImageUrl;

        [NotMapped]
        public bool InStock => IsAvailable && StockQuantity > 0;
    }

    public static class VehicleOptions
    {
        public static readonly string[] Categories = { "Sedan", "SUV", "Sports", "Luxury", "Electric", "Hybrid" };
        public static readonly string[] FuelTypes = { "Petrol", "Diesel", "Hybrid", "Electric" };
        public static readonly string[] Transmissions = { "Automatic", "Manual" };
    }
}
