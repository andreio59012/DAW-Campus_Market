using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
	private readonly ApplicationDbContext db;

	public CategoriesController(ApplicationDbContext context)
	{
		db = context;
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		if (TempData.ContainsKey("message"))
			ViewBag.Message = TempData["message"];

		var categories = await (from category in db.Categories
								orderby category.CategoryName
								select category).ToListAsync();

		ViewBag.Categories = categories;
		return View();
	}

	[HttpGet]
	public async Task<IActionResult> Show(int id)
	{
		Category? category = await db.Categories.FindAsync(id);

		if (category is null)
			return NotFound();

		return View(category);
	}

	[HttpGet]
	public IActionResult New() => View();

	[HttpPost]
	public async Task<IActionResult> New(Category cat)
	{
		if(!ModelState.IsValid)
			return View(cat);

		db.Categories.Add(cat);

		await db.SaveChangesAsync();

		TempData["message"] = "Categoria a fost adăugată";

		return RedirectToAction("Index");
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int id)
	{
		Category? category = await db.Categories.FindAsync(id);

		if (category is null)
			return NotFound();

		return View(category);
	}

	[HttpPost]
	public async Task<IActionResult> Edit(int id, Category requestCategory)
	{
		Category? category = await db.Categories.FindAsync(id);

		if (category is null)
			return NotFound();

		if(!ModelState.IsValid)
			return View(requestCategory);

		category.CategoryName = requestCategory.CategoryName;
		
		await db.SaveChangesAsync();
		
		TempData["message"] = "Categoria a fost modificată";
		
		return RedirectToAction("Index");
	}

	[HttpPost]
	public async Task<IActionResult> Delete(int id)
	{
		Category? category = await db.Categories.FindAsync(id);

		if (category is null)
			return NotFound();

		db.Categories.Remove(category);

		await db.SaveChangesAsync();

		TempData["message"] = "Categoria a fost ștearsă";

		return RedirectToAction("Index");
	}
}
