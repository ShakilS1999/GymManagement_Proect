using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GymManagement.Models
{
    public class Payment
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Select Member")]
        public int MemberId { get; set; }

        [JsonIgnore]
        public Member? Member { get; set; }

        [Required]
        [Display(Name = "Amount Paid")]
        [Range(1, 100000)]
        public decimal AmountPaid { get; set; }

        [Display(Name = "Payment Date")]
        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Please select payment method")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } // Cash, Card, Bkash
    }
}