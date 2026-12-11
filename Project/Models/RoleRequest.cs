using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public enum RoleRequestStatus
    {
        [Display(Name = "În așteptare")]
        Pending = 0,

        [Display(Name = "Aprobat")]
        Approved = 1,

        [Display(Name = "Respins")]
        Rejected = 2
    }

    public class RoleRequest
    {
        // DB
        [Key]
        public int Id { get; set; }
        public RoleRequestStatus Status { get; set; } = RoleRequestStatus.Pending;

        // Aici o sa avem si int UserId, cu un atribut "Unique" (care inca nu a fost facut 😔)
        // Ca sa nu se poata trimite mai multe cereri de pe acelasi cont
    }
}
