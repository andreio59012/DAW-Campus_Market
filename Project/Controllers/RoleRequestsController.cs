using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

public class RoleRequestsController : Controller
{
	private readonly ApplicationDbContext db;
	private readonly UserManager<ApplicationUser> _userManager;

	public RoleRequestsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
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

		IQueryable<RoleRequest> roleRequests = db.RoleRequests.Include(a => a.User);

		if (!User.IsInRole("Admin"))
			roleRequests = roleRequests.Where(a => a.UserId == _userManager.GetUserId(User));

		ViewBag.RoleRequests = roleRequests;
		ViewBag.UserIsAdmin = User.IsInRole("Admin");
		ViewBag.UserIsNonSeller = User.IsInRole("User");
		return View();
	}

	[HttpPost]
	[Authorize(Roles = "User")]
	public async Task<IActionResult> New(RoleRequest roleRequest)
	{
		if (!ModelState.IsValid)
			return View(roleRequest);

		string? userId = _userManager.GetUserId(User);

		RoleRequest? ls = await db.RoleRequests.FirstOrDefaultAsync(e => e.UserId == userId && e.Status == RoleRequestStatus.Pending);

		if(ls is not null)
		{
			TempData["message"] = "Ai deja o cerere neaprobată in așteptare!";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		roleRequest.UserId = _userManager.GetUserId(User);
		db.RoleRequests.Add(roleRequest);

		await db.SaveChangesAsync();

		TempData["message"] = "Cererea a fost trimisă";
		TempData["messageType"] = "alert-success";

		return RedirectToAction("Index");
	}

	[HttpPost]
	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> Approve(int id)
	{
		RoleRequest? roleRequest = await db.RoleRequests.FindAsync(id);

		if (roleRequest is null)
			return NotFound();

		if(roleRequest.Status != RoleRequestStatus.Pending)
		{
			TempData["message"] = "Cererea nu mai poate fi schimbată!";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		ApplicationUser? requestUser = roleRequest.UserId is null ? null : await _userManager.FindByIdAsync(roleRequest.UserId);

		if (requestUser is null)
		{
			TempData["message"] = "User-ul acestei cereri este invalid!";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		var currentRoles = await _userManager.GetRolesAsync(requestUser);
		var removeResult = await _userManager.RemoveFromRolesAsync(requestUser, currentRoles);

		if(!removeResult.Succeeded)
		{
            TempData["message"] = "Rolul user-ului nu a putut fi schimbat (1): " + string.Join(", ", removeResult.Errors.Select(e => e.Description));
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

		var addResult = await _userManager.AddToRoleAsync(requestUser, "Seller");

		if(!addResult.Succeeded)
		{
            TempData["message"] = "Rolul user-ului nu a putut fi schimbat (2): " + string.Join(", ", removeResult.Errors.Select(e => e.Description));
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

		roleRequest.Status = RoleRequestStatus.Approved;

		await db.SaveChangesAsync();
        await _userManager.UpdateSecurityStampAsync(requestUser);

        currentRoles = await _userManager.GetRolesAsync(requestUser);

		TempData["message"] = "Cererea a fost aprobată";//\nUser-ul " + requestUser.UserName + " are acum rolurile: " + string.Join(", ", currentRoles);
		TempData["messageType"] = "alert-success";

        return RedirectToAction("Index");
	}

	[HttpPost]
	[Authorize(Roles = "Admin")]
	public async Task<IActionResult> Reject(int id)
	{
		RoleRequest? roleRequest = await db.RoleRequests.FindAsync(id);

		if (roleRequest is null)
			return NotFound();

		if (roleRequest.Status != RoleRequestStatus.Pending)
		{
			TempData["message"] = "Cererea nu mai poate fi schimbată!";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		roleRequest.Status = RoleRequestStatus.Rejected;

		await db.SaveChangesAsync();

		TempData["message"] = "Cererea a fost respinsă";
		TempData["messageType"] = "alert-success";

		return RedirectToAction("Index");
	}
}
