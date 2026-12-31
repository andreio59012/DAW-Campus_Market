using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Services;
using Ganss.Xss;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Build.Framework;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.RegularExpressions;

namespace CampusMarket.Controllers
{
	public class ListingsController : Controller
	{
		private readonly ApplicationDbContext db;
		private readonly IWebHostEnvironment _env;
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly RoleManager<IdentityRole> _roleManager;
		private readonly IQueryService _queryService;
		private readonly IServiceScopeFactory _scopeFactory;

		public ListingsController(
			ApplicationDbContext context,
			IWebHostEnvironment env,
			UserManager<ApplicationUser> userManager,
			RoleManager<IdentityRole> roleManager,
			IQueryService queryService,
			IServiceScopeFactory scopeFactory
		) {
			db = context;
			_env = env;
			_userManager = userManager;
			_roleManager = roleManager;
			_scopeFactory = scopeFactory;
			_queryService = queryService;
		}

		[HttpGet]
		public async Task<IActionResult> Index(
			List<int>? categoryIds, 
			List<ProductStatus>? statuses,
			SortOption? sort)
		{
			IQueryable<Listing> listings = db.Listings
											 .Include(ls => ls.Category)
											 .Include(ls => ls.Reviews)
											 .Where(ls => ls.ListingStatus == ListingStatus.Approved); 

			if (TempData.ContainsKey("message"))
			{
				ViewBag.Message = TempData["message"];
				ViewBag.MessageType = TempData["messageType"];
			}

			var search = HttpContext.Request.Query["search"].ToString().Trim();
			var queryParams = new List<string>();

			if (search != "")
			{
				listings = listings.Where(ls => ls.Title.Contains(search));
				queryParams.Add("search=" + Uri.EscapeDataString(search));
			}

			ViewBag.SearchString = search;

			if (categoryIds != null && categoryIds.Any())
			{
				listings = listings.Where(ls => categoryIds.Contains(ls.CategoryId));
				foreach (var id in categoryIds)
					queryParams.Add("categoryIds=" + id);
			}

			if (statuses != null && statuses.Any())
			{
				listings = listings.Where(ls => statuses.Contains(ls.ProductStatus));
                foreach (var status in statuses)
                    queryParams.Add("statuses=" + status);
            }

			listings = sort switch
			{
				SortOption.PriceAsc => listings.OrderBy(ls => ls.Price)
                                       .ThenByDescending(ls => ls.CreatedAt)
                                       .ThenByDescending(ls => ls.Id),

				SortOption.PriceDesc => listings.OrderByDescending(ls => ls.Price)
                                        .ThenByDescending(ls => ls.CreatedAt)
                                        .ThenByDescending(ls => ls.Id),

				SortOption.RatingAsc => listings.OrderBy(ls => ls.Reviews.Average(r => (double?)r.Rating) ?? 0)
										.ThenByDescending(ls => ls.CreatedAt)
                                        .ThenByDescending(ls => ls.Id),

				SortOption.RatingDesc => listings.OrderByDescending(ls => ls.Reviews.Average(r => (double?)r.Rating) ?? 0)
                                         .ThenByDescending(ls => ls.CreatedAt)
										 .ThenByDescending(ls => ls.Id),

				_ => listings.OrderByDescending(ls => ls.CreatedAt)
                             .ThenByDescending(ls => ls.Id)
			};

			if (sort.HasValue) 
				queryParams.Add("sort=" + sort.Value);

            ViewBag.Categories = await db.Categories.OrderBy(c => c.CategoryName).ToListAsync();
            ViewBag.SelectedCategories = categoryIds ?? new List<int>();
            ViewBag.SelectedStatuses = statuses ?? new List<ProductStatus>();
			ViewBag.CurrentSort = sort;

            var userId = _userManager.GetUserId(User);
			if (userId is not null)
			{
				ViewBag.FavoriteListingIds = await db.Favorites
													.Where(f => f.UserId == userId)
													.Select(f => f.ListingId)
													.ToHashSetAsync();
			}

			int _perPage = 4;
			int totalItems = await listings.CountAsync();
			int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

			if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage) || currentPage < 1)
			{
				currentPage = 1;
			}

			if (lastPage > 0 && currentPage > lastPage)
			{
				currentPage = lastPage;
			}

			var offset = (currentPage - 1) * _perPage;

			var paginatedListings = await listings.Skip(offset)
												  .Take(_perPage)
												  .ToListAsync();

			ViewBag.LastPage = lastPage;
			ViewBag.CurrentPage = currentPage;
			ViewBag.TotalItems = totalItems;

			if (queryParams.Any())
			{
				ViewBag.PaginationBaseUrl = "/Listings/Index/?" + string.Join("&", queryParams) + "&page=";
            }
			else
			{
                ViewBag.PaginationBaseUrl = "/Listings/Index/?page=";
            }


            SetAccessRights();

			return View(paginatedListings);
		}

		[HttpGet]
		public async Task<IActionResult> Show(int id)
		{
			var userId = _userManager.GetUserId(User);

			if (TempData.ContainsKey("message"))
			{
				ViewBag.Message = TempData["message"];
				ViewBag.MessageType = TempData["messageType"];
			}

			Listing? ls = await db.Listings
								.Include(e => e.Category)
								.Include(e => e.Reviews)
								.FirstOrDefaultAsync(e => e.Id == id);

			var userId = _userManager.GetUserId(User);

			if (ls is null)
				return NotFound();

			if (ls.ListingStatus != ListingStatus.Approved && userId != ls.UserId && !User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să vedeți acest anunț";
				TempData["messageType"] = "alert-danger";
				return RedirectToAction("Index");
			}

			// pagination
			int _perPage = 2;

			IQueryable<Review> reviews = db.Reviews
										   .Include(r => r.User)
										   .Where(r => r.ListingId == id)
										   .OrderByDescending(r => r.Date)
										   .ThenByDescending(r => r.Id);

			int totalItems = await reviews.CountAsync();
			int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

			if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage) || currentPage < 1)
				currentPage = 1;

			if (lastPage > 0 && currentPage > lastPage)
				currentPage = lastPage;

			var offset = (currentPage - 1) * _perPage;
			var paginatedReviews = await reviews.Skip(offset)
												 .Take(_perPage)
												 .ToListAsync();

			ViewBag.LastPage = lastPage;
			ViewBag.CurrentPage = currentPage;
			ViewBag.PaginatedReviews = paginatedReviews;
			ViewBag.PaginationBaseUrl = $"/Listings/Show/{id}?page=";

			bool hasReview = userId != null && (ls.Reviews?.Any(r => r.UserId == userId) ?? false);
			bool hasReserved = await HasReservedListing(userId, ls.Id);

			SetAccessRights();
			ViewBag.CanAddToCart = ls.UserId != userId && ls.ListingStatus == ListingStatus.Approved;
            ViewBag.CanEditListing = ls.UserId == userId || User.IsInRole("Admin");
			ViewBag.CanLeaveReview = !hasReview && hasReserved && ls.UserId != userId && ((User.IsInRole("User") || User.IsInRole("Seller") || User.IsInRole("Admin")));
			ViewBag.IsFavorite = userId != null && await db.Favorites.AnyAsync(f => f.UserId == userId && f.ListingId == ls.Id);
			ViewBag.CanSeeStatus = ls.UserId == userId || User.IsInRole("Admin");
			ViewBag.CanEditStatus = User.IsInRole("Admin") && ls.ListingStatus == ListingStatus.Pending;
			return View(ls);
		}

		[HttpPost] 
		public async Task<IActionResult> Show([FromForm] Review rev)
		{
			var userId = _userManager.GetUserId(User);
			if (userId is null) return Challenge();

            Listing? ls = await db.Listings
                                      .Include(e => e.Category)
                                      .Include(e => e.Reviews)
                                      .Where(e => e.Id == rev.ListingId)
                                      .FirstOrDefaultAsync();

            if (ls is null) return NotFound();

            if (ls.ListingStatus != ListingStatus.Approved && userId != ls.UserId && !User.IsInRole("Admin"))
            {
                TempData["message"] = "Nu aveți dreptul să vedeți acest anunț";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            bool hasReview = (ls.Reviews?.Any(r => r.UserId == userId) ?? false);
            bool hasReserved = await HasReservedListing(userId, rev.ListingId);
			bool canLeaveReview = !hasReview && hasReserved && ls.UserId != userId && ((User.IsInRole("User") || User.IsInRole("Seller") || User.IsInRole("Admin")));

			if (!canLeaveReview)
			{
                TempData["message"] = "Nu aveți dreptul să lăsați o recenzie pentru acest produs.";
                TempData["messageType"] = "alert-danger";
                return Redirect("/Listings/Show/" + rev.ListingId);
            }

            rev.Date = DateTime.Now;
			rev.UserId = userId;

			if (rev.Rating is null && string.IsNullOrWhiteSpace(rev.Content))
				ModelState.AddModelError("ReviewError", "Trebuie să acordați un rating sau să scrieți un comentariu");

			if (!ModelState.IsValid)
				return await Show(rev.ListingId);
			
			db.Reviews.Add(rev);
			await db.SaveChangesAsync();
			return Redirect("/Listings/Show/" + rev.ListingId);
		}

		[HttpGet]
		public async Task<IActionResult> GetNewMessages(int listingId, int afterId = 0)
		{
			var userId = _userManager.GetUserId(User);
			var messages = await db.ChatMessages
				.Where(m => m.ListingId == listingId && m.UserId == userId && m.Id > afterId)
				.OrderBy(m => m.Id).Select(m => new
				{
					id = m.Id,
					content = m.Content,
					date = m.Date.ToString("O"),
					isFromUser = m.IsFromUser
				})

				.ToListAsync();

			return Json(messages);
		}

		[HttpPost]
		public async Task<IActionResult> SendMessage([FromForm] ChatMessage mes)
		{
			if (!ModelState.IsValid)
				return await Show(mes.ListingId);

			var listing = await db.Listings.FindAsync(mes.ListingId);
			if (listing is null)
				return NotFound();

			var userId = _userManager.GetUserId(User);

			mes.Date = DateTime.Now;
			mes.IsFromUser = true;
			mes.UserId = userId;

			db.ChatMessages.Add(mes);
			await db.SaveChangesAsync();

			_ = SaveReplyInBackground(mes.ListingId, userId);

			return Json(new
			{
				id = mes.Id,
				content = mes.Content,
				date = mes.Date.ToString("O")
			});
		}

		private async Task SaveReplyInBackground(int listingId, string? userId)
		{
			try
			{
				using var scope = _scopeFactory.CreateScope();
				var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
				var queryService = scope.ServiceProvider.GetRequiredService<IQueryService>();

				var listing = await db.Listings
					.Where(l => l.Id == listingId)
					.Include(l => l.Category)
					.Include(l => l.Reviews).FirstAsync();

				if (listing is null) return;

				var history = await db.ChatMessages
					.Where(m => m.ListingId == listingId && m.UserId == userId)
					.OrderBy(m => m.Id)
					.ToListAsync();

				var reply = await queryService.RequestResponseAsync(listing, history);
				if (string.IsNullOrWhiteSpace(reply)) return;

				db.ChatMessages.Add(new ChatMessage
				{
					ListingId = listingId,
					UserId = userId,
					Content = reply,
					Date = DateTime.Now,
					IsFromUser = false
				});

				await db.SaveChangesAsync();
			}
			catch (Exception)
			{
				//_logger.LogError(ex, "Failed to save the assistant reply.");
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
			ChangeToPending(ls);

			if (TryValidateModel(ls))
			{
				db.Listings.Add(ls);
				await db.SaveChangesAsync();
				TempData["message"] = "Anunțul " + ls.Title + " a fost adăugat";
				
				if(ls.ListingStatus == ListingStatus.Pending)
					TempData["message"] += ". Va necesita aprobare de la Administrator.";

				TempData["messageType"] = "alert-success";
				return RedirectToAction("Show", "Listings", new { id = ls.Id });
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
				ChangeToPending(ls);

				await db.SaveChangesAsync();

				if (isUpdated && !string.IsNullOrEmpty(oldImage))
				{
					var oldImagePath = Path.Combine(_env.WebRootPath, oldImage.TrimStart('/'));
					if (System.IO.File.Exists(oldImagePath)) System.IO.File.Delete(oldImagePath);
				}

				TempData["message"] = "Anunțul " + ls.Title + " a fost modificat. Va necesita aprobare de la Administrator.";
				TempData["messageType"] = "alert-success";
				return RedirectToAction("Show", "Listings", new { id = id});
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

		[HttpPost]
		public async Task<IActionResult> UpdateStatus(int listingId, string submitButton, string feedback = "")
		{
			Listing? ls = await db.Listings.FindAsync(listingId);

			if (ls is null)
				return NotFound();

			if (!User.IsInRole("Admin"))
			{
				TempData["message"] = "Nu aveți dreptul să faceți astfel de modificări asupra unui anunț";
				TempData["messageType"] = "alert-danger";
				return RedirectToAction("Index");
			}

			bool approve = submitButton == "Approve";

			ls.ListingAdminFeedback = feedback;
			ls.ListingStatus = approve ? ListingStatus.Approved : ListingStatus.Rejected;
			ls.ListingStatusChangeDate = DateTime.UtcNow;

			if (!ModelState.IsValid)
				return View(ls);

			await db.SaveChangesAsync();

			TempData["message"] = approve ? "Anunțul a fost aprobat cu succes" : "Anunțul a fost respins cu succes";
			TempData["messageType"] = "alert-success";

			return RedirectToAction("Show", "Listings", new {id = listingId });
		}

		private void SetAccessRights()
		{
			ViewBag.UserId = _userManager.GetUserId(User);
			ViewBag.UserIsAdmin = User.IsInRole("Admin");
			ViewBag.UserIsSeller = User.IsInRole("Seller");
			ViewBag.ShowAddButton = User.IsInRole("Seller") || User.IsInRole("Admin");
		}

		private void ChangeToPending(Listing ls)
		{
			ls.ListingStatus = User.IsInRole("Admin") ? ListingStatus.Approved : ListingStatus.Pending;
			ls.ListingStatusChangeDate = DateTime.UtcNow;
		}

		private async Task<bool> HasReservedListing(string? userId, int listingId)
		{
			if (string.IsNullOrEmpty(userId)) return false;

			return await db.ReservationItems.AnyAsync(ri => ri.ListingId == listingId 
			&& ri.Reservation!.UserId == userId 
			&& ri.Reservation.ReservationStatus == ReservationStatus.Completed);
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
