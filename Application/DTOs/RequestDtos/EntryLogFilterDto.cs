using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Application.DTOs.RequestDtos
{
    public class EntryLogFilterDto : PagedRequestDto
    {
        public int? Id { get; set; }

        public int? LabId { get; set; }

        public EntryStatus? Status { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }
        public string? FullName { get; set; }

        public int? MemberId { get; set; }
        public string? Email { get; set; }

        public int? AcademicYear { get; set; }


    }
}
