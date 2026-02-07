using GymManagement.Data;
using GymManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Controllers
{
    public class MembershipsController : Controller
    {
        private readonly AppDbContext _context;

        public MembershipsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Membership List (Index)
        public async Task<IActionResult> Index()
        {
            var memberships = await _context.Memberships.ToListAsync();
            return View(memberships);
        }

        // 2. Membership Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership == null) return NotFound();
            return View(membership);
        }

        // 3. Create Membership (GET)
        public IActionResult Create()
        {
            return View();
        }

        // 4. Create Membership (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Fee,DurationInMonths")] Membership membership)
        {
            if (ModelState.IsValid)
            {
                _context.Add(membership);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(membership);
        }

        // 5. Edit Membership (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var membership = await _context.Memberships.FindAsync(id);
            if (membership == null) return NotFound();

            return View(membership);
        }

        // 6. Edit Membership (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Fee,DurationInMonths")] Membership membership)
        {
            if (id != membership.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(membership);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Memberships.Any(e => e.Id == membership.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(membership);
        }

        // 7. Delete Membership (GET)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership == null) return NotFound();
            return View(membership);
        }

        // 8. Delete Membership (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var membership = await _context.Memberships.FindAsync(id);
            if (membership != null)
            {
                _context.Memberships.Remove(membership);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}