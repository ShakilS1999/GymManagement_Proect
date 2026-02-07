using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace GymManagement.Models
{
    public class Member
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Member name is required")]
        [Display(Name = "Member Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; }

        [Display(Name = "Photo")]
        public string? PhotoPath { get; set; }

        [Display(Name = "Join Date")]
        public DateTime JoinDate { get; set; } = DateTime.Now;

        // Foreign Keys
        [Display(Name = "Membership Package")]
        public int MembershipId { get; set; }

        [JsonIgnore]
        public Membership? Membership { get; set; }

        [Display(Name = "Personal Trainer")]
        public int TrainerId { get; set; }

        [JsonIgnore]
        public Trainer? Trainer { get; set; }

        // Calculated Property: Membership expiry date
        [Display(Name = "Expiry Date")]
        public DateTime ExpiryDate
        {
            get
            {
                if (Membership != null)
                    return JoinDate.AddMonths(Membership.DurationInMonths);
                return JoinDate.AddMonths(1); // Default 1 month
            }
        }
    }
}