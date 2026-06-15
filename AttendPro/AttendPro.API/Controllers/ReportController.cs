using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AttendPro.API.Data;
using AttendPro.Shared;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace AttendPro.API.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly AttendProDbContext _context;

        public ReportController(AttendProDbContext context)
        {
            _context = context;
        }

        private async Task<List<AttendanceDto>> GetFilteredAttendances(
            string? employeeName, string? department, DateTime? startDate, DateTime? endDate, string? status)
        {
            var query = _context.Attendances
                .Include(a => a.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(employeeName))
            {
                query = query.Where(a => a.User != null && a.User.Name.Contains(employeeName));
            }

            if (!string.IsNullOrEmpty(department))
            {
                query = query.Where(a => a.User != null && a.User.Department == department);
            }

            if (startDate.HasValue)
            {
                query = query.Where(a => a.Date >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                query = query.Where(a => a.Date <= endDate.Value.Date);
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(a => a.AttendanceStatus == status);
            }

            return await query
                .OrderByDescending(a => a.Date)
                .Select(a => new AttendanceDto
                {
                    AttendanceId = a.AttendanceId,
                    UserId = a.UserId,
                    EmployeeName = a.User != null ? a.User.Name : "Unknown",
                    EmployeeId = a.User != null ? a.User.EmployeeId : "",
                    Department = a.User != null ? a.User.Department : "",
                    Date = a.Date,
                    CheckInTime = a.CheckInTime,
                    CheckOutTime = a.CheckOutTime,
                    WorkingHours = a.WorkingHours,
                    AttendanceStatus = a.AttendanceStatus,
                    IsLateEntry = a.IsLateEntry,
                    IsEarlyExit = a.IsEarlyExit
                })
                .ToListAsync();
        }

        [HttpGet("export/excel")]
        public async Task<IActionResult> ExportExcel(
            [FromQuery] string? employeeName,
            [FromQuery] string? department,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? status)
        {
            try
            {
                var list = await GetFilteredAttendances(employeeName, department, startDate, endDate, status);

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Attendance Logs");

                    // Title block
                    worksheet.Cell(1, 1).Value = "AttendPro - Attendance Report";
                    worksheet.Cell(1, 1).Style.Font.Bold = true;
                    worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                    worksheet.Range(1, 1, 1, 9).Merge();

                    worksheet.Cell(2, 1).Value = $"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                    worksheet.Cell(2, 1).Style.Font.Italic = true;
                    worksheet.Range(2, 1, 2, 9).Merge();

                    // Table headers
                    var headers = new string[] { "Date", "Employee ID", "Employee Name", "Department", "Check-In", "Check-Out", "Working Hours", "Status", "Flags" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var cell = worksheet.Cell(4, i + 1);
                        cell.Value = headers[i];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#3B82F6"); // Blue header
                        cell.Style.Font.FontColor = XLColor.White;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }

                    // Data rows
                    int row = 5;
                    foreach (var item in list)
                    {
                        worksheet.Cell(row, 1).Value = item.Date.ToString("yyyy-MM-dd");
                        worksheet.Cell(row, 2).Value = item.EmployeeId;
                        worksheet.Cell(row, 3).Value = item.EmployeeName;
                        worksheet.Cell(row, 4).Value = item.Department;
                        worksheet.Cell(row, 5).Value = item.CheckInTime?.ToString("HH:mm:ss") ?? "-";
                        worksheet.Cell(row, 6).Value = item.CheckOutTime?.ToString("HH:mm:ss") ?? "-";
                        worksheet.Cell(row, 7).Value = item.WorkingHours;
                        worksheet.Cell(row, 8).Value = item.AttendanceStatus;

                        var flags = new List<string>();
                        if (item.IsLateEntry) flags.Add("Late Entry");
                        if (item.IsEarlyExit) flags.Add("Early Exit");
                        worksheet.Cell(row, 9).Value = flags.Count > 0 ? string.Join(", ", flags) : "Normal";

                        // Apply styling per row
                        for (int col = 1; col <= 9; col++)
                        {
                            var cell = worksheet.Cell(row, col);
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            cell.Style.Border.OutsideBorderColor = XLColor.LightGray;
                        }

                        // Colors for status
                        if (item.AttendanceStatus == "Present")
                            worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.DarkGreen;
                        else if (item.AttendanceStatus == "Late")
                            worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.Orange;
                        else if (item.AttendanceStatus == "Early Exit")
                            worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.DarkCyan;
                        else if (item.AttendanceStatus == "On Leave")
                            worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.Blue;
                        else
                            worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.Red;

                        row++;
                    }

                    worksheet.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"AttendPro_Report_{DateTime.Today:yyyyMMdd}.xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("export/pdf")]
        public async Task<IActionResult> ExportPdf(
            [FromQuery] string? employeeName,
            [FromQuery] string? department,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? status)
        {
            try
            {
                var list = await GetFilteredAttendances(employeeName, department, startDate, endDate, status);

                // Create PDF Document
                var document = new PdfDocument();
                document.Info.Title = "AttendPro - Attendance Report";

                var fontTitle = new XFont("Arial", 16, XFontStyleEx.Bold);
                var fontSubtitle = new XFont("Arial", 10, XFontStyleEx.Italic);
                var fontHeader = new XFont("Arial", 9, XFontStyleEx.Bold);
                var fontBody = new XFont("Arial", 8, XFontStyleEx.Regular);

                int itemsPerPage = 25;
                int totalItems = list.Count;
                int pageCount = (int)Math.Ceiling((double)totalItems / itemsPerPage);
                if (pageCount == 0) pageCount = 1;

                for (int pageIdx = 0; pageIdx < pageCount; pageIdx++)
                {
                    var page = document.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    var gfx = XGraphics.FromPdfPage(page);

                    // Margins & Dimensions
                    double margin = 40;
                    double width = page.Width.Point - (margin * 2);
                    double y = margin;

                    // Title Header (only on page 1)
                    if (pageIdx == 0)
                    {
                        gfx.DrawString("AttendPro - Employee Attendance Report", fontTitle, XBrushes.Navy, new XPoint(margin, y));
                        y += 22;
                        gfx.DrawString($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Total Logs: {totalItems}", fontSubtitle, XBrushes.Gray, new XPoint(margin, y));
                        y += 30;
                    }
                    else
                    {
                        gfx.DrawString("AttendPro - Employee Attendance Report (Continued)", fontSubtitle, XBrushes.Navy, new XPoint(margin, y));
                        y += 20;
                    }

                    // Table Columns Setup
                    // Total width A4 is ~595. Margins = 80 total. Remaining width = 515.
                    double colDate = 70;
                    double colId = 55;
                    double colName = 110;
                    double colDept = 75;
                    double colIn = 50;
                    double colOut = 50;
                    double colHours = 50;
                    double colStatus = 55;

                    double[] xPositions = {
                        margin,
                        margin + colDate,
                        margin + colDate + colId,
                        margin + colDate + colId + colName,
                        margin + colDate + colId + colName + colDept,
                        margin + colDate + colId + colName + colDept + colIn,
                        margin + colDate + colId + colName + colDept + colIn + colOut,
                        margin + colDate + colId + colName + colDept + colIn + colOut + colHours
                    };

                    // Draw headers
                    gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(59, 130, 246)), margin, y, width, 20); // Blue header

                    string[] headers = { "Date", "Emp ID", "Name", "Department", "Check-in", "Check-out", "Hours", "Status" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var rect = new XRect(xPositions[i], y, (i == headers.Length - 1 ? (margin + width - xPositions[i]) : (xPositions[i + 1] - xPositions[i])), 20);
                        gfx.DrawString(headers[i], fontHeader, XBrushes.White, rect, XStringFormats.Center);
                    }

                    y += 20;

                    // Draw Data Rows
                    int startIndex = pageIdx * itemsPerPage;
                    int endIndex = Math.Min(startIndex + itemsPerPage, totalItems);

                    for (int row = startIndex; row < endIndex; row++)
                    {
                        var item = list[row];

                        // Draw background striping
                        if (row % 2 == 0)
                        {
                            gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(243, 244, 246)), margin, y, width, 18);
                        }

                        // Date
                        gfx.DrawString(item.Date.ToString("yyyy-MM-dd"), fontBody, XBrushes.Black, new XRect(xPositions[0], y, colDate, 18), XStringFormats.Center);
                        // Emp ID
                        gfx.DrawString(item.EmployeeId, fontBody, XBrushes.Black, new XRect(xPositions[1], y, colId, 18), XStringFormats.Center);
                        // Name
                        gfx.DrawString(item.EmployeeName, fontBody, XBrushes.Black, new XRect(xPositions[2] + 4, y, colName - 4, 18), XStringFormats.CenterLeft);
                        // Department
                        gfx.DrawString(item.Department, fontBody, XBrushes.Black, new XRect(xPositions[3] + 4, y, colDept - 4, 18), XStringFormats.CenterLeft);
                        // In
                        gfx.DrawString(item.CheckInTime?.ToString("HH:mm") ?? "-", fontBody, XBrushes.Black, new XRect(xPositions[4], y, colIn, 18), XStringFormats.Center);
                        // Out
                        gfx.DrawString(item.CheckOutTime?.ToString("HH:mm") ?? "-", fontBody, XBrushes.Black, new XRect(xPositions[5], y, colOut, 18), XStringFormats.Center);
                        // Hours
                        gfx.DrawString(item.WorkingHours.ToString("0.00"), fontBody, XBrushes.Black, new XRect(xPositions[6], y, colHours, 18), XStringFormats.Center);
                        
                        // Status color
                        var brushStatus = XBrushes.Black;
                        if (item.AttendanceStatus == "Present") brushStatus = XBrushes.DarkGreen;
                        else if (item.AttendanceStatus == "Late") brushStatus = XBrushes.OrangeRed;
                        else if (item.AttendanceStatus == "Early Exit") brushStatus = XBrushes.DarkCyan;
                        else if (item.AttendanceStatus == "On Leave") brushStatus = XBrushes.Blue;
                        else brushStatus = XBrushes.Red;

                        gfx.DrawString(item.AttendanceStatus, fontBody, brushStatus, new XRect(xPositions[7], y, colStatus, 18), XStringFormats.Center);

                        // Draw lines
                        gfx.DrawLine(new XPen(XColor.FromArgb(229, 231, 235), 0.5), margin, y + 18, margin + width, y + 18);

                        y += 18;
                    }

                    // Footer page numbering
                    gfx.DrawString($"Page {pageIdx + 1} of {pageCount}", fontSubtitle, XBrushes.Gray, new XRect(margin, page.Height.Point - margin + 10, width, 15), XStringFormats.Center);
                }

                using (var stream = new MemoryStream())
                {
                    document.Save(stream, false);
                    var content = stream.ToArray();
                    return File(content, "application/pdf", $"AttendPro_Report_{DateTime.Today:yyyyMMdd}.pdf");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
