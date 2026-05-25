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
    public class FilmsController : Controller
    {
        private readonly AppDbContext _context;

        public FilmsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? genreId)
        {
            ViewData["GenreId"] = new SelectList(await _context.Genres.OrderBy(g => g.Name).ToListAsync(), "Id", "Name", genreId);

            var filmsQuery = _context.Films.Include(f => f.Genres).AsQueryable();

            if (genreId.HasValue)
            {
                filmsQuery = filmsQuery.Where(f => f.Genres.Any(g => g.Id == genreId.Value));
            }

            var films = await filmsQuery.OrderBy(f => f.Title).ToListAsync();
            return View(films);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var film = await _context.Films
                .Include(f => f.Genres)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (film == null)
                return NotFound();

            return View(film);
        }


        public IActionResult Create()
        {
            ViewData["Genres"] = new MultiSelectList(_context.Genres.OrderBy(g => g.Name), "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Description,Duration,ImageUrl")] Film film, int[] selectedGenres)
        {
            ModelState.Remove("Sessions");
            ModelState.Remove("Genres");

            if (film.Duration <= 0)
            {
                ModelState.AddModelError("Duration", "“ривал≥сть ф≥льму повинна бути б≥льшою за 0 хвилин.");
            }

            if (ModelState.IsValid)
            {
                film.Genres = new List<Genre>();

                if (selectedGenres != null && selectedGenres.Length > 0)
                {
                    var dbGenres = await _context.Genres
                        .Where(g => selectedGenres.Contains(g.Id))
                        .ToListAsync();

                    foreach (var genre in dbGenres)
                    {
                        film.Genres.Add(genre);
                    }
                }

                _context.Add(film);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["Genres"] = new MultiSelectList(_context.Genres.OrderBy(g => g.Name), "Id", "Name", selectedGenres);
            return View(film);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var film = await _context.Films
                .Include(f => f.Genres)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (film == null)
                return NotFound();

            var selectedIds = film.Genres.Select(g => g.Id).ToArray();
            ViewData["Genres"] = new MultiSelectList(
                _context.Genres.OrderBy(g => g.Name), "Id", "Name", selectedIds);
            return View(film);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Title,Description,Duration,ImageUrl")] Film film,
            int[] selectedGenres)
        {
            if (id != film.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var filmToUpdate = await _context.Films
                        .Include(f => f.Genres)
                        .FirstOrDefaultAsync(f => f.Id == id);

                    if (filmToUpdate == null)
                        return NotFound();

                    filmToUpdate.Title = film.Title;
                    filmToUpdate.Description = film.Description;
                    filmToUpdate.Duration = film.Duration;
                    filmToUpdate.ImageUrl = film.ImageUrl;
                    filmToUpdate.Genres = await _context.Genres
                        .Where(g => selectedGenres.Contains(g.Id))
                        .ToListAsync();

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FilmExists(film.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["Genres"] = new MultiSelectList(
                _context.Genres.OrderBy(g => g.Name), "Id", "Name", selectedGenres);
            return View(film);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var film = await _context.Films
                .Include(f => f.Genres)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (film == null)
                return NotFound();

            return View(film);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var film = await _context.Films.FindAsync(id);
            if (film != null)
                _context.Films.Remove(film);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool FilmExists(int id) =>
            _context.Films.Any(e => e.Id == id);
    }
}
