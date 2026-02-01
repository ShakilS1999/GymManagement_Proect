using GymManagement.Data;
using GymManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Controllers
{
    public class MembersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public MembersController(AppDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // 1. Member List (Index)
        public async Task<IActionResult> Index()
        {
            var members = await _context.Members
                .Include(m => m.Membership)
                .Include(m => m.Trainer)
                .ToListAsync();
            return View(members);
        }

        // 2. Member Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.Membership)
                .Include(m => m.Trainer)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (member == null) return NotFound();
            return View(member);
        }

        // 3. Add New Member (GET: Create)
        public IActionResult Create()
        {
            ViewData["MembershipId"] = new SelectList(_context.Memberships, "Id", "Name");
            ViewData["TrainerId"] = new SelectList(_context.Trainers.Where(t => t.IsAvailable), "Id", "TrainerName");
            return View();
        }

        // 4. Save New Member (POST: Create)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Member member, IFormFile? photo)
        {
            if (ModelState.IsValid)
            {
                if (photo != null)
                {
                    string folder = "images/members/";
                    string fileName = Guid.NewGuid().ToString() + "_" + photo.FileName;
                    string serverFolder = Path.Combine(_hostEnvironment.WebRootPath, folder);
                    if (!Directory.Exists(serverFolder)) Directory.CreateDirectory(serverFolder);

                    string filePath = Path.Combine(serverFolder, fileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await photo.CopyToAsync(fileStream);
                    }
                    member.PhotoPath = "/" + folder + fileName;
                }

                _context.Add(member);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MembershipId"] = new SelectList(_context.Memberships, "Id", "Name", member.MembershipId);
            ViewData["TrainerId"] = new SelectList(_context.Trainers, "Id", "TrainerName", member.TrainerId);
            return View(member);
        }

        // 5. Edit Member (GET: Edit)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var member = await _context.Members.FindAsync(id);
            if (member == null) return NotFound();

            ViewData["MembershipId"] = new SelectList(_context.Memberships, "Id", "Name", member.MembershipId);
            ViewData["TrainerId"] = new SelectList(_context.Trainers, "Id", "TrainerName", member.TrainerId);
            return View(member);
        }

        // 6. Update Member (POST: Edit) - FIXED
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Member member, IFormFile? photo)
        {
            if (id != member.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Get existing member data from database
                    var existingMember = await _context.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
                    if (existingMember == null) return NotFound();

                    if (photo != null)
                    {
                        // Delete old photo
                        if (!string.IsNullOrEmpty(existingMember.PhotoPath))
                        {
                            var oldPath = Path.Combine(_hostEnvironment.WebRootPath, existingMember.PhotoPath.TrimStart('/'));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        string folder = "images/members/";
                        string fileName = Guid.NewGuid().ToString() + "_" + photo.FileName;
                        string serverFolder = Path.Combine(_hostEnvironment.WebRootPath, folder);
                        string filePath = Path.Combine(serverFolder, fileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await photo.CopyToAsync(fileStream);
                        }
                        member.PhotoPath = "/" + folder + fileName;
                    }
                    else
                    {
                        // Keep old photo if no new photo uploaded
                        member.PhotoPath = existingMember.PhotoPath;
                    }

                    _context.Update(member);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Members.Any(e => e.Id == member.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MembershipId"] = new SelectList(_context.Memberships, "Id", "Name", member.MembershipId);
            ViewData["TrainerId"] = new SelectList(_context.Trainers, "Id", "TrainerName", member.TrainerId);
            return View(member);
        }

        // 7. Delete Member (GET) - ADDED
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.Membership)
                .Include(m => m.Trainer)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (member == null) return NotFound();
            return View(member);
        }

        // 8. Delete Member Confirm (POST) - FIXED
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);
            if (member != null)
            {
                // Delete all payments first
                var payments = _context.Payments.Where(p => p.MemberId == id);
                _context.Payments.RemoveRange(payments);

                // Delete photo
                if (!string.IsNullOrEmpty(member.PhotoPath))
                {
                    var oldPath = Path.Combine(_hostEnvironment.WebRootPath, member.PhotoPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }

                _context.Members.Remove(member);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}