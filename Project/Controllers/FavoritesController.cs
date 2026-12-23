using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> _userManager;

        public FavoritesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            db = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.MessageType = TempData["messageType"];
            }

            var userId = _userManager.GetUserId(User);

            if (userId is not null)
            {
                ViewBag.FavoriteListingId = await db.Favorites
                                                    .Where(f => f.UserId == userId)
                                                    .Select(f => f.ListingId)
                                                    .ToHashSetAsync();
            }

            var favorites = await db.Favorites.Include(f => f.Listing)
                                                    .ThenInclude(ls => ls!.Category)
                                               .Include(f => f.Listing)
                                                    .ThenInclude(ls => ls!.Reviews)
                                              .Where(f => f.UserId == userId)
                                              .OrderByDescending(f => f.AddedAt)
                                              .ToListAsync();

            return View(favorites);
        }

        [HttpPost]
        public async Task<IActionResult> Toggle(int listingId, string? returnUrl = null)
        {
            IActionResult RedirectBack() =>
                !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                    ? LocalRedirect(returnUrl)
                    : RedirectToAction("Index", "Favorites");

            var userId = _userManager.GetUserId(User);

            var ls = await db.Listings.FindAsync(listingId);
            if (ls is null || ls.ListingStatus != ListingStatus.Approved) return NotFound();

            var f = await db.Favorites
                            .FirstOrDefaultAsync(ff => ff.UserId == userId && ff.ListingId == listingId);
            if (f is null)
            {
                Favorite fav = new Favorite();
                fav.UserId = userId!;
                fav.ListingId = listingId;
                fav.AddedAt = DateTime.Now;
                db.Favorites.Add(fav);
                TempData["toastMessage"] = $"Anunțul {ls.Title} a fost adăugat la favorite.";
            } 
            else
            {
                db.Favorites.Remove(f);
                TempData["toastMessage"] = $"Anunțul {ls.Title} a fost eliminat de la favorite.";
            }

            TempData["toastType"] = "alert-success";
            await db.SaveChangesAsync();

            return RedirectBack();
        }
    }
}
