using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class ReservationsController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> _userManager;

        private const int SecondsUntilCompletion = 60;

        public ReservationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager
        )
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
            if (userId == null) return NotFound();

            var reservations = await db.Reservations.Include(r => r.Items)
                                                        .ThenInclude(i => i.Listing)
                                                    .Where(r => r.UserId == userId)
                                                    .OrderByDescending(r => r.CreatedAt)
                                                    .ToListAsync();

            var now = DateTime.Now;
            bool hasChanges = false;

            foreach (var res in reservations)
            {
                if (res.ReservationStatus == ReservationStatus.Active && res.CompletedAt <= now)
                {
                    res.ReservationStatus = ReservationStatus.Completed;
                    hasChanges = true;
                }
            }

            if (hasChanges)
            {
                await db.SaveChangesAsync();
            }

            return View(reservations);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return NotFound();

            var reservation = await db.Reservations.Include(r => r.Items)
                                                        .ThenInclude(i => i.Listing)
                                                    .FirstOrDefaultAsync(r => r.UserId == userId && r.Id == id);

            if (reservation == null) 
            {
                TempData["message"] = "Nu a fost găsită rezervarea cerută.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("Index", "Reservations");
            }

            if (reservation.ReservationStatus != ReservationStatus.Active)
            {
                TempData["message"] = "Rezervarea " + reservation.Id + " nu mai poate fi anulată.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("Index", "Reservations");
            }

            if (DateTime.Now >= reservation.CompletedAt)
            {
                reservation.ReservationStatus = ReservationStatus.Completed;
                await db.SaveChangesAsync();

                TempData["message"] = "Rezervarea " + reservation.Id + " a fost finalizată.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("Index", "Reservations");
            }

            reservation.ReservationStatus = ReservationStatus.Cancelled;

            foreach (var item in reservation.Items)
            {
                if (item.Listing != null)
                {
                    item.Listing.Stock += item.Quantity;
                }
            }

            await db.SaveChangesAsync();
            TempData["message"] = "Rezervarea " + reservation.Id + " a fost anulată.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index", "Reservations");
        }

        [HttpPost]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null) return NotFound();

            var cartItems = await db.CartItems.Include(ci => ci.Listing) 
                                              .Where(ci => ci.UserId == userId)
                                              .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["message"] = "Coșul tău este gol.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("Index", "CartItems");
            }

            foreach (var item in cartItems)
            {
                if (item.Listing == null)
                {
                    TempData["message"] = "Unul dintre anunțurile din coș nu mai este disponibil.";
                    TempData["messageType"] = "alert-warning";
                    return RedirectToAction("Index", "CartItems");
                }

                if (item.Listing.Stock < item.Quantity)
                {
                    TempData["message"] = item.Listing.Title + " are stocul insuficient (disponibil " + item.Listing.Stock + ").";
                    TempData["messageType"] = "alert-warning";
                    return RedirectToAction("Index", "CartItems");
                }

            }

            var now = DateTime.Now;
            var reservation = new Reservation
            {
                UserId = userId,
                CreatedAt = now,
                CompletedAt = now.AddSeconds(SecondsUntilCompletion),
                ReservationStatus = ReservationStatus.Active,
                TotalPrice = cartItems.Sum(ci => ci.Listing!.Price * ci.Quantity),
                Items = cartItems.Select(ci => new ReservationItem
                {
                    ListingId = ci.ListingId,
                    ListingTitle = ci.Listing!.Title,
                    Quantity = ci.Quantity,
                    Price = ci.Listing.Price
                }).ToList()
            };

            foreach ( var item in cartItems)
            {
                item.Listing!.Stock -= item.Quantity;
            }

            db.Reservations.Add(reservation);
            db.CartItems.RemoveRange(cartItems);
            await db.SaveChangesAsync();

            TempData["message"] = "Rezervarea a fost plasată cu succes. O poți anula pe pagina „Rezervările mele” în următoarele " + SecondsUntilCompletion + " de secunde.";
            TempData["messageType"] = "alert-success";

            return RedirectToAction("Index", "CartItems");
        }
    }
}
