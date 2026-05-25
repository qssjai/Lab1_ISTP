using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CinemaApp.Data;
using CinemaApp.Models;

namespace CinemaApp.Controllers
{
    public class BookingsController : Controller
    {
        private readonly AppDbContext _context;

        public BookingsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Session).ThenInclude(s => s.Film)
                .Include(b => b.Session).ThenInclude(s => s.Hall)
                .Include(b => b.Seat)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
            return View(bookings);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Session).ThenInclude(s => s.Film)
                .Include(b => b.Session).ThenInclude(s => s.Hall)
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }

        public IActionResult Create()
        {
            PopulateDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,UserId,SessionId,SeatId")] Booking booking)
        {
            ModelState.Remove("User");
            ModelState.Remove("Session");
            ModelState.Remove("Seat");

            booking.CreatedAt = DateTime.Now;
            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                _context.Add(booking);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            var users = _context.Users
                .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.LastName + " " + u.FirstName + " (" + u.Email + ")" });

            var sessions = _context.Sessions
                .Include(s => s.Film).Include(s => s.Hall)
                .OrderBy(s => s.StartTime)
                .Select(s => new { s.Id, Display = s.Film.Title + " | " + s.Hall.Name + " | " + s.StartTime.ToString("dd.MM.yyyy HH:mm") });

            var seats = _context.Seats
                .Include(s => s.Hall)
                .OrderBy(s => s.Hall.Name).ThenBy(s => s.Row).ThenBy(s => s.Number)
                .Select(s => new { s.Id, Display = s.Hall.Name + " | Ряд " + s.Row + ", Місце " + s.Number });

            ViewData["UserId"] = new SelectList(users, "Id", "FullName", booking.UserId);
            ViewData["SessionId"] = new SelectList(sessions, "Id", "Display", booking.SessionId);
            ViewData["SeatId"] = new SelectList(seats, "Id", "Display", booking.SeatId);

            return View(booking);
        }
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound();

            PopulateDropdowns(booking.UserId, booking.SessionId, booking.SeatId);
            return View(booking);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,UserId,SessionId,SeatId,CreatedAt")] Booking booking)
        {
            if (id != booking.Id)
                return NotFound();

            bool duplicate = await _context.Bookings
                .AnyAsync(b => b.SessionId == booking.SessionId
                            && b.SeatId == booking.SeatId
                            && b.Id != booking.Id);
            if (duplicate)
                ModelState.AddModelError(string.Empty, "Це місце вже заброньоване на даний сеанс.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(booking);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingExists(booking.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            PopulateDropdowns(booking.UserId, booking.SessionId, booking.SeatId);
            return View(booking);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Session).ThenInclude(s => s.Film)
                .Include(b => b.Session).ThenInclude(s => s.Hall)
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking != null)
                _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BookingExists(int id) =>
            _context.Bookings.Any(e => e.Id == id);

        private void PopulateDropdowns(int userId = 0, int sessionId = 0, int seatId = 0)
        {
            var users = _context.Users
                .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.LastName + " " + u.FirstName + " (" + u.Email + ")" });

            var sessions = _context.Sessions
                .Include(s => s.Film)
                .Include(s => s.Hall)
                .OrderBy(s => s.StartTime)
                .Select(s => new { s.Id, Display = s.Film.Title + " | " + s.Hall.Name + " | " + s.StartTime.ToString("dd.MM.yyyy HH:mm") });

            // відображення місць у форматі "Зал | Ряд X, Місце Y"
            var seats = _context.Seats
                .Include(s => s.Hall)
                .OrderBy(s => s.Hall.Name).ThenBy(s => s.Row).ThenBy(s => s.Number)
                .Select(s => new { s.Id, Display = s.Hall.Name + " | Ряд " + s.Row + ", Місце " + s.Number });

            ViewData["UserId"] = new SelectList(users.ToList(), "Id", "FullName", userId);
            ViewData["SessionId"] = new SelectList(sessions.ToList(), "Id", "Display", sessionId);
            ViewData["SeatId"] = new SelectList(seats.ToList(), "Id", "Display", seatId);
        }
    }
}
