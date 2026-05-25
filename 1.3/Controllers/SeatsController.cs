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
    public class SeatsController : Controller
    {
        private readonly AppDbContext _context;

        public SeatsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var seats = await _context.Seats
                .Include(s => s.Hall)
                .OrderBy(s => s.Hall.Name)
                .ThenBy(s => s.Row)
                .ThenBy(s => s.Number)
                .ToListAsync();
            return View(seats);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var seat = await _context.Seats
                .Include(s => s.Hall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (seat == null)
                return NotFound();

            return View(seat);
        }
        public IActionResult Create()
        {
            ViewData["HallId"] = new SelectList(
                _context.Halls.OrderBy(h => h.Name), "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int hallId, int totalSeats, int totalRows)
        {
            if (totalSeats <= 0 || totalRows <= 0)
            {
                ModelState.AddModelError("", "Кількість місць та рядів повинна бути більшою за 0.");
                ViewData["HallId"] = new SelectList(_context.Halls.OrderBy(h => h.Name), "Id", "Name", hallId);
                return View();
            }

            int seatsPerRow = (int)Math.Ceiling((double)totalSeats / totalRows);

            int currentSeatNumber = 1;

            for (int r = 1; r <= totalRows; r++)
            {
                for (int s = 1; s <= seatsPerRow; s++)
                {
                    if (currentSeatNumber > totalSeats) break;

                    var seat = new Seat
                    {
                        HallId = hallId,
                        Row = r,
                        Number = currentSeatNumber // Номер йде по порядку (1, 2, 3...) незалежно від ряду
                    };

                    _context.Seats.Add(seat);
                    currentSeatNumber++;
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var seat = await _context.Seats.FindAsync(id);
            if (seat == null)
                return NotFound();

            ViewData["HallId"] = new SelectList(
                _context.Halls.OrderBy(h => h.Name), "Id", "Name", seat.HallId);
            return View(seat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,HallId,Row,Number")] Seat seat)
        {
            if (id != seat.Id)
                return NotFound();

            if (seat.Row <= 0)
                ModelState.AddModelError("Row", "Номер ряду повинен бути більше 0.");
            if (seat.Number <= 0)
                ModelState.AddModelError("Number", "Номер місця повинен бути більше 0.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(seat);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SeatExists(seat.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["HallId"] = new SelectList(
                _context.Halls.OrderBy(h => h.Name), "Id", "Name", seat.HallId);
            return View(seat);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var seat = await _context.Seats
                .Include(s => s.Hall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (seat == null)
                return NotFound();

            return View(seat);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var seat = await _context.Seats.FindAsync(id);
            if (seat != null)
                _context.Seats.Remove(seat);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SeatExists(int id) =>
            _context.Seats.Any(e => e.Id == id);
    }
}
