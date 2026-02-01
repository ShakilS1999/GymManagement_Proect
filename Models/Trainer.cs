using System.ComponentModel.DataAnnotations;

namespace GymManagement.Models
{
    public class Trainer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Trainer name is required")]
        [Display(Name = "Trainer Name")]
        public string TrainerName { get; set; }

        [Required]
        [Display(Name = "Specialty")]
        public string Specialty { get; set; }

        [Display(Name = "Is Available?")]
        public bool IsAvailable { get; set; } = true;

        // One trainer can have many members
        public ICollection<Member>? Members { get; set; }
    }
}