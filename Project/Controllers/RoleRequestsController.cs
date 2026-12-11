using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

public class RoleRequestsController : Controller
{
    private readonly ApplicationDbContext db;

    public RoleRequestsController(ApplicationDbContext context)
    {
        db = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (TempData.ContainsKey("message"))
            ViewBag.Message = TempData["message"];

        var roleRequests = await (from roleRequest in db.RoleRequests
                                select roleRequest).ToListAsync();

        ViewBag.RoleRequests = roleRequests;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> New(RoleRequest roleRequest)
    {
        if (!ModelState.IsValid)
            return View(roleRequest);

        db.RoleRequests.Add(roleRequest);

        await db.SaveChangesAsync();

        TempData["message"] = "Cererea a fost trimisă";

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        RoleRequest? roleRequest = await db.RoleRequests.FindAsync(id);

        if (roleRequest is null)
            return NotFound();

        roleRequest.Status = RoleRequestStatus.Approved;

        await db.SaveChangesAsync();

        TempData["message"] = "Cererea a fost aprobată";

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id)
    {
        RoleRequest? roleRequest = await db.RoleRequests.FindAsync(id);

        if (roleRequest is null)
            return NotFound();

        roleRequest.Status = RoleRequestStatus.Rejected;

        await db.SaveChangesAsync();

        TempData["message"] = "Cererea a fost respinsă";

        return RedirectToAction("Index");
    }
}
