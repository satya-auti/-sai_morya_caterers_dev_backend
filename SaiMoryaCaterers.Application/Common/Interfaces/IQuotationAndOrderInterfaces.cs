using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Application.DTOs.Quotations;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IQuotationService
{
    Task<QuotationDetailDto> CreateQuotationAsync(Guid staffUserId, CreateQuotationRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<QuotationListItemDto>> GetQuotationsAsync(Guid currentUserId, bool isStaff, QuotationQueryRequest query, CancellationToken cancellationToken = default);
    Task<QuotationDetailDto> GetByIdAsync(Guid quotationId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<QuotationDetailDto> SendQuotationAsync(Guid quotationId, CancellationToken cancellationToken = default);
    Task<QuotationDetailDto> RespondToQuotationAsync(Guid quotationId, Guid customerUserId, CustomerQuotationActionRequest request, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> ConvertToOrderAsync(Guid quotationId, Guid staffUserId, CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<IReadOnlyList<CustomerOptionDto>> GetCustomerOptionsAsync(CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CreateManualOrderAsync(CreateManualOrderRequest request, Guid staffUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderListItemDto>> GetOrdersAsync(Guid currentUserId, bool isStaff, OrderQueryRequest query, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> GetByIdAsync(Guid orderId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> UpdateOrderStatusAsync(Guid orderId, Guid staffUserId, UpdateOrderStatusRequest request, CancellationToken cancellationToken = default);
}

public interface IPdfExportService
{
    byte[] GenerateQuotationPdf(QuotationDetailDto quotation);
    byte[] GenerateOrderSummaryPdf(OrderDetailDto order);
    byte[] GenerateKiranaPdf(KiranaListDetailDto kirana, bool includeFinancials);
    byte[] GenerateCustomerKiranaPdf(CustomerKiranaExportDto customerKirana);
    byte[] GenerateCustomerPaymentReceiptPdf(CustomerPaymentDto payment);
    byte[] GenerateEmployeePaymentReceiptPdf(EmployeePaymentDto payment);
    byte[] GenerateBusinessReportPdf(BusinessReportDto report);
}
