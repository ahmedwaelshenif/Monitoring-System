using Application.Common.Exceptions;
using Application.Common.Time;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Vml.Office;
using Domain.Entities;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Linq.Expressions;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services
{
    public class EntryLogService : IEntryLogService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageStorage _imageStorage;

        public EntryLogService(IUnitOfWork unitOfWork, IImageStorage imageStorage)
        {
            _unitOfWork = unitOfWork;
            _imageStorage = imageStorage;
        }


        public async Task CreateAsync(EntryLogRequestDto request)
        {
            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(request.LabId);
            if (lab == null)
                throw new KeyNotFoundException("Lab not found");
            if(!lab.Active)
                throw new BusinessRuleException("Lab isn't active");

            await _unitOfWork.Repository<EntryLog>().AddAsync(ToEntity(request));
            await _unitOfWork.SaveChangesAsync();
        }


        public async Task<PagedResponseDto<EntryLogResponseDto>> GetAllAsync(int pageNumber, int pageSize)
        {
            return await SearchAsync(new EntryLogFilterDto { PageNumber = pageNumber, PageSize = pageSize });

        }

        public async Task<int> CountStatus(bool status, DateOnly date, int timezoneOffsetMinutes = 0)
        {
            var startOfDay = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddMinutes(timezoneOffsetMinutes);
            var endOfDay = startOfDay.AddDays(1);

            var targetStatus = status
                ? EntryStatus.Accepted
                : EntryStatus.Rejected;

            return await _unitOfWork.Repository<EntryLog>().CountAsync(
                e => e.Status == targetStatus &&
                     e.EventTime >= startOfDay &&
                     e.EventTime < endOfDay
            );
        }



        public async Task<EntryLogResponseDto?> GetByIdAsync(int id)
        {
            var specification = new EntryLogSpecification(new EntryLogFilterDto { Id = id });
            var log = await _unitOfWork.Repository<EntryLog>()
                .GetProjectedEntityWithSpecAsync(specification, GetlogSelector());

            if (log == null)
                throw new KeyNotFoundException($"Log with id {id} is not found.");

            if (!string.IsNullOrWhiteSpace(log.FaceImagePath))
                log.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(log.FaceImagePath);

            return log;
        }


        public async Task<PagedResponseDto<EntryLogResponseDto>> GetByLabAsync(int LabId,int pageNumber,int pageSize)
        {
            return await SearchAsync(new EntryLogFilterDto { PageNumber = pageNumber, PageSize = pageSize, LabId=LabId});
        
        }
     

        public async Task<PagedResponseDto<EntryLogResponseDto>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, int pageNumber, int pageSize,EntryStatus? status= null)
        {
            fromDate = fromDate.NormalizeToUtc();
            toDate = toDate.NormalizeToUtc();

            if (toDate < fromDate)
                throw new ArgumentException("End date can't be earlier than start date.");

            return await SearchAsync(new EntryLogFilterDto {
                            StartDate = fromDate,
                            EndDate = toDate ,
                            PageNumber = pageNumber,
                            PageSize = pageSize, Status = status 
                        });
        }

        public async Task<PagedResponseDto<EntryLogResponseDto>> SearchAsync(EntryLogFilterDto request)
        {
            var specification = new EntryLogSpecification(request);
            var logs = await _unitOfWork.Repository<EntryLog>().ListAsync(specification, GetlogSelector());
            int totalCount = await _unitOfWork.Repository<EntryLog>().CountAsync(specification);

            foreach (var item in logs)
            {
                if (!string.IsNullOrWhiteSpace(item.FaceImagePath))
                    item.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(item.FaceImagePath);
            }

            return new PagedResponseDto<EntryLogResponseDto>
            {
                Items = logs,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }








        public async Task<byte[]> ExportAttendanceToExcelAsync(DateTime fromDate, DateTime toDate, int? labId = null)
        {
            fromDate = fromDate.NormalizeToUtc();
            toDate = toDate.NormalizeToUtc();

            if (toDate < fromDate)
                throw new ArgumentException ("toDate can't be earlier than fromDate.");

            var spec = new EntryLogSpecification(new EntryLogFilterDto 
            {StartDate =fromDate, EndDate = toDate,LabId= labId }
            );
            var logs = await _unitOfWork.Repository<EntryLog>().ListAsync(spec, ExportAttendanceSelector());


            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Attendance Report");
            // Title & Metadata
            worksheet.Cell(1, 1).Value = "Lab Attendance Report";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Cell(2, 1).Value = $"Range: {fromDate:yyyy-MM-dd HH:mm} to {toDate:yyyy-MM-dd HH:mm} UTC";
            // Headers (Row 4)
            string[] headers = ["#", "Date & Time", "Student ID", "Full Name", "Academic Year", "Lab", "Status"];
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(4, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A"); // Navy blue
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
            // Populate Data (Starting Row 5)
            int row = 5;
            int index = 1;
            foreach (var log in logs)
            {
                worksheet.Cell(row, 1).Value = index++;
                worksheet.Cell(row, 2).Value = log.EventTime.ToString("yyyy-MM-dd HH:mm:ss");
                worksheet.Cell(row, 3).Value = log.MemberId.ToString() ?? "N/A";
                worksheet.Cell(row, 4).Value = log.VisitorName ?? "Unknown";
                worksheet.Cell(row, 6).Value = log.LabName ?? "N/A";
                worksheet.Cell(row, 7).Value = log.Status.ToString();
                // Alternating row styling
                if (row % 2 == 0)
                    worksheet.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                row++;
            }
            // Auto-fit column widths
            worksheet.Columns().AdjustToContents();
            // 3. Save to byte array
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }



        public async Task<LogRotationConfigDto> GetRotationConfigAsync()
        {
            var config = (await _unitOfWork.Repository<LogRotationConfig>().GetAllAsync()).FirstOrDefault()
                         ?? new LogRotationConfig();

            return new LogRotationConfigDto
            {
                IsEnabled = config.IsEnabled,
                RetentionDays = config.RetentionDays,
                RunAtHourUtc = config.RunAtHourUtc,
                LastRunAt = config.LastRunAt
            };
        }

        public async Task UpdateRotationConfigAsync(LogRotationConfigDto dto)
        {
            var config = (await _unitOfWork.Repository<LogRotationConfig>().GetAllAsync()).FirstOrDefault();
            if (config == null)
            {
                config = new LogRotationConfig
                {
                    IsEnabled = dto.IsEnabled,
                    RetentionDays = dto.RetentionDays > 0 ? dto.RetentionDays : 30,
                    RunAtHourUtc = Math.Clamp(dto.RunAtHourUtc, 0, 23)
                };
                await _unitOfWork.Repository<LogRotationConfig>().AddAsync(config);
            }
            else
            {
                config.IsEnabled = dto.IsEnabled;
                config.RetentionDays = dto.RetentionDays > 0 ? dto.RetentionDays : 30; /////////
                config.RunAtHourUtc = Math.Clamp(dto.RunAtHourUtc, 0, 23);
                _unitOfWork.Repository<LogRotationConfig>().Update(config);
            }

            await _unitOfWork.SaveChangesAsync();
        }






        //Helper Methods

        private static Expression<Func<EntryLog, EntryLogResponseDto>> GetlogSelector()
        {
            return a => new EntryLogResponseDto
            {
                Id = a.Id,
                EventTime = a.EventTime,
                LabId = a.LabId,
                LabName = a.Lab.Name,
                VisitorId = a.VisitorId,
                MemberId = a.Visitor.MemberId,
                VisitorName = a.Visitor.FullName,
                Status = a.Status,
                FaceImagePath = a.Visitor == null ? null : a.Visitor.FaceImagePath
            };
        }
        private static Expression<Func<EntryLog, EntryLogResponseDto>> ExportAttendanceSelector()
        {
            return a => new EntryLogResponseDto
            {
                Id = a.Id,
                EventTime = a.EventTime,
                LabId = a.LabId,
                LabName = a.Lab.Name,
                VisitorId = a.VisitorId,
                MemberId = a.Visitor.MemberId,
                VisitorName = a.Visitor.FullName,
            };
        }
        public EntryLog ToEntity(EntryLogRequestDto req)
        {
            return new EntryLog
            {
                EventTime = req.EventTime.NormalizeToUtc(),
                LabId = req.LabId,
                VisitorId = req.VisitorId,
                Status = req.status
            };
        }

    }
}
