using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
namespace Domain.Entities
{
    public class Lab
    {
        [Key]
        public int Id { get;set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public int Capacity { get; set; }

        public bool Active { get; set; } = true;
        public ICollection<Visitor> Visitors { get; set; } = new List<Visitor>();
        public ICollection<DashboardAccount> AccessAccounts { get; set; } = new List<DashboardAccount>();
        public ICollection<Camera> Cameras { get; set; } = new List<Camera>();

    }
}
