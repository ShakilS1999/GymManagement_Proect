using GymManagement.Data;
using GymManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Controllers
{
    public class PaymentsController : Controller
    {
        private readonly AppDbContext _context;

        public PaymentsController(AppDbContext context)
        {
            _context = context;
        }

        // Payment List (Index)
        public async Task<IActionResult> Index()
        {
            var payments = await _context.Payments
                .Include(p => p.Member)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
            return View(payments);
        }

        // Payment Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var payment = await _context.Payments
                .Include(p => p.Member)
                    .ThenInclude(m => m.Membership)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (payment == null) return NotFound();
            return View(payment);
        }

        // New Payment Form (Create)
        public IActionResult Create()
        {
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name");
            return View();
        }

        // Save Payment (POST) - WITH VALIDATIONS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MemberId,AmountPaid,PaymentMethod,PaymentDate")] Payment payment)
        {
            if (ModelState.IsValid)
            {
                // Validation 1: Check if payment already exists on same date
                var existingPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.MemberId == payment.MemberId
                        && p.PaymentDate.Date == payment.PaymentDate.Date);

                if (existingPayment != null)
                {
                    ModelState.AddModelError("",
                        "A payment already exists for this member on this date.");
                    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name", payment.MemberId);
                    return View(payment);
                }

                // Validation 2: Check if amount exceeds membership fee
                var member = await _context.Members
                    .Include(m => m.Membership)
                    .FirstOrDefaultAsync(m => m.Id == payment.MemberId);

                if (member != null && member.Membership != null)
                {
                    var totalPaid = await _context.Payments
                        .Where(p => p.MemberId == payment.MemberId)
                        .SumAsync(p => p.AmountPaid);

                    var totalAfterPayment = totalPaid + payment.AmountPaid;

                    if (totalAfterPayment > member.Membership.Fee)
                    {
                        var remaining = member.Membership.Fee - totalPaid;
                        ModelState.AddModelError("AmountPaid",
                            $"Amount exceeds remaining due. Maximum payable: ৳{remaining}");
                        ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name", payment.MemberId);
                        return View(payment);
                    }
                }

                _context.Add(payment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Payment added successfully!";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name", payment.MemberId);
            return View(payment);
        }

        // Edit Payment (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var payment = await _context.Payments.FindAsync(id);
            if (payment == null) return NotFound();

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name", payment.MemberId);
            return View(payment);
        }

        // Update Payment (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,MemberId,AmountPaid,PaymentMethod,PaymentDate")] Payment payment)
        {
            if (id != payment.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(payment);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Payment updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Payments.Any(e => e.Id == payment.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Name", payment.MemberId);
            return View(payment);
        }

        // Member Payment History - NEW
        public async Task<IActionResult> MemberPayments(int? memberId)
        {
            if (memberId == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.Membership)
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null) return NotFound();

            var payments = await _context.Payments
                .Where(p => p.MemberId == memberId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            var totalPaid = payments.Sum(p => p.AmountPaid);
            var membershipFee = member.Membership?.Fee ?? 0;
            var dueAmount = membershipFee - totalPaid;

            ViewBag.MemberId = memberId;
            ViewBag.MemberName = member.Name;
            ViewBag.MembershipName = member.Membership?.Name ?? "N/A";
            ViewBag.MembershipFee = membershipFee;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.DueAmount = dueAmount > 0 ? dueAmount : 0;
            ViewBag.PaymentStatus = dueAmount > 0 ? "Pending" : "Paid";

            return View(payments);
        }

        // Due Payments List - NEW
        public async Task<IActionResult> DuePayments()
        {
            var members = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.Membership != null)
                .ToListAsync();

            var dueList = new List<MemberPaymentSummary>();

            foreach (var member in members)
            {
                var totalPaid = await _context.Payments
                    .Where(p => p.MemberId == member.Id)
                    .SumAsync(p => p.AmountPaid);

                var dueAmount = member.Membership.Fee - totalPaid;

                if (dueAmount > 0)
                {
                    dueList.Add(new MemberPaymentSummary
                    {
                        MemberId = member.Id,
                        MemberName = member.Name,
                        MembershipName = member.Membership.Name,
                        MembershipFee = member.Membership.Fee,
                        TotalPaid = totalPaid,
                        DueAmount = dueAmount
                    });
                }
            }

            return View(dueList);
        }

        // Payment Summary Report - NEW
        public async Task<IActionResult> PaymentSummary()
        {
            var totalRevenue = await _context.Payments.SumAsync(p => p.AmountPaid);
            var totalPayments = await _context.Payments.CountAsync();
            var totalMembers = await _context.Members.CountAsync();

            // Group by payment method
            var paymentsByMethod = await _context.Payments
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new PaymentMethodSummary
                {
                    PaymentMethod = g.Key,
                    TotalAmount = g.Sum(p => p.AmountPaid),
                    Count = g.Count()
                })
                .ToListAsync();

            // Recent payments
            var recentPayments = await _context.Payments
                .Include(p => p.Member)
                .OrderByDescending(p => p.PaymentDate)
                .Take(10)
                .ToListAsync();

            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalPayments = totalPayments;
            ViewBag.TotalMembers = totalMembers;
            ViewBag.PaymentsByMethod = paymentsByMethod;
            ViewBag.RecentPayments = recentPayments;

            return View();
        }

        // API: Get member fee from database
        [HttpGet]
        public async Task<JsonResult> GetMemberFee(int memberId)
        {
            var member = await _context.Members
                .Include(m => m.Membership)
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member != null && member.Membership != null)
            {
                return Json(member.Membership.Fee);
            }
            return Json(0);
        }

        // API: Get member payment info - NEW
        [HttpGet]
        public async Task<JsonResult> GetMemberPaymentInfo(int memberId)
        {
            var member = await _context.Members
                .Include(m => m.Membership)
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member != null && member.Membership != null)
            {
                var totalPaid = await _context.Payments
                    .Where(p => p.MemberId == memberId)
                    .SumAsync(p => p.AmountPaid);

                var dueAmount = member.Membership.Fee - totalPaid;

                return Json(new
                {
                    membershipFee = member.Membership.Fee,
                    totalPaid = totalPaid,
                    dueAmount = dueAmount > 0 ? dueAmount : 0,
                    isPaid = dueAmount <= 0
                });
            }
            return Json(null);
        }

        // Delete Payment (GET)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var payment = await _context.Payments
                .Include(p => p.Member)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (payment == null) return NotFound();
            return View(payment);
        }

        // Delete Payment Confirm (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment != null)
            {
                _context.Payments.Remove(payment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Payment deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }
    }

    // Helper classes for payment summaries
    public class MemberPaymentSummary
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; }
        public string MembershipName { get; set; }
        public decimal MembershipFee { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal DueAmount { get; set; }
    }

    public class PaymentMethodSummary
    {
        public string PaymentMethod { get; set; }
        public decimal TotalAmount { get; set; }
        public int Count { get; set; }
    }
}