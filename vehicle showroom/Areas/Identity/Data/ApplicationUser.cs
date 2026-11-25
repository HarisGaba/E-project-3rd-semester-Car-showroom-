using Microsoft.AspNetCore.Identity;
using System;

namespace vehicle_showroom.Areas.Identity.Data;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public string UserRole { get; set; } = "Customer";

    public string EmployeeRole { get; set; } = string.Empty;

    public DateTime JoiningDate { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;
}