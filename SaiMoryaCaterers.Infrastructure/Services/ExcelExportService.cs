using ClosedXML.Excel;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Kirana;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class ExcelExportService : IExcelExportService
{
    public byte[] GenerateKiranaExcel(KiranaListDetailDto kirana, bool includeFinancials)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Kirana List");

        ws.Cell(1, 1).Value = "Sai Morya Caterers — Kirana List";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        ws.Cell(2, 1).Value = $"Order: {kirana.OrderNumber} | Function: {kirana.FunctionName} | Date: {kirana.FunctionStartDate:dd-MMM-yyyy} | Guests: {kirana.ExpectedTotalGuests}";

        var headers = includeFinancials
            ? new[] { "Category", "Ingredient", "Marathi Name", "Calculated Qty", "Additional Qty", "Final Qty", "Available Stock", "Purchase Qty", "Unit", "Est. Rate (₹)", "Est. Total (₹)", "Status", "Remarks" }
            : new[] { "Category", "Ingredient", "Marathi Name", "Final Qty", "Available Stock", "Purchase Qty", "Unit", "Status", "Remarks" };

        for (var col = 0; col < headers.Length; col++)
        {
            var cell = ws.Cell(4, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#6D1D26");
            cell.Style.Font.FontColor = XLColor.White;
        }

        var row = 5;
        foreach (var item in kirana.Items)
        {
            if (includeFinancials)
            {
                ws.Cell(row, 1).Value = item.Category.ToString();
                ws.Cell(row, 2).Value = item.IngredientName;
                ws.Cell(row, 3).Value = item.MarathiName ?? "";
                ws.Cell(row, 4).Value = item.CalculatedQuantity;
                ws.Cell(row, 5).Value = item.AdditionalQuantity;
                ws.Cell(row, 6).Value = item.FinalRequiredQuantity;
                ws.Cell(row, 7).Value = item.AvailableStock;
                ws.Cell(row, 8).Value = item.PurchaseQuantity;
                ws.Cell(row, 9).Value = item.Unit.ToString();
                ws.Cell(row, 10).Value = item.EstimatedUnitRate;
                ws.Cell(row, 11).Value = item.EstimatedTotalAmount;
                ws.Cell(row, 12).Value = item.PurchaseStatus.ToString();
                ws.Cell(row, 13).Value = item.Remarks ?? "";
            }
            else
            {
                ws.Cell(row, 1).Value = item.Category.ToString();
                ws.Cell(row, 2).Value = item.IngredientName;
                ws.Cell(row, 3).Value = item.MarathiName ?? "";
                ws.Cell(row, 4).Value = item.FinalRequiredQuantity;
                ws.Cell(row, 5).Value = item.AvailableStock;
                ws.Cell(row, 6).Value = item.PurchaseQuantity;
                ws.Cell(row, 7).Value = item.Unit.ToString();
                ws.Cell(row, 8).Value = item.PurchaseStatus.ToString();
                ws.Cell(row, 9).Value = item.Remarks ?? "";
            }
            row++;
        }

        if (includeFinancials)
        {
            ws.Cell(row + 1, 10).Value = "Total Est. Cost:";
            ws.Cell(row + 1, 10).Style.Font.Bold = true;
            ws.Cell(row + 1, 11).Value = kirana.TotalEstimatedCost;
            ws.Cell(row + 1, 11).Style.Font.Bold = true;
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
