using Microsoft.EntityFrameworkCore;
using vehicle_showroom.Areas.Identity.Data;
using vehicle_showroom.Models;
using vehicle_showroom.ViewModels;

namespace vehicle_showroom.Services
{
    public record OperationResult(bool Succeeded, string Message)
    {
        public static OperationResult Ok(string message) => new(true, message);
        public static OperationResult Fail(string message) => new(false, message);
    }

    public interface IOrderService
    {
        Task<(OperationResult Result, List<int> OrderIds)> PlaceOrderAsync(string userId, CheckoutViewModel input);

        Task<OperationResult> UpdateStatusAsync(int orderId, string? paymentStatus, string? orderStatus);

        Task<OperationResult> CancelByCustomerAsync(int orderId, string userId);
    }

    /// <summary>
    /// Owns every order state change so stock is always reserved on checkout and
    /// released again when an order is cancelled, whichever screen triggered it.
    /// </summary>
    public class OrderService : IOrderService
    {
        private readonly VehicleShowroomContext _context;

        public OrderService(VehicleShowroomContext context)
        {
            _context = context;
        }

        public async Task<(OperationResult Result, List<int> OrderIds)> PlaceOrderAsync(string userId, CheckoutViewModel input)
        {
            var cartItems = await _context.CartItems
                .Include(item => item.Vehicle)
                .Where(item => item.UserId == userId)
                .ToListAsync();

            if (cartItems.Count == 0)
            {
                return (OperationResult.Fail("Your cart is empty."), new List<int>());
            }

            foreach (var item in cartItems)
            {
                if (!item.Vehicle.IsAvailable || item.Vehicle.StockQuantity < item.Quantity)
                {
                    return (OperationResult.Fail(
                        $"Only {item.Vehicle.StockQuantity} unit(s) of {item.Vehicle.VehicleName} are available. Please update your cart."),
                        new List<int>());
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var orders = new List<Order>();
            foreach (var item in cartItems)
            {
                var order = new Order
                {
                    UserId = userId,
                    VehicleId = item.VehicleId,
                    Quantity = item.Quantity,
                    TotalAmount = item.Vehicle.Price * item.Quantity,
                    CustomerName = input.CustomerName.Trim(),
                    PhoneNumber = input.PhoneNumber.Trim(),
                    Address = input.Address.Trim(),
                    PaymentStatus = PaymentStatuses.Pending,
                    OrderStatus = OrderStatuses.Pending,
                    OrderDate = DateTime.Now
                };

                orders.Add(order);
                _context.Orders.Add(order);
                AdjustStock(item.Vehicle, -item.Quantity);
            }

            _context.CartItems.RemoveRange(cartItems);

            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                return (OperationResult.Fail("We couldn't place your order. Please try again."), new List<int>());
            }

            return (OperationResult.Ok("Your order has been placed."), orders.Select(o => o.Id).ToList());
        }

        public async Task<OperationResult> UpdateStatusAsync(int orderId, string? paymentStatus, string? orderStatus)
        {
            var order = await _context.Orders
                .Include(o => o.Vehicle)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return OperationResult.Fail("Order not found.");
            }

            if (paymentStatus != null && !PaymentStatuses.All.Contains(paymentStatus))
            {
                return OperationResult.Fail("Invalid payment status.");
            }

            if (orderStatus != null && !OrderStatuses.All.Contains(orderStatus))
            {
                return OperationResult.Fail("Invalid order status.");
            }

            var newStatus = orderStatus ?? order.OrderStatus;
            var wasCancelled = order.OrderStatus == OrderStatuses.Cancelled;
            var isCancelled = newStatus == OrderStatuses.Cancelled;

            if (!wasCancelled && isCancelled)
            {
                AdjustStock(order.Vehicle, order.Quantity);
            }
            else if (wasCancelled && !isCancelled)
            {
                if (order.Vehicle.StockQuantity < order.Quantity)
                {
                    return OperationResult.Fail(
                        $"Cannot re-open {order.OrderNumber}: only {order.Vehicle.StockQuantity} unit(s) in stock.");
                }

                AdjustStock(order.Vehicle, -order.Quantity);
            }

            order.OrderStatus = newStatus;
            order.PaymentStatus = paymentStatus ?? order.PaymentStatus;

            await _context.SaveChangesAsync();
            return OperationResult.Ok($"{order.OrderNumber} updated.");
        }

        public async Task<OperationResult> CancelByCustomerAsync(int orderId, string userId)
        {
            var order = await _context.Orders
                .Include(o => o.Vehicle)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null)
            {
                return OperationResult.Fail("Order not found.");
            }

            if (order.OrderStatus != OrderStatuses.Pending || order.PaymentStatus == PaymentStatuses.Paid)
            {
                return OperationResult.Fail("Only unpaid, pending orders can be cancelled online. Please contact the showroom.");
            }

            order.OrderStatus = OrderStatuses.Cancelled;
            AdjustStock(order.Vehicle, order.Quantity);
            await _context.SaveChangesAsync();

            return OperationResult.Ok($"{order.OrderNumber} has been cancelled.");
        }

        private static void AdjustStock(Vehicle vehicle, int delta)
        {
            vehicle.StockQuantity = Math.Max(0, vehicle.StockQuantity + delta);
            vehicle.IsAvailable = vehicle.StockQuantity > 0;
        }
    }
}
