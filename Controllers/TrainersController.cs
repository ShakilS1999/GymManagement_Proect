using GymManagement.Data;
using GymManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Controllers
{
    public class TrainersController : Controller
    {
        private readonly AppDbContext _context;

        public TrainersController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Trainers List with Member Count
        public async Task<IActionResult> Index(string searchString)
        {
            var trainers = _context.Trainers.AsQueryable();

            // Search functionality
            if (!string.IsNullOrEmpty(searchString))
            {
                trainers = trainers.Where(t => t.TrainerName.Contains(searchString)
                                            || t.Specialty.Contains(searchString));
                ViewBag.SearchString = searchString;
            }

            var trainerList = await trainers.ToListAsync();

            // Calculate member count for each trainer
            var trainerStats = new List<TrainerStatistics>();
            foreach (var trainer in trainerList)
            {
                var memberCount = await _context.Members
                    .Where(m => m.TrainerId == trainer.Id)
                    .CountAsync();

                trainerStats.Add(new TrainerStatistics
                {
                    Trainer = trainer,
                    MemberCount = memberCount
                });
            }

            return View(trainerStats);
        }

        // 2. Trainer Details with Members List
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var trainer = await _context.Trainers
                .FirstOrDefaultAsync(m => m.Id == id);

            if (trainer == null) return NotFound();

            // Get all members under this trainer
            var members = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.TrainerId == id)
                .ToListAsync();

            ViewBag.Members = members;
            ViewBag.MemberCount = members.Count;

            return View(trainer);
        }

        // 3. Create Trainer (GET)
        public IActionResult Create()
        {
            return View();
        }

        // 4. Create Trainer (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,TrainerName,Specialty,IsAvailable")] Trainer trainer)
        {
            if (ModelState.IsValid)
            {
                // Check for duplicate trainer name
                var existingTrainer = await _context.Trainers
                    .FirstOrDefaultAsync(t => t.TrainerName.ToLower() == trainer.TrainerName.ToLower());

                if (existingTrainer != null)
                {
                    ModelState.AddModelError("TrainerName", "A trainer with this name already exists.");
                    return View(trainer);
                }

                _context.Add(trainer);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Trainer added successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(trainer);
        }

        // 5. Edit Trainer (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var trainer = await _context.Trainers.FindAsync(id);
            if (trainer == null) return NotFound();

            return View(trainer);
        }

        // 6. Edit Trainer (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,TrainerName,Specialty,IsAvailable")] Trainer trainer)
        {
            if (id != trainer.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(trainer);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Trainer updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Trainers.Any(e => e.Id == trainer.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(trainer);
        }

        // 7. Delete Trainer (GET) - WITH VALIDATION
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var trainer = await _context.Trainers
                .FirstOrDefaultAsync(m => m.Id == id);

            if (trainer == null) return NotFound();

            // Check if trainer has any members
            var memberCount = await _context.Members
                .Where(m => m.TrainerId == id)
                .CountAsync();

            ViewBag.MemberCount = memberCount;
            ViewBag.CanDelete = memberCount == 0;

            return View(trainer);
        }

        // 8. Delete Trainer (POST) - WITH VALIDATION
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var trainer = await _context.Trainers.FindAsync(id);

            if (trainer != null)
            {
                // Check if trainer has any members
                var memberCount = await _context.Members
                    .Where(m => m.TrainerId == id)
                    .CountAsync();

                if (memberCount > 0)
                {
                    TempData["ErrorMessage"] = $"Cannot delete trainer. {memberCount} member(s) are assigned to this trainer.";
                    return RedirectToAction(nameof(Delete), new { id = id });
                }

                _context.Trainers.Remove(trainer);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Trainer deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        // 9. Trainer Members List - NEW
        public async Task<IActionResult> TrainerMembers(int? trainerId)
        {
            if (trainerId == null) return NotFound();

            var trainer = await _context.Trainers.FindAsync(trainerId);
            if (trainer == null) return NotFound();

            var members = await _context.Members
                .Include(m => m.Membership)
                .Where(m => m.TrainerId == trainerId)
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewBag.TrainerName = trainer.TrainerName;
            ViewBag.TrainerId = trainerId;

            return View(members);
        }
    }

    // Helper class for trainer statistics
    public class TrainerStatistics
    {
        public Trainer Trainer { get; set; }
        public int MemberCount { get; set; }
    }
}