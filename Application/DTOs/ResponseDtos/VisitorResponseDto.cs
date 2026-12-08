using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Serialization;

namespace Application.DTOs.ResponseDtos
{
    public class VisitorResponseDto
    {
        public int? Id { get; set; }

        public int? MemberId { get; set; }

        public string? FullName { get; set; }

        public string ?Email { get; set; }

        public bool ?Active { get; set; }
        
        [Range(1, 4)]
        public int ?AcademicYear { get; set; }

        [JsonIgnore]
        public string ?FaceImagePath { get; set; }

        [JsonIgnore]
        public string ?IdImagePath { get; set; }

        public string? FaceImageBase64 { get; set; }

        public string? IdImageBase64 { get; set; }

        public DateTime? MembershipStartDate { get; set; }
        public DateTime? MembershipEndDate { get; set; }
    }
}
