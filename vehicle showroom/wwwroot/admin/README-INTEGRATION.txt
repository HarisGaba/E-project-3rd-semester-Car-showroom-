Vehicle Showroom Admin Theme - Converted

This admin template has been converted from the original Bootstrap admin theme into a Vehicle Showroom Management System admin panel.

Main pages:
- index.html: Dashboard
- vehicles.html
- purchase-orders.html
- vehicle-registration.html
- customers.html
- sales-orders.html
- service-orders.html
- billing.html
- employees.html
- reports.html
- users-roles.html

For ASP.NET MVC integration:
1. Copy the assets folder to wwwroot/Admin/assets.
2. Use the HTML layout structure as Views/Shared/_AdminLayout.cshtml.
3. Convert each page body into separate Razor views under Views/Admin.
4. Replace static links with asp-controller and asp-action tag helpers.
5. Protect AdminController using [Authorize(Roles = "Admin")].
