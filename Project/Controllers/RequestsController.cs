using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

public class RequestsController : Controller
{
	private readonly ApplicationDbContext db;
	private readonly UserManager<ApplicationUser> _userManager;

	public RequestsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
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

		IQueryable<Listing> listingRequests = db.Listings.Include(a => a.User);
		IQueryable<RoleRequest> roleRequests = db.RoleRequests.Include(a => a.User);

		if (!User.IsInRole("Admin"))
		{
			listingRequests = listingRequests.Where(a => a.UserId == _userManager.GetUserId(User));
			roleRequests = roleRequests.Where(a => a.UserId == _userManager.GetUserId(User));
		} else
		{
			listingRequests = listingRequests.Where(a => a.ListingStatus == ListingStatus.Pending);
        }

		var listingList = await listingRequests.ToListAsync();
		var roleList = await roleRequests.ToListAsync();

		var allRequests = listingList
			.Select(x => new FreeformRequest { Type = FreeformRequestType.Listing, Listing = x })
			.Concat(roleList.Select(x =>
				new FreeformRequest { Type = FreeformRequestType.Role, RoleRequest = x }));

        int _perPage = 4;
		int totalItems = allRequests.Count();
        int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

        if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage) || currentPage < 1)
            currentPage = 1;

        if (lastPage > 0 && currentPage > lastPage)
            currentPage = lastPage;

        var offset = (currentPage - 1) * _perPage;
        var paginatedRequests = allRequests.Skip(offset).Take(_perPage).ToList();

		ViewBag.Empty = totalItems == 0;
        ViewBag.Requests = paginatedRequests;
		ViewBag.UserIsAdmin = User.IsInRole("Admin");
		ViewBag.UserIsNonSeller = User.IsInRole("User");
		return View();
	}

	[HttpPost]
	[Authorize(Roles = "User")]
	public async Task<IActionResult> RoleNew(RoleRequest request)
	{
		if (!ModelState.IsValid)
			return View(request);

		string? userId = _userManager.GetUserId(User);

		RoleRequest? ls = await db.RoleRequests.FirstOrDefaultAsync(e => e.UserId == userId && e.Status == RoleRequestStatus.Pending);

		if(ls is not null)
		{
			TempData["message"] = "Ai deja o cerere neaprobată in așteptare!";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		request.UserId = _userManager.GetUserId(User);
		db.RoleRequests.Add(request);

		await db.SaveChangesAsync();

		TempData["message"] = "Cererea a fost trimisă";
		TempData["messageType"] = "alert-success";

		return RedirectToAction("Index");
	}
}
