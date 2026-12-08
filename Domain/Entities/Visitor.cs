using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
namespace Domain.Entities
{
    
    public class Visitor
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

        [Required]
        [Range(1, 4)]
        public int AcademicYear { get; set; }

        public bool Active { get; set; } = true;

        [Required]
        public string FaceImagePath { get; set; }
        [Required]
        public string IdImagePath { get; set; }
        [Required]
        public byte[] EmbeddingData { get; set; }

        [Required]
        public DateTime MembershipStartDate { get; set; }

        [Required]
        public DateTime MembershipEndDate { get; set; }

        public ICollection<Lab> Labs { get; set; } = new List<Lab>();

    }
}
