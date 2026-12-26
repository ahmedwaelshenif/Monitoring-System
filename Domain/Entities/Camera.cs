using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Domain.Entities
{
    public class Camera
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        
        public string FrigateName { get; set; }

        [Required]
        public string RtspUrl { get; set; }

        [Required]
        public int Channel { get; set; }

        [Required]
        public string EncryptedPassword { get; set; }

        public bool UseTcp { get; set; } = true; 
        public bool IsActive { get; set; } = true;

        public int LabId { get; set; }
        public Lab Lab { get; set; } = null!;
    }
}
