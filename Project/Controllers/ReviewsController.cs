using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Controllers
{
	public class ReviewsController : Controller
	{
		private readonly ApplicationDbContext db;
		private readonly UserManager<ApplicationUser> _userManager;

		public ReviewsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
		{
			db = context;
			_userManager = userManager;
		}

		[HttpPost]
		[Authorize(Roles = "User,Seller,Admin")]
		public async Task<IActionResult> Delete(int id)
		{
			Review? rev = await db.Reviews.FindAsync(id);

			if (rev is null) return NotFound();

			if (rev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să ștergeți recenzia";
				TempData["messageType"] = "alert-danger";
				return Redirect("/Listings/Show/" + rev.ListingId);
			}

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
        [Authorize(Roles = "User,Seller,Admin")]
        public async Task<IActionResult> Edit(int id)
		{
			Review? rev = await db.Reviews.FindAsync(id);

			if (rev is null) return NotFound();

            if (rev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
            {
                TempData["message"] = "Nu aveți dreptul să editați recenzia";
                TempData["messageType"] = "alert-danger";
                return Redirect("/Listings/Show/" + rev.ListingId);
            }

            return View(rev);
		}

		[HttpPost]
        [Authorize(Roles = "User,Seller,Admin")]
        public async Task<IActionResult> Edit(int id, Review requestReview)
		{
			Review? rev = await db.Reviews.FindAsync(id);

			if (rev is null) return NotFound();

            if (rev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
            {
                TempData["message"] = "Nu aveți dreptul să editați recenzia";
                TempData["messageType"] = "alert-danger";
                return Redirect("/Listings/Show/" + rev.ListingId);
            }

            if (requestReview.Rating is null && string.IsNullOrWhiteSpace(requestReview.Content))
				ModelState.AddModelError("ReviewError", "Trebuie să acordați un rating sau să scrieți un comentariu");

			if (!ModelState.IsValid)
			{
				requestReview.Id = id;
				requestReview.ListingId = rev.ListingId;
				return View(requestReview);
			}

			rev.Rating = requestReview.Rating;
			rev.Content = requestReview.Content;
			await db.SaveChangesAsync();
			return Redirect("/Listings/Show/" + rev.ListingId);
		}
	}
}
