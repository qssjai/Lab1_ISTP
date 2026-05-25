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
    public class SessionsController : Controller
    {
        private readonly AppDbContext _context;

        public SessionsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Sessions
        public async Task<IActionResult> Index()
        {
            var sessions = await _context.Sessions
                .Include(s => s.Film)
                .Include(s => s.Hall)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            // ВИПРАВЛЕННЯ #1: заголовок сторінки — передаємо через ViewData
            ViewData["Title"] = "Розклад сеансів";

            return View(sessions);
        }

        // GET: Sessions/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var session = await _context.Sessions
                .Include(s => s.Film)
                .Include(s => s.Hall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (session == null)
                return NotFound();

            return View(session);
        }

        // GET: Sessions/Create
        public IActionResult Create()
        {
            PopulateDropdowns();
            return View();
        }

        // POST: Sessions/Create
        // ВИПРАВЛЕННЯ #2: прибрали зайву перевірку ModelState до валідації,
        // яка блокувала збереження. Перевірка залу залишається, але тепер
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FilmId,HallId,StartTime")] Session session)
        {
            // Очищаємо навігаційні поля від суворої валідації .NET
            ModelState.Remove("Film");
            ModelState.Remove("Hall");

            if (!await IsHallAvailableAsync(session.HallId, session.StartTime, excludeId: null))
                ModelState.AddModelError(string.Empty, "Зал вже зайнятий на цей час.");

            if (ModelState.IsValid)
            {
                _context.Add(session);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateDropdowns(session.FilmId, session.HallId);
            return View(session);
        }

        // GET: Sessions/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var session = await _context.Sessions.FindAsync(id);
            if (session == null)
                return NotFound();

            PopulateDropdowns(session.FilmId, session.HallId);
            return View(session);
        }

        // POST: Sessions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FilmId,HallId,StartTime")] Session session)
        {
            if (id != session.Id)
                return NotFound();

            if (!await IsHallAvailableAsync(session.HallId, session.StartTime, excludeId: id))
                ModelState.AddModelError(string.Empty, "Зал вже зайнятий на цей час. Оберіть інший час або зал.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(session);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SessionExists(session.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            PopulateDropdowns(session.FilmId, session.HallId);
            return View(session);
        }

        // GET: Sessions/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var session = await _context.Sessions
                .Include(s => s.Film)
                .Include(s => s.Hall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (session == null)
                return NotFound();

            return View(session);
        }

        // POST: Sessions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var session = await _context.Sessions.FindAsync(id);
            if (session != null)
                _context.Sessions.Remove(session);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SessionExists(int id) =>
            _context.Sessions.Any(e => e.Id == id);

        private async Task<bool> IsHallAvailableAsync(int hallId, DateTime startTime, int? excludeId)
        {
            return !await _context.Sessions
                .AnyAsync(s => s.HallId == hallId
                            && s.StartTime == startTime
                            && (excludeId == null || s.Id != excludeId));
        }

        private void PopulateDropdowns(int filmId = 0, int hallId = 0)
        {
            ViewData["FilmId"] = new SelectList(
                _context.Films.OrderBy(f => f.Title),
                "Id", "Title", filmId);

            ViewData["HallId"] = new SelectList(
                _context.Halls.OrderBy(h => h.Name),
                "Id", "Name", hallId);
        }
    }
}
