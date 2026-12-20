using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Application.DTOs.Quotations;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class PdfExportService : IPdfExportService
{
    static PdfExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateQuotationPdf(QuotationDetailDto q)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("SAI MORYA CATERERS").FontSize(20).Bold().FontColor("#6D1D26");
                        col.Item().Text("Authentic Maharashtrian & Multi-Cuisine Catering").FontSize(9).FontColor("#5F5B5F");
                    });
                    row.ConstantItem(180).AlignRight().Column(col =>
                    {
                        col.Item().Text("QUOTATION").FontSize(16).Bold().FontColor("#E87A1E");
                        col.Item().Text($"No: {q.QuotationNumber} (v{q.Version})").Bold();
                        col.Item().Text($"Date: {q.QuotationDate:dd-MMM-yyyy}");
                        col.Item().Text($"Valid Until: {q.ValidUntilDate:dd-MMM-yyyy}");
                    });
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Prepared For:").Bold().FontColor("#6D1D26");
                            c.Item().Text($"{q.CustomerName} ({q.CustomerCode})");
                            c.Item().Text($"Mobile: {q.CustomerMobile} | Email: {q.CustomerEmail}");
                        });
                        if (!string.IsNullOrWhiteSpace(q.FunctionName))
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("Function:").Bold().FontColor("#6D1D26");
                                c.Item().Text(q.FunctionName);
                                if (!string.IsNullOrWhiteSpace(q.InquiryNumber))
                                    c.Item().Text($"Inquiry: {q.InquiryNumber}");
                            });
                        }
                    });

                    col.Item().PaddingTop(14).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(4);
                            cols.RelativeColumn(1.5f);
                            cols.RelativeColumn(1.5f);
                            cols.RelativeColumn(2);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background("#6D1D26").Padding(6).Text("Description").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(6).AlignRight().Text("Guests").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(6).AlignRight().Text("Rate (₹)").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(6).AlignRight().Text("Amount (₹)").FontColor(Colors.White).Bold();
                        });

                        foreach (var item in q.Items)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(6).Text(item.Description);
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(6).AlignRight().Text(item.GuestCount.ToString());
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(6).AlignRight().Text($"{item.RatePerPerson:N2}");
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(6).AlignRight().Text($"{item.LineTotal:N2}");
                        }
                    });

                    col.Item().PaddingTop(12).AlignRight().Width(240).Column(totals =>
                    {
                        totals.Item().Row(r => { r.RelativeItem().Text("Subtotal:"); r.ConstantItem(90).AlignRight().Text($"₹{q.Subtotal:N2}"); });
                        if (q.AdditionalFoodCharges > 0) totals.Item().Row(r => { r.RelativeItem().Text("Additional Food:"); r.ConstantItem(90).AlignRight().Text($"₹{q.AdditionalFoodCharges:N2}"); });
                        if (q.StaffCharges > 0) totals.Item().Row(r => { r.RelativeItem().Text("Staff Charges:"); r.ConstantItem(90).AlignRight().Text($"₹{q.StaffCharges:N2}"); });
                        if (q.TransportationCharges > 0) totals.Item().Row(r => { r.RelativeItem().Text("Transportation:"); r.ConstantItem(90).AlignRight().Text($"₹{q.TransportationCharges:N2}"); });
                        if (q.EquipmentCharges > 0) totals.Item().Row(r => { r.RelativeItem().Text("Equipment:"); r.ConstantItem(90).AlignRight().Text($"₹{q.EquipmentCharges:N2}"); });
                        if (q.OtherCharges > 0) totals.Item().Row(r => { r.RelativeItem().Text("Other Charges:"); r.ConstantItem(90).AlignRight().Text($"₹{q.OtherCharges:N2}"); });
                        if (q.DiscountAmount > 0) totals.Item().Row(r => { r.RelativeItem().Text("Discount:"); r.ConstantItem(90).AlignRight().Text($"-₹{q.DiscountAmount:N2}"); });
                        if (q.TaxAmount > 0) totals.Item().Row(r => { r.RelativeItem().Text("Tax:"); r.ConstantItem(90).AlignRight().Text($"₹{q.TaxAmount:N2}"); });
                        totals.Item().PaddingTop(4).BorderTop(1).BorderColor("#6D1D26").Row(r =>
                        {
                            r.RelativeItem().Text("Final Amount:").Bold().FontSize(12).FontColor("#6D1D26");
                            r.ConstantItem(90).AlignRight().Text($"₹{q.FinalAmount:N2}").Bold().FontSize(12).FontColor("#6D1D26");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Required Advance:").Bold();
                            r.ConstantItem(90).AlignRight().Text($"₹{q.RequiredAdvanceAmount:N2}").Bold();
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(q.TermsAndConditions))
                    {
                        col.Item().PaddingTop(16).Column(t =>
                        {
                            t.Item().Text("Terms & Conditions:").Bold().FontColor("#6D1D26");
                            t.Item().Text(q.TermsAndConditions).FontSize(9);
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Sai Morya Caterers | Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    public byte[] GenerateOrderSummaryPdf(OrderDetailDto o)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("SAI MORYA CATERERS").FontSize(20).Bold().FontColor("#6D1D26");
                        col.Item().Text("Order Confirmation & Execution Sheet").FontSize(10).FontColor("#E87A1E").Bold();
                    });
                    row.ConstantItem(180).AlignRight().Column(col =>
                    {
                        col.Item().Text($"Order: {o.OrderNumber}").Bold();
                        col.Item().Text($"Status: {o.OrderStatus}");
                        col.Item().Text($"Payment: {o.PaymentStatus}");
                    });
                });

                page.Content().PaddingVertical(14).Column(col =>
                {
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(10).Column(c =>
                    {
                        c.Item().Text($"Function: {o.FunctionName} ({o.FunctionTypeName})").Bold().FontColor("#6D1D26");
                        c.Item().Text($"Dates: {o.FunctionStartDate:dd-MMM-yyyy} to {o.FunctionEndDate:dd-MMM-yyyy} | Expected Guests: {o.ExpectedTotalGuests}");
                        c.Item().Text($"Customer: {o.CustomerName} ({o.CustomerMobile})");
                        c.Item().Text($"Venue: {o.VenueName}, {o.VenueAddress}, {o.VillageOrCity}, {o.District} - {o.PinCode}");
                    });

                    col.Item().PaddingTop(12).Text("Meal Schedules & Menu").Bold().FontSize(12).FontColor("#6D1D26");
                    foreach (var meal in o.MealSchedules)
                    {
                        col.Item().PaddingTop(6).Border(1).BorderColor("#E6DFD5").Padding(8).Column(m =>
                        {
                            m.Item().Text($"{meal.MealDate:dd-MMM-yyyy} — {meal.MealType} ({meal.ExpectedGuests} guests)").Bold();
                            if (!string.IsNullOrWhiteSpace(meal.MenuPackageName))
                                m.Item().Text($"Package: {meal.MenuPackageName}");
                            if (meal.SelectedFoodItemNames.Count > 0)
                                m.Item().Text($"Items: {string.Join(", ", meal.SelectedFoodItemNames)}");
                        });
                    }

                    col.Item().PaddingTop(12).AlignRight().Text($"Total Order Amount: ₹{o.TotalAmount:N2}").Bold().FontSize(12).FontColor("#6D1D26");
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Sai Morya Caterers | Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}
