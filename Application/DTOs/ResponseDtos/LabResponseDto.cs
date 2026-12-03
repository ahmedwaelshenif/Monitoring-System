using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs.ResponseDtos
{
    public class LabResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Capacity { get; set; }

        public bool active { get; set; }

        public List<VisitorResponseDto>? Visitors { get; set; }
        public List<DashboardAccountResponseDto>? AccessAccounts { get; set; }
    }
}
