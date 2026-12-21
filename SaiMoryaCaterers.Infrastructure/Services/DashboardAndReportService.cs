using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class DashboardAndReportService : IDashboardAndReportService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;

    public DashboardAndReportService(IApplicationDbContext dbContext, IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
    }

    public async Task<DashboardSummaryDto> GetDashboardAsync(Guid currentUserId, string role, CancellationToken cancellationToken = default)
    {
        var todayIst = DateOnly.FromDateTime(_dateTimeService.IstNow);
        var metrics = new Dictionary<string, decimal>();
        var chart = new List<MonthlyChartPointDto>();

        if (role is "Admin" or "Manager")
        {
            var orders = await _dbContext.Orders.AsNoTracking().ToListAsync(cancellationToken);
            var inquiries = await _dbContext.Inquiries.AsNoTracking().ToListAsync(cancellationToken);

            metrics["TotalInquiries"] = inquiries.Count;
            metrics["PendingInquiries"] = inquiries.Count(i => i.Status is InquiryStatus.NewInquiry or InquiryStatus.UnderReview);
            metrics["TentativeOrders"] = orders.Count(o => o.OrderStatus == OrderStatus.Tentative);
            metrics["ConfirmedOrders"] = orders.Count(o => o.OrderStatus == OrderStatus.Confirmed);
            metrics["TodaysFunctions"] = orders.Count(o => o.FunctionStartDate <= todayIst && o.FunctionEndDate >= todayIst && o.OrderStatus != OrderStatus.Cancelled);
            metrics["UpcomingFunctions"] = orders.Count(o => o.FunctionStartDate > todayIst && o.OrderStatus != OrderStatus.Cancelled && o.OrderStatus != OrderStatus.Completed);
            metrics["CompletedOrders"] = orders.Count(o => o.OrderStatus == OrderStatus.Completed);
            metrics["TotalBookingValue"] = orders.Where(o => o.OrderStatus != OrderStatus.Cancelled).Sum(o => o.TotalAmount);
            metrics["LowStockIngredients"] = await _dbContext.Ingredients.CountAsync(i => i.AvailableStockQuantity <= i.MinimumStockLevel, cancellationToken);

            if (role == "Admin")
            {
                metrics["TotalCustomers"] = await _dbContext.CustomerProfiles.CountAsync(cancellationToken);
                metrics["TotalEmployees"] = await _dbContext.EmployeeProfiles.CountAsync(cancellationToken);
                var received = await _dbContext.CustomerPayments
                    .Where(p => p.TransactionStatus == TransactionStatus.Confirmed && p.PaymentType != PaymentType.Refund)
                    .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
                metrics["CustomerPaymentsReceived"] = received;
                metrics["ActualExpenses"] = await _dbContext.OrderExpenses.SumAsync(e => (decimal?)e.ActualAmount, cancellationToken) ?? 0m;
                metrics["ActualProfit"] = metrics["TotalBookingValue"] - metrics["ActualExpenses"];
            }

            chart = orders
                .Where(o => o.OrderStatus != OrderStatus.Cancelled)
                .GroupBy(o => new { o.FunctionStartDate.Year, o.FunctionStartDate.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Take(12)
                .Select(g => new MonthlyChartPointDto(
                    $"{g.Key.Year}-{g.Key.Month:D2}",
                    g.Count(),
                    g.Sum(x => x.TotalAmount)))
                .ToList();
        }
        else if (role == "Customer")
        {
            var inquiries = await _dbContext.Inquiries.AsNoTracking().Where(i => i.Customer.UserId == currentUserId).ToListAsync(cancellationToken);
            var orders = await _dbContext.Orders.AsNoTracking().Where(o => o.Customer.UserId == currentUserId).ToListAsync(cancellationToken);
            var paid = await _dbContext.CustomerPayments
                .Where(p => p.Customer.UserId == currentUserId && p.TransactionStatus == TransactionStatus.Confirmed && p.PaymentType != PaymentType.Refund)
                .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

            var totalOrderAmount = orders.Where(o => o.OrderStatus != OrderStatus.Cancelled).Sum(o => o.TotalAmount);
            metrics["TotalInquiries"] = inquiries.Count;
            metrics["PendingInquiries"] = inquiries.Count(i => i.Status is InquiryStatus.NewInquiry or InquiryStatus.UnderReview);
            metrics["ConfirmedOrders"] = orders.Count(o => o.OrderStatus == OrderStatus.Confirmed);
            metrics["UpcomingFunctions"] = orders.Count(o => o.FunctionStartDate >= todayIst && o.OrderStatus != OrderStatus.Cancelled && o.OrderStatus != OrderStatus.Completed);
            metrics["TotalOrderAmount"] = totalOrderAmount;
            metrics["AdvancePaid"] = paid;
            metrics["RemainingBalance"] = Math.Max(0m, totalOrderAmount - paid);
        }
        else if (role == "Employee")
        {
            var assignments = await _dbContext.EmployeeAssignments.AsNoTracking().Where(a => a.Employee.UserId == currentUserId).ToListAsync(cancellationToken);
            var payments = await _dbContext.EmployeePayments.AsNoTracking().Where(p => p.EmployeeOrManagerUserId == currentUserId).ToListAsync(cancellationToken);

            metrics["TodaysWork"] = assignments.Count(a => a.WorkDate == todayIst);
            metrics["UpcomingAssignments"] = assignments.Count(a => a.WorkDate > todayIst);
            metrics["TotalOrdersWorked"] = assignments.Select(a => a.OrderId).Distinct().Count();
            metrics["PaidAmount"] = payments.Sum(p => p.PaidAmount);
            metrics["PendingPayment"] = payments.Sum(p => p.PendingAmount);
        }

        return new DashboardSummaryDto(role, metrics, chart);
    }

    public async Task<BusinessReportDto> GetBusinessReportAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
    {
        var orders = await _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .AsNoTracking()
            .Where(o => o.FunctionStartDate >= fromDate && o.FunctionStartDate <= toDate)
            .OrderBy(o => o.FunctionStartDate)
            .ToListAsync(cancellationToken);

        var orderIds = orders.Select(o => o.Id).ToList();
        var expenseLookup = await _dbContext.OrderExpenses
            .AsNoTracking()
            .Where(e => orderIds.Contains(e.OrderId))
            .GroupBy(e => e.OrderId)
            .Select(g => new { OrderId = g.Key, Total = g.Sum(x => x.ActualAmount) })
            .ToDictionaryAsync(x => x.OrderId, x => x.Total, cancellationToken);

        var rows = orders.Select(o =>
        {
            var exp = expenseLookup.GetValueOrDefault(o.Id, 0m);
            var rev = o.OrderStatus == OrderStatus.Cancelled ? 0m : o.TotalAmount;
            return new BusinessReportRowDto(
                o.OrderNumber,
                o.FunctionName,
                o.Customer.User.FullName,
                o.FunctionStartDate,
                o.OrderStatus,
                o.PaymentStatus,
                rev,
                exp,
                rev - exp);
        }).ToList();

        return new BusinessReportDto(
            fromDate,
            toDate,
            rows.Count,
            rows.Sum(r => r.Revenue),
            rows.Sum(r => r.ActualExpenses),
            rows.Sum(r => r.Profit),
            rows);
    }

    public byte[] ExportBusinessReportExcel(BusinessReportDto report)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Business Report");

        ws.Cell(1, 1).Value = $"Sai Morya Caterers — Business Report ({report.FromDate:dd-MMM-yyyy} to {report.ToDate:dd-MMM-yyyy})";
        ws.Cell(1, 1).Style.Font.Bold = true;

        var headers = new[] { "Order #", "Function", "Customer", "Date", "Order Status", "Payment Status", "Revenue (₹)", "Expenses (₹)", "Profit (₹)" };
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(3, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#6D1D26");
            cell.Style.Font.FontColor = XLColor.White;
        }

        var row = 4;
        foreach (var r in report.Rows)
        {
            ws.Cell(row, 1).Value = r.OrderNumber;
            ws.Cell(row, 2).Value = r.FunctionName;
            ws.Cell(row, 3).Value = r.CustomerName;
            ws.Cell(row, 4).Value = r.FunctionDate.ToString("dd-MMM-yyyy");
            ws.Cell(row, 5).Value = r.OrderStatus.ToString();
            ws.Cell(row, 6).Value = r.PaymentStatus.ToString();
            ws.Cell(row, 7).Value = r.Revenue;
            ws.Cell(row, 8).Value = r.ActualExpenses;
            ws.Cell(row, 9).Value = r.Profit;
            row++;
        }

        ws.Cell(row + 1, 6).Value = "Totals:";
        ws.Cell(row + 1, 6).Style.Font.Bold = true;
        ws.Cell(row + 1, 7).Value = report.TotalRevenue;
        ws.Cell(row + 1, 8).Value = report.TotalExpenses;
        ws.Cell(row + 1, 9).Value = report.NetProfit;
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
