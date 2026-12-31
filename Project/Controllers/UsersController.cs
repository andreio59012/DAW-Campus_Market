using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

public class UsersController : Controller
{
	private readonly ApplicationDbContext db;
	private readonly UserManager<ApplicationUser> _userManager;
	private readonly RoleManager<IdentityRole> _roleManager;

	public UsersController(
		ApplicationDbContext context,
		UserManager<ApplicationUser> userManager,
		RoleManager<IdentityRole> roleManager
		)
	{
		db = context;
		_userManager = userManager;
		_roleManager = roleManager;
	}

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
	{
		if (TempData.ContainsKey("message"))
		{
			ViewBag.Message = TempData["message"];
			ViewBag.MessageType = TempData["messageType"];
		}

        IQueryable<ApplicationUser> users = db.Users.OrderBy(u => u.UserName);

		int _perPage = 9;
		int totalItems = await users.CountAsync();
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

		var paginatedUsers = await users.Skip(offset)
			.Take(_perPage)
			.ToListAsync();

		ViewBag.LastPage = lastPage;
		ViewBag.CurrentPage = currentPage;
		ViewBag.PaginationBaseUrl = "/Users/Index/?page=";
		ViewBag.UsersList = paginatedUsers;

		return View();
	}

	public async Task<IActionResult> Show(string id)
	{
		var userId = _userManager.GetUserId(User);

        if (!User.IsInRole("Admin") && id != userId)
		{
            TempData["message"] = "Nu ai accesul la profilul acestui utilizator!";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + userId);
        }

		ApplicationUser? user = await db.Users.FindAsync(id);

		if (user is null)
		{
			return NotFound();
		}

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.MessageType = TempData["messageType"];
        }

        var requests = db.RoleRequests.Where(r => r.UserId == id);

        ViewBag.Roles = await _userManager.GetRolesAsync(user);
        ViewBag.RoleRequests = requests;
		ViewBag.RoleRequestsEmpty = requests.Count() == 0;
		ViewBag.CanDeleteUser = User.IsInRole("Admin") && _userManager.GetUserId(User) != id;
		ViewBag.CanEditRoles = User.IsInRole("Admin");
		ViewBag.CanEditUser = User.IsInRole("Admin");

        return View(user);
	}

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string id)
	{
        ApplicationUser? user = await db.Users.FindAsync(id);

		if (user is null)
		{
			return NotFound();
		}

		user.AllRoles = await GetAllRolesAsync();

		var roleNames = await _userManager.GetRolesAsync(user);

		ViewBag.UserRole = await _roleManager.Roles
			.Where(r => r.Name != null && roleNames.Contains(r.Name))
			.Select(r => r.Id)
			.FirstOrDefaultAsync();

		return View(user);
	}

	[HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string id, ApplicationUser newData, [FromForm] string? newRole)
	{
        ApplicationUser? user = await db.Users.FindAsync(id);

		if (user is null)
		{
			return NotFound();
		}

		IdentityRole? role = string.IsNullOrEmpty(newRole) ? null : await _roleManager.FindByIdAsync(newRole);

		if (role?.Name is null)
		{
			ModelState.AddModelError("newRole", "Selectați un rol");
		}

		if (!ModelState.IsValid)
		{
			newData.Id = id;
			newData.AllRoles = await GetAllRolesAsync();
			ViewBag.UserRole = newRole;
			return View(newData);
		}

		user.UserName = newData.UserName;
		user.Email = newData.Email;
		user.FirstName = newData.FirstName;
		user.LastName = newData.LastName;
		user.PhoneNumber = newData.PhoneNumber;

		IdentityResult result = await _userManager.UpdateAsync(user);

		if (!result.Succeeded)
		{
			foreach (var error in result.Errors)
			{
				ModelState.AddModelError(string.Empty, error.Description);
			}

			newData.Id = id;
			newData.AllRoles = await GetAllRolesAsync();
			ViewBag.UserRole = newRole;
			return View(newData);
		}

		bool unseller = await _userManager.IsInRoleAsync(user, "Seller") && role!.Name == "User";

		var currentRoles = await _userManager.GetRolesAsync(user);
		await _userManager.RemoveFromRolesAsync(user, currentRoles);
		await _userManager.AddToRoleAsync(user, role!.Name!);

		// If the user was in the "Seller" role but they're not anymore, delete all their listings.
		if(unseller)
		{
			var userCreations = await db.Users
				.Include(u => u.Listings)
				.FirstOrDefaultAsync(u => u.Id == id);

            db.Listings.RemoveRange(userCreations!.Listings);
            await db.SaveChangesAsync();
        }

		TempData["message"] = "Utilizatorul a fost modificat";
		TempData["messageType"] = "alert-success";
        return Redirect("/Users/Show/" + id);
    }

	[HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string id)
	{
		var user = await db.Users
			.Where(u => u.Id == id)
			.Include(u => u.Listings)
			.Include(u => u.Reviews)
			.Include(u => u.Reservations)
			.Include(u => u.CartItems)
			.Include(u => u.ChatMessages)
			.Include(u => u.Favorites)
			.Include(u => u.RoleRequests)
			.FirstOrDefaultAsync();

		if (user is null)
		{
			return NotFound();
		}

		if (user.Id == _userManager.GetUserId(User))
		{
			TempData["message"] = "Nu vă puteți șterge propriul cont";
			TempData["messageType"] = "alert-danger";
			return RedirectToAction("Index");
		}

		db.Listings.RemoveRange(user.Listings);
		db.Reviews.RemoveRange(user.Reviews);
		db.Reservations.RemoveRange(user.Reservations);
		db.CartItems.RemoveRange(user.CartItems);
		db.ChatMessages.RemoveRange(user.ChatMessages);
		db.Favorites.RemoveRange(user.Favorites);
		db.RoleRequests.RemoveRange(user.RoleRequests);

		db.Users.Remove(user);

		await db.SaveChangesAsync();

		TempData["message"] = "Utilizatorul a fost șters";
		TempData["messageType"] = "alert-success";
		return RedirectToAction("Index");
	}

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RoleApprove(int id)
    {
        RoleRequest? request = await db.RoleRequests.FindAsync(id);

        if (request is null)
            return NotFound();

        if (request.Status != RoleRequestStatus.Pending)
        {
            TempData["message"] = "Cererea nu mai poate fi schimbată!";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + id);
        }

        ApplicationUser? requestUser = request.UserId is null ? null : await _userManager.FindByIdAsync(request.UserId);

        if (requestUser is null)
        {
            TempData["message"] = "User-ul acestei cereri este invalid!";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + request.UserId);
        }

        var currentRoles = await _userManager.GetRolesAsync(requestUser);
        var removeResult = await _userManager.RemoveFromRolesAsync(requestUser, currentRoles);

        if (!removeResult.Succeeded)
        {
            TempData["message"] = "Rolul user-ului nu a putut fi schimbat (1): " + string.Join(", ", removeResult.Errors.Select(e => e.Description));
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + request.UserId);
        }

        var addResult = await _userManager.AddToRoleAsync(requestUser, "Seller");

        if (!addResult.Succeeded)
        {
            TempData["message"] = "Rolul user-ului nu a putut fi schimbat (2): " + string.Join(", ", removeResult.Errors.Select(e => e.Description));
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + request.UserId);
        }

        request.Status = RoleRequestStatus.Approved;
        request.StatusChangeDate = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await _userManager.UpdateSecurityStampAsync(requestUser);

        currentRoles = await _userManager.GetRolesAsync(requestUser);

        TempData["message"] = "Cererea a fost aprobată";//\nUser-ul " + requestUser.UserName + " are acum rolurile: " + string.Join(", ", currentRoles);
        TempData["messageType"] = "alert-success";

        return Redirect("/Users/Show/" + request.UserId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RoleReject(int id)
    {
        RoleRequest? request = await db.RoleRequests.FindAsync(id);

        if (request is null)
            return NotFound();

        if (request.Status != RoleRequestStatus.Pending)
        {
            TempData["message"] = "Cererea nu mai poate fi schimbată!";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Users/Show/" + request.UserId);
        }

        request.Status = RoleRequestStatus.Rejected;
        request.StatusChangeDate = DateTime.UtcNow;

        await db.SaveChangesAsync();

        TempData["message"] = "Cererea a fost respinsă";
        TempData["messageType"] = "alert-success";

        return Redirect("/Users/Show/" + request.UserId);
    }

    [NonAction]
	public async Task<IEnumerable<SelectListItem>> GetAllRolesAsync()
	{
		return await _roleManager.Roles
			.OrderBy(r => r.Name)
			.Select(r => new SelectListItem
			{
				Value = r.Id,
				Text = r.Name
			})
			.ToListAsync();
	}
}
