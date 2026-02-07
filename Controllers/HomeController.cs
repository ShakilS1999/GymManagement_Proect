using GymManagement.Data;
using GymManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace GymManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        // Dashboard with Statistics
        public async Task<IActionResult> Index()
        {
            // Total Members
            var totalMembers = await _context.Members.CountAsync();

            // Total Revenue
            var totalRevenue = await _context.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;

            // Total Trainers
            var totalTrainers = await _context.Trainers.CountAsync();

            // Total Memberships
            var totalMemberships = await _context.Memberships.CountAsync();

            // Recent Members (Last 5)
            var recentMembers = await _context.Members
                .Include(m => m.Membership)
                .Include(m => m.Trainer)
                .OrderByDescending(m => m.JoinDate)
                .Take(5)
                .ToListAsync();

            // Recent Payments (Last 5)
            var recentPayments = await _context.Payments
                .Include(p => p.Member)
                .OrderByDescending(p => p.PaymentDate)
                .Take(5)
                .ToListAsync();

            // Expiring Soon (Next 7 days)
            var today = DateTime.Now;
            var nextWeek = today.AddDays(7);

            var expiringSoon = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.Membership != null)
                .ToListAsync();

            var expiringMembers = expiringSoon
                .Where(m => m.ExpiryDate >= today && m.ExpiryDate <= nextWeek)
                .OrderBy(m => m.ExpiryDate)
                .Take(5)
                .ToList();

            // Already Expired
            var expiredMembers = expiringSoon
                .Where(m => m.ExpiryDate < today)
                .OrderByDescending(m => m.ExpiryDate)
                .Take(5)
                .ToList();

            // Due Payments Count
            var membersWithDues = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.Membership != null)
                .ToListAsync();

            var dueCount = 0;
            decimal totalDueAmount = 0;

            foreach (var member in membersWithDues)
            {
                var totalPaid = await _context.Payments
                    .Where(p => p.MemberId == member.Id)
                    .SumAsync(p => (decimal?)p.AmountPaid) ?? 0;

                var dueAmount = member.Membership.Fee - totalPaid;
                if (dueAmount > 0)
                {
                    dueCount++;
                    totalDueAmount += dueAmount;
                }
            }

            // Membership Distribution
            var membershipDistribution = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.Membership != null)
                .GroupBy(m => m.Membership.Name)
                .Select(g => new MembershipDistribution
                {
                    MembershipName = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            // Pass data to view
            ViewBag.TotalMembers = totalMembers;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalTrainers = totalTrainers;
            ViewBag.TotalMemberships = totalMemberships;
            ViewBag.RecentMembers = recentMembers;
            ViewBag.RecentPayments = recentPayments;
            ViewBag.ExpiringSoon = expiringMembers;
            ViewBag.ExpiredMembers = expiredMembers;
            ViewBag.DueCount = dueCount;
            ViewBag.TotalDueAmount = totalDueAmount;
            ViewBag.MembershipDistribution = membershipDistribution;

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    // Helper class
    public class MembershipDistribution
    {
        public string MembershipName { get; set; }
        public int Count { get; set; }
    }
}