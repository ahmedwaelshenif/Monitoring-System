using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Serialization;

namespace Application.DTOs.ResponseDtos
{
    public class RegistrationResponseDto
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [JsonIgnore]
        public string FaceImagePath { get; set; }

        [JsonIgnore]
        public string IdImagePath { get; set; }

        public string? FaceImageBase64 { get; set; }

        public string? IdImageBase64 { get; set; }

        [Required]
        public RequestStatus status { get; set; } = RequestStatus.Pending;

        [Required]
        [Range(1, 4)]
        public int AcademicYear { get; set; }

        [Required]
        public DateTime SubmittedAt { get; set; }
    }
}
