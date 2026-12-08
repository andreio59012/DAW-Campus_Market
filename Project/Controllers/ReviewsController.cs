using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace CampusMarket.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext db;

        public ReviewsController(ApplicationDbContext context)
        {
            db = context;
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            Review? rev = await db.Reviews.FindAsync(id);
            if (rev is null) return NotFound();

            int listingId = rev.ListingId;

            db.Reviews.Remove(rev);
            await db.SaveChangesAsync();

            return Redirect("/Listings/Show/" + rev.ListingId);
        }

        //[HttpPost]
        //public async Task<IActionResult> DeleteRating(int id)
        //{
        //    Review? rev = await db.Reviews.FindAsync(id);
        //    if (rev is null) return NotFound();

        //    int listingId = rev.ListingId;
        //    rev.Rating = null;

        //    if (string.IsNullOrWhiteSpace(rev.Content))
        //    {
        //        db.Reviews.Remove(rev);
        //    }

        //    await db.SaveChangesAsync();

        //    return Redirect("/Listings/Show/" + rev.ListingId);
        //}

        //[HttpPost]
        //public async Task<IActionResult> DeleteComment(int id)
        //{
        //    Review? rev = await db.Reviews.FindAsync(id);
        //    if (rev is null) return NotFound();

        //    int listingId = rev.ListingId;
        //    rev.Content = null;

        //    if (rev.Rating is null)
        //    {
        //        db.Reviews.Remove(rev);
        //    }

        //    await db.SaveChangesAsync();

        //    return Redirect("/Listings/Show/" + rev.ListingId);
        //}

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Review? rev = await db.Reviews.FindAsync(id);

            if (rev is null) return NotFound();

            return View(rev);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Review requestReview)
        {
            Review? rev = await db.Reviews.FindAsync(id);

            if (rev is null) return NotFound();

            if (requestReview.Rating is null && string.IsNullOrWhiteSpace(requestReview.Content))
                ModelState.AddModelError("ReviewError", "Trebuie să acordați un rating sau să scrieți un comentariu");

            if (ModelState.IsValid)
            {
                rev.Rating = requestReview.Rating;
                rev.Content = requestReview.Content;
                await db.SaveChangesAsync();
                return Redirect("/Listings/Show/" + rev.ListingId);
            }
            else
            {
                requestReview.Id = id;
                requestReview.ListingId = rev.ListingId;
                return View(requestReview);
            }
        }
    }
}
