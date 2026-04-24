using ClosedXML.Excel;

namespace HangfireStudy.Api.Features.Reports;

/// <summary>Linha fake do relatório. Serve apenas para demonstrar geração de planilha.</summary>
public sealed record ReportRow(int Id, string Name, decimal Value, DateTime CreatedAt);

/// <summary>
/// Gera a planilha .xlsx em memória. Extraído em classe separada para facilitar
/// substituição por outra estratégia (template, CSV, PDF) sem tocar no worker.
/// </summary>
public sealed class ReportGenerator
{
    /// <summary>
    /// Gera a planilha e escreve num <see cref="MemoryStream"/> resetado.
    /// O chamador deve dispor o stream.
    /// </summary>
    public MemoryStream Generate(IEnumerable<ReportRow> rows, string sheetName = "Report")
    {
        var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(sheetName);

        sheet.Cell(1, 1).Value = "Id";
        sheet.Cell(1, 2).Value = "Name";
        sheet.Cell(1, 3).Value = "Value";
        sheet.Cell(1, 4).Value = "CreatedAt";
        sheet.Row(1).Style.Font.Bold = true;

        var row = 2;
        foreach (var r in rows)
        {
            sheet.Cell(row, 1).Value = r.Id;
            sheet.Cell(row, 2).Value = r.Name;
            sheet.Cell(row, 3).Value = r.Value;
            sheet.Cell(row, 4).Value = r.CreatedAt;
            row++;
        }

        sheet.Columns().AdjustToContents();

        var ms = new MemoryStream();
        workbook.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }
}
