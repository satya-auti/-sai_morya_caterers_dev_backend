using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Application.DTOs.Quotations;
using SaiMoryaCaterers.Domain.Enums;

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

    public byte[] GenerateKiranaPdf(KiranaListDetailDto k, bool includeFinancials)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("SAI MORYA CATERERS").FontSize(18).Bold().FontColor("#6D1D26");
                        col.Item().Text(includeFinancials ? "Internal Kirana & Costing Sheet" : "Kirana Purchase List").FontSize(10).Bold().FontColor("#E87A1E");
                    });
                    row.ConstantItem(200).AlignRight().Column(col =>
                    {
                        col.Item().Text($"Order: {k.OrderNumber} (v{k.VersionNumber})").Bold();
                        col.Item().Text($"Function Date: {k.FunctionStartDate:dd-MMM-yyyy}");
                        col.Item().Text($"Guests: {k.ExpectedTotalGuests}");
                    });
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(8).Column(c =>
                    {
                        c.Item().Text($"Function: {k.FunctionName} | Customer: {k.CustomerName}").Bold();
                        c.Item().Text($"Venue: {k.VenueLocation}");
                    });

                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1.5f); // Category
                            cols.RelativeColumn(2.5f); // Ingredient
                            cols.RelativeColumn(1.2f); // Req Qty
                            cols.RelativeColumn(1.2f); // Buy Qty
                            cols.RelativeColumn(1f);   // Unit
                            if (includeFinancials)
                            {
                                cols.RelativeColumn(1.2f); // Rate
                                cols.RelativeColumn(1.4f); // Total
                            }
                            cols.RelativeColumn(1.2f); // Status
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background("#6D1D26").Padding(5).Text("Category").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(5).Text("Ingredient").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(5).AlignRight().Text("Req Qty").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(5).AlignRight().Text("Buy Qty").FontColor(Colors.White).Bold();
                            h.Cell().Background("#6D1D26").Padding(5).Text("Unit").FontColor(Colors.White).Bold();
                            if (includeFinancials)
                            {
                                h.Cell().Background("#6D1D26").Padding(5).AlignRight().Text("Rate (₹)").FontColor(Colors.White).Bold();
                                h.Cell().Background("#6D1D26").Padding(5).AlignRight().Text("Est (₹)").FontColor(Colors.White).Bold();
                            }
                            h.Cell().Background("#6D1D26").Padding(5).Text("Status").FontColor(Colors.White).Bold();
                        });

                        foreach (var item in k.Items)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(item.Category.ToString());
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(item.IngredientName);
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"{item.FinalRequiredQuantity:N2}");
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"{item.PurchaseQuantity:N2}").Bold();
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(item.Unit.ToString());
                            if (includeFinancials)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"{item.EstimatedUnitRate:N2}");
                                table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"{item.EstimatedTotalAmount:N2}");
                            }
                            table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(item.PurchaseStatus.ToString());
                        }
                    });

                    if (includeFinancials)
                    {
                        col.Item().PaddingTop(10).AlignRight().Text($"Total Estimated Kirana Cost: ₹{k.TotalEstimatedCost:N2}").Bold().FontSize(11).FontColor("#6D1D26");
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"Sai Morya Caterers | Generated {k.GeneratedAtUtc:dd-MMM-yyyy} | Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    public byte[] GenerateCustomerKiranaPdf(CustomerKiranaExportDto d)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(18);
                page.DefaultTextStyle(x => x.FontSize(8.5f).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(d.CatererName.ToUpperInvariant()).FontSize(15).Bold().FontColor("#6D1D26");
                        col.Item().Text($"Caterer Contact: {d.CatererMobile}  |  Customer Kirana List (ग्राहक किराणा यादी)").FontSize(9).Bold().FontColor("#E87A1E");
                    });
                    row.ConstantItem(155).AlignRight().Column(col =>
                    {
                        col.Item().Text($"Order: {d.OrderNumber}").Bold();
                        col.Item().Text($"Date: {d.FunctionStartDate:dd-MMM-yyyy}");
                        col.Item().Text($"Guests: {d.ExpectedTotalGuests}").Bold();
                    });
                });

                page.Content().PaddingVertical(6).Column(col =>
                {
                    // Compact Customer, Address & Menu Header
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(6).Column(c =>
                    {
                        c.Item().Text($"Function: {d.FunctionName}   |   Customer: {d.CustomerName} ({d.CustomerMobile})").Bold().FontColor("#6D1D26");
                        c.Item().Text($"Address: {d.EventAddress}").FontSize(8);
                        foreach (var meal in d.MealMenus)
                        {
                            var dishList = meal.MenuItems.Count > 0 ? string.Join(", ", meal.MenuItems) : "Standard Menu";
                            c.Item().PaddingTop(1).Text($"Menu ({meal.MealDate:dd-MMM} {meal.MealType} - {meal.ExpectedGuests} Guests): {dishList}").FontSize(8);
                        }
                    });

                    // 2-Column Side-by-Side Bilingual Kirana Table (fits 50-60 items cleanly on 1 A4 page)
                    var items = d.Items;
                    var mid = (int)Math.Ceiling(items.Count / 2.0);
                    var leftItems = items.Take(mid).ToList();
                    var rightItems = items.Skip(mid).ToList();

                    col.Item().PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Element(e => BuildCompactKiranaColumn(e, leftItems, 1));
                        row.ConstantItem(8);
                        row.RelativeItem().Element(e => BuildCompactKiranaColumn(e, rightItems, mid + 1));
                    });
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"{d.CatererName} ({d.CatererMobile}) | Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void BuildCompactKiranaColumn(IContainer container, IReadOnlyList<CustomerKiranaItemDto> items, int startIndex)
    {
        if (items.Count == 0)
        {
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(22);  // #
                cols.RelativeColumn(3f);  // English + Marathi Name
                cols.ConstantColumn(58);  // Qty + Unit
            });

            table.Header(h =>
            {
                h.Cell().Background("#6D1D26").Padding(3).Text("#").FontColor(Colors.White).Bold().FontSize(8);
                h.Cell().Background("#6D1D26").Padding(3).Text("Item (English / मराठी)").FontColor(Colors.White).Bold().FontSize(8);
                h.Cell().Background("#6D1D26").Padding(3).AlignRight().Text("Qty").FontColor(Colors.White).Bold().FontSize(8);
            });

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var bg = i % 2 == 1 ? "#FAF8F5" : "#FFFFFF";
                var label = string.IsNullOrWhiteSpace(item.MarathiName)
                    ? item.IngredientName
                    : $"{item.IngredientName} / {item.MarathiName}";

                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E6DFD5").PaddingVertical(2.5f).PaddingHorizontal(3).Text((startIndex + i).ToString()).FontSize(8);
                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E6DFD5").PaddingVertical(2.5f).PaddingHorizontal(3).Text(label).FontSize(8);
                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E6DFD5").PaddingVertical(2.5f).PaddingHorizontal(3).AlignRight().Text($"{item.Quantity:0.##} {FormatUnit(item.Unit)}").Bold().FontSize(8);
            }
        });
    }

    private static string FormatUnit(MeasurementUnitType unit) => unit switch
    {
        MeasurementUnitType.Kilogram => "kg",
        MeasurementUnitType.Gram => "g",
        MeasurementUnitType.Liter => "ltr",
        MeasurementUnitType.Milliliter => "ml",
        MeasurementUnitType.Piece => "pcs",
        MeasurementUnitType.Packet => "pkt",
        MeasurementUnitType.Box => "box",
        MeasurementUnitType.Bag => "bag",
        MeasurementUnitType.Bottle => "btl",
        MeasurementUnitType.Dozen => "doz",
        _ => unit.ToString()
    };

    public byte[] GenerateCustomerPaymentReceiptPdf(CustomerPaymentDto p)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("SAI MORYA CATERERS").FontSize(16).Bold().FontColor("#6D1D26");
                        c.Item().Text("PAYMENT RECEIPT").FontSize(11).Bold().FontColor("#E87A1E");
                    });
                    row.ConstantItem(150).AlignRight().Column(c =>
                    {
                        c.Item().Text($"Receipt: {p.PaymentReferenceNumber}").Bold();
                        c.Item().Text($"Date: {p.PaymentDateUtc:dd-MMM-yyyy}");
                    });
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(12).Column(c =>
                    {
                        c.Item().Text($"Received From: {p.CustomerName}").Bold();
                        c.Item().Text($"Order Number: {p.OrderNumber}");
                        c.Item().Text($"Payment Type: {p.PaymentType}");
                        c.Item().Text($"Payment Method: {p.PaymentMethod}");
                        if (!string.IsNullOrWhiteSpace(p.TransactionReference))
                            c.Item().Text($"Transaction Ref: {p.TransactionReference}");
                        c.Item().Text($"Status: {p.TransactionStatus}");
                        c.Item().PaddingTop(8).Text($"Amount Received: ₹{p.Amount:N2}").FontSize(14).Bold().FontColor("#6D1D26");
                        if (!string.IsNullOrWhiteSpace(p.Remarks))
                            c.Item().PaddingTop(4).Text($"Remarks: {p.Remarks}").FontSize(9);
                    });
                });

                page.Footer().AlignCenter().Text("Thank you for choosing Sai Morya Caterers!").FontSize(9);
            });
        }).GeneratePdf();
    }

    public byte[] GenerateEmployeePaymentReceiptPdf(EmployeePaymentDto p)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("SAI MORYA CATERERS").FontSize(16).Bold().FontColor("#6D1D26");
                        c.Item().Text("STAFF PAYMENT VOUCHER").FontSize(11).Bold().FontColor("#E87A1E");
                    });
                    row.ConstantItem(150).AlignRight().Column(c =>
                    {
                        c.Item().Text($"Ref: {p.PaymentReferenceNumber}").Bold();
                        c.Item().Text($"Date: {p.PaymentDateUtc:dd-MMM-yyyy}");
                    });
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Item().Border(1).BorderColor("#E6DFD5").Padding(12).Column(c =>
                    {
                        c.Item().Text($"Paid To: {p.RecipientName}").Bold();
                        if (!string.IsNullOrWhiteSpace(p.OrderNumber))
                            c.Item().Text($"Order: {p.OrderNumber}");
                        if (!string.IsNullOrWhiteSpace(p.SalaryPeriod))
                            c.Item().Text($"Salary Period: {p.SalaryPeriod}");
                        c.Item().Text($"Payment Method: {p.PaymentMethod}");
                        c.Item().PaddingTop(6).Text($"Net Payable: ₹{p.NetPayableAmount:N2}");
                        c.Item().Text($"Paid Amount: ₹{p.PaidAmount:N2}").FontSize(13).Bold().FontColor("#6D1D26");
                        c.Item().Text($"Pending Balance: ₹{p.PendingAmount:N2}");
                    });
                });

                page.Footer().AlignCenter().Text("Sai Morya Caterers — Internal Payment Voucher").FontSize(9);
            });
        }).GeneratePdf();
    }

    public byte[] GenerateBusinessReportPdf(BusinessReportDto r)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor("#242124"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("SAI MORYA CATERERS").FontSize(18).Bold().FontColor("#6D1D26");
                        c.Item().Text($"Business & Profit Report ({r.FromDate:dd-MMM-yyyy} to {r.ToDate:dd-MMM-yyyy})").FontSize(10).Bold().FontColor("#E87A1E");
                    });
                    row.ConstantItem(150).AlignRight().Column(c =>
                    {
                        c.Item().Text($"Orders: {r.TotalOrders}").Bold();
                        c.Item().Text($"Net Profit: ₹{r.NetProfit:N2}").Bold().FontColor("#6D1D26");
                    });
                });

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(1.6f);
                        cols.RelativeColumn(2.2f);
                        cols.RelativeColumn(1.8f);
                        cols.RelativeColumn(1.2f);
                        cols.RelativeColumn(1.3f);
                        cols.RelativeColumn(1.3f);
                        cols.RelativeColumn(1.3f);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Background("#6D1D26").Padding(4).Text("Order #").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).Text("Function").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).Text("Customer").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).Text("Date").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).AlignRight().Text("Revenue").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).AlignRight().Text("Expenses").FontColor(Colors.White).Bold();
                        h.Cell().Background("#6D1D26").Padding(4).AlignRight().Text("Profit").FontColor(Colors.White).Bold();
                    });

                    foreach (var row in r.Rows)
                    {
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(row.OrderNumber);
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(row.FunctionName);
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text(row.CustomerName);
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).Text($"{row.FunctionDate:dd-MMM-yy}");
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"₹{row.Revenue:N0}");
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"₹{row.ActualExpenses:N0}");
                        table.Cell().BorderBottom(1).BorderColor("#E6DFD5").Padding(4).AlignRight().Text($"₹{row.Profit:N0}").Bold();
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
}
