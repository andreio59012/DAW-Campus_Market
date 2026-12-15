using CampusMarket.Data;
using CampusMarket.Models;
using Ganss.Xss;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
	public class ListingsController : Controller
	{
		private readonly ApplicationDbContext db;
		private readonly IWebHostEnvironment _env;
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly RoleManager<IdentityRole> _roleManager;

		public ListingsController(
			ApplicationDbContext context,
			IWebHostEnvironment env,
			UserManager<ApplicationUser> userManager,
			RoleManager<IdentityRole> roleManager
		) {
			db = context;
			_env = env;
			_userManager = userManager;
			_roleManager = roleManager;
		}

		[HttpGet]
		public async Task<IActionResult> Index()
		{
			var listings = await db.Listings
						  .Include(e => e.Category)
						  .Include(e => e.Reviews)
						  .OrderByDescending(e => e.CreatedAt)
						  .ToListAsync();    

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

            SetAccessRights();

            return View(listings);
		}

		[HttpGet]
		public async Task<IActionResult> Show(int id)
		{
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.MessageType = TempData["messageType"];
            }

            Listing? ls = await db.Listings
								.Include(e => e.Category)
								.Include(e => e.Reviews)
								.FirstOrDefaultAsync(e => e.Id == id);

			if (ls is null)
				return NotFound();

			bool hasReview = _userManager.GetUserId(User) != null && (ls.Reviews?.Any(r => r.UserId == _userManager.GetUserId(User)) ?? false);

			SetAccessRights();
			ViewBag.CanAddToCart = ls.UserId != _userManager.GetUserId(User);
            ViewBag.CanEditListing = ls.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin");
            ViewBag.CanLeaveReview = !hasReview && ls.UserId != _userManager.GetUserId(User) && ((User.IsInRole("User") || User.IsInRole("Seller") || User.IsInRole("Admin")));
            ViewBag.IsFavorite = _userManager.GetUserId(User) != null && await db.Favorites.AnyAsync(f => f.UserId == _userManager.GetUserId(User) && f.ListingId == ls.Id);
            return View(ls);
		}

		[HttpPost] 
		public async Task<IActionResult> Show([FromForm] Review rev)
		{
			rev.Date = DateTime.Now;
			rev.UserId = _userManager.GetUserId(User);

			if (rev.Rating is null && string.IsNullOrWhiteSpace(rev.Content))
				ModelState.AddModelError("ReviewError", "Trebuie să acordați un rating sau să scrieți un comentariu");

			if (ModelState.IsValid)
			{
				db.Reviews.Add(rev);
				await db.SaveChangesAsync();
				return Redirect("/Listings/Show/" + rev.ListingId);
			}
			else
			{
				Listing? ls = await db.Listings
									  .Include(e => e.Category)
									  .Include(e => e.Reviews)
									  .Where(e => e.Id == rev.ListingId)
									  .FirstOrDefaultAsync();

				if (ls is null) return NotFound();

                bool hasReview = _userManager.GetUserId(User) != null && (ls.Reviews?.Any(r => r.UserId == _userManager.GetUserId(User)) ?? false);

                ViewBag.CanAddToCart = ls.UserId != _userManager.GetUserId(User);
                ViewBag.CanEditListing = ls.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin");
                ViewBag.CanLeaveReview = !hasReview && ls.UserId != _userManager.GetUserId(User) && ((User.IsInRole("User") || User.IsInRole("Seller") || User.IsInRole("Admin")));
                SetAccessRights();

				return View(ls);
			}
		}

		[HttpGet]
		[Authorize(Roles = "Seller,Admin")]
		public async Task<IActionResult> New()
		{
			Listing ls = new Listing();
			ls.CategorySelection = await GetAllCategories();

			return View(ls);
		}

		[HttpPost]
		[Authorize(Roles = "Seller,Admin")]
		public async Task<IActionResult> New(Listing ls, IFormFile? Image)
		{
			ls.UserId = _userManager.GetUserId(User);

			if (Image != null && Image.Length > 0)
			{
				var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
				var fileExtension = Path.GetExtension(Image.FileName).ToLowerInvariant();

				if (!allowedExtensions.Contains(fileExtension))
				{
					ModelState.AddModelError("Image", "Fișierul trebuie să fie o imagine (jpg, jpeg, png)");
					ls.CategorySelection = await GetAllCategories();
					return View(ls); 
				}

				if (Image.Length > 10 * 1024 * 1024)
				{
					ModelState.AddModelError("Image", "Fișierul nu trebuie să depășească 10 MB");
					ls.CategorySelection = await GetAllCategories();
					return View(ls);
				}

				var fileName = Guid.NewGuid().ToString() + fileExtension;
				Directory.CreateDirectory(Path.Combine(_env.WebRootPath, "images"));
				var storagePath = Path.Combine(_env.WebRootPath, "images", fileName);
				var databaseFileName = "/images/" + fileName;

				using (var fileStream = new FileStream(storagePath, FileMode.Create))
				{
					await Image.CopyToAsync(fileStream);
				}

				ModelState.Remove(nameof(ls.Image));
				ls.Image = databaseFileName;
			}

            ls.Description = SanitizeDescription(ls.Description);
            ModelState.Remove(nameof(ls.Description));

            if (TryValidateModel(ls))
			{
				db.Listings.Add(ls);
				await db.SaveChangesAsync();
				TempData["message"] = "Anunțul " + ls.Title + " a fost adăugat";
				TempData["messageType"] = "alert-success";
				return RedirectToAction("Index", "Listings");
			}

			ls.CategorySelection = await GetAllCategories();
			return View(ls);
		}

		[HttpGet]
		[Authorize(Roles = "Seller,Admin")]
		public async Task<IActionResult> Edit(int id)
		{
			Listing? ls = await db.Listings
								   .Include (e => e.Category)
								   .FirstOrDefaultAsync(e => e.Id == id);
			if (ls is null)
				return NotFound();

			if (ls.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unui anunț care nu vă aparține";
				TempData["messageType"] = "alert-danger";
				return RedirectToAction("Index");
			}

			ls.CategorySelection = await GetAllCategories();
			return View(ls);
		}

		[HttpPost]
		public async Task<IActionResult> Edit(int id, Listing requestListing, IFormFile? ImageFile)
		{
			Listing? ls = await db.Listings.FindAsync(id);

			if (ls is null) return NotFound();

			if (ls.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unui anunț care nu vă aparține";
				TempData["messageType"] = "alert-danger";
				return RedirectToAction("Index");
			}

			string? oldImage = ls.Image;
			bool isUpdated = false;

			// New image is inserted => validate it
			if (ImageFile != null && ImageFile.Length > 0)
			{
				var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
				var fileExtension = Path.GetExtension(ImageFile.FileName).ToLowerInvariant();

				if (!allowedExtensions.Contains(fileExtension))
				{
					ModelState.AddModelError("Image", "Fișierul trebuie să fie o imagine (jpg, jpeg, png)");
					requestListing.CategorySelection = await GetAllCategories();
					return View(requestListing);
				}

				if (ImageFile.Length > 10 * 1024 * 1024)
				{
					ModelState.AddModelError("Image", "Fișierul nu trebuie să depășească 10 MB");
					requestListing.CategorySelection = await GetAllCategories();
					return View(requestListing);
				}

				var fileName = Guid.NewGuid().ToString() + fileExtension;
				Directory.CreateDirectory(Path.Combine(_env.WebRootPath, "images"));
				var storagePath = Path.Combine(_env.WebRootPath, "images", fileName);
				var databaseFileName = "/images/" + fileName;

				using (var fileStream = new FileStream(storagePath, FileMode.Create))
				{
					await ImageFile.CopyToAsync(fileStream);
				}

				ModelState.Remove(nameof(requestListing.Image));
				requestListing.Image = databaseFileName;
				isUpdated = true;
			}
			// Listing already has an image or no change is made => keep it
			else if (!string.IsNullOrEmpty(ls.Image))
			{
				ModelState.Remove(nameof(requestListing.Image));
				requestListing.Image = ls.Image;
			}

            requestListing.Description = SanitizeDescription(requestListing.Description);
            ModelState.Remove(nameof(requestListing.Description));

            if (TryValidateModel(requestListing))
			{
				ls.Title = requestListing.Title;
				ls.Description = requestListing.Description;
				ls.Price = requestListing.Price;
				ls.Stock = requestListing.Stock;
				ls.CategoryId = requestListing.CategoryId;
				ls.ProductStatus = requestListing.ProductStatus;
				ls.Image = requestListing.Image;
				await db.SaveChangesAsync();

				if (isUpdated && !string.IsNullOrEmpty(oldImage))
				{
					var oldImagePath = Path.Combine(_env.WebRootPath, oldImage.TrimStart('/'));
					if (System.IO.File.Exists(oldImagePath)) System.IO.File.Delete(oldImagePath);
				}

				TempData["message"] = "Anunțul " + ls.Title + " a fost modificat";
				TempData["messageType"] = "alert-success";
				return RedirectToAction("Index", "Listings");
			}

			requestListing.CategorySelection = await GetAllCategories();
			return View(requestListing);
		}

		[HttpPost]
		public async Task<IActionResult> Delete(int id)
		{
			Listing? ls = await db.Listings.FindAsync(id);

			if (ls is null) return NotFound();

			if (ls.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să ștergeți un anunț care nu vă aparține";
				TempData["messageType"] = "alert-danger";
				return RedirectToAction("Index");
			}

			db.Listings.Remove(ls);
			await db.SaveChangesAsync();
			TempData["message"] = "Anunțul " + ls.Title + " a fost șters";
			TempData["messageType"] = "alert-success";
			return RedirectToAction("Index");
		}

		private void SetAccessRights()
		{
			ViewBag.UserId = _userManager.GetUserId(User);
			ViewBag.UserIsAdmin = User.IsInRole("Admin");
			ViewBag.UserIsSeller = User.IsInRole("Seller");
            ViewBag.ShowAddButton = User.IsInRole("Seller") || User.IsInRole("Admin");
        }

        private string SanitizeDescription(string? htmlDescription)
        {
            var sanitizer = new HtmlSanitizer();
            var sanitized = sanitizer.Sanitize(htmlDescription ?? string.Empty);

            var plainText = WebUtility.HtmlDecode(Regex.Replace(sanitized, "<.*?>", string.Empty));

            return string.IsNullOrWhiteSpace(plainText) ? string.Empty : sanitized;
        }

        [NonAction]
		public async Task<IEnumerable<SelectListItem>> GetAllCategories()
		{
			var selectList = new List<SelectListItem>();
			var categories = await (from cat in db.Categories
									orderby cat.CategoryName
									select cat).ToListAsync();
			foreach (var category in categories)
			{
				selectList.Add(new SelectListItem
				{
					Value = category.Id.ToString(),
					Text = category.CategoryName
				});
			}
			return selectList;
		}
	}
}
