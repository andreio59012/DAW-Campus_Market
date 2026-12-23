using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class CartItemsController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartItemsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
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
                ViewBag.FavoriteListingIds = await db.Favorites
                                                    .Where(f => f.UserId == userId)
                                                    .Select(f => f.ListingId)
                                                    .ToHashSetAsync();
            }

            var cartItems = await db.CartItems.Include(ci => ci.Listing)
                                                .ThenInclude(ls => ls!.Category)
                                              .Where(ci => ci.UserId == userId)
                                              .OrderByDescending(ci => ci.AddedAt)
                                              .ToListAsync();

            return View(cartItems);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int listingId, string? returnUrl = null)
        {
            IActionResult RedirectBack() =>
                !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                    ? LocalRedirect(returnUrl)
                    : RedirectToAction("Show", "Listings", new { id = listingId });

            var userId = _userManager.GetUserId(User);

            var ls = await db.Listings.FindAsync(listingId);
            if (ls is null) return NotFound();

            if (userId == ls.UserId)
            {
                TempData["toastMessage"] = "Nu îți poți adăuga propriul produs în coș.";
                TempData["toastType"] = "alert-danger";
                return RedirectBack();
            }

            if (ls.ListingStatus != ListingStatus.Approved)
            {
                TempData["toastMessage"] = "Nu poți adăuga un produs neaprobat în coș.";
                TempData["toastType"] = "alert-danger";
                return RedirectBack();
            }

            if (ls.Stock <= 0)
            {
                TempData["toastMessage"] = "Produsul nu mai este disponibil.";
                TempData["toastType"] = "alert-danger";
                return RedirectBack();
            }

            var itemInCart = await db.CartItems.FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ListingId == listingId);
            int currentInCart = itemInCart?.Quantity ?? 0;

            if (currentInCart + 1 > ls.Stock)
            {
                TempData["toastMessage"] = $"Este depășit stocul de {ls.Stock} {(ls.Stock == 1 ? "bucată" : "bucăți")}.";
                TempData["toastType"] = "alert-danger";
                return RedirectBack();
            }

            if (itemInCart is not null)
            {
                itemInCart.Quantity = currentInCart + 1;
            }
            else
            {
                CartItem ci = new CartItem();
                ci.UserId = userId!;
                ci.ListingId = listingId;
                ci.Quantity = currentInCart + 1;
                ci.AddedAt = DateTime.Now;
                db.CartItems.Add(ci);
            }

            await db.SaveChangesAsync();
            TempData["toastMessage"] = $"Produsul {ls.Title} a fost adăugat în coș.";
            TempData["toastType"] = "alert-success";
            return RedirectBack();
        }
        [HttpPost]
        public async Task<IActionResult> Increment(int listingId)
        {
            var userId = _userManager.GetUserId(User);
            CartItem? ci = await db.CartItems
                                    .Include(c => c.Listing)
                                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ListingId == listingId);

            if (ci is null || ci.Listing is null) return NotFound();

            if (ci.Listing.ListingStatus != ListingStatus.Approved)
            {
                TempData["toastMessage"] = "Nu poți avea un produs neaprobat în coș.";
                TempData["toastType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            if (ci.Quantity + 1 > ci.Listing.Stock)
            {
                TempData["toastMessage"] = $"Este depășit stocul de {ci.Listing.Stock} {(ci.Listing.Stock == 1 ? "bucată" : "bucăți")}.";
                TempData["toastType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            ci.Quantity += 1;
            await db.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Decrement(int listingId)
        {
            var userId = _userManager.GetUserId(User);
            CartItem? ci = await db.CartItems
                                    .Include(c => c.Listing)
                                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ListingId == listingId);

            if (ci is null || ci.Listing is null) return NotFound();

            if (ci.Listing.ListingStatus != ListingStatus.Approved)
            {
                TempData["toastMessage"] = "Nu poți avea un produs neaprobat în coș.";
                TempData["toastType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            if (ci.Quantity - 1 <= 0)
            {
                db.CartItems.Remove(ci);
                await db.SaveChangesAsync();
                TempData["toastMessage"] = $"Produsul {ci.Listing.Title} a fost eliminat din coș.";
                TempData["toastType"] = "alert-success";
                return RedirectToAction("Index");
            }

            ci.Quantity -= 1;
            await db.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int listingId)
        {
            var userId = _userManager.GetUserId(User);
            CartItem? ci = await db.CartItems
                                    .Include(c => c.Listing)
                                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ListingId == listingId);

            if (ci is null || ci.Listing is null) return NotFound();

            db.CartItems.Remove(ci);
            await db.SaveChangesAsync();
            TempData["toastMessage"] = $"Produsul {ci.Listing.Title} a fost eliminat din coș.";
            TempData["toastType"] = "alert-success";
            return RedirectToAction("Index");
        }
    }
}
