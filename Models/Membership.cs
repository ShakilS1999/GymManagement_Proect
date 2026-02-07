using System.ComponentModel.DataAnnotations;

namespace GymManagement.Models
{
    public class Membership
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Membership name is required")]
        [Display(Name = "Package Name")]
        public string Name { get; set; } // e.g.: Gold, Silver, Monthly

        [Range(1, 100000)]
        [Display(Name = "Fee (Amount)")]
        public decimal Fee { get; set; }

        [Range(1, 48)]
        [Display(Name = "Duration (Months)")]
        public int DurationInMonths { get; set; }

        // Navigation Property
        public ICollection<Member>? Members { get; set; }
    }
}