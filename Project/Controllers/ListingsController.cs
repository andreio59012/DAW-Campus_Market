using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Build.Framework;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class ListingsController : Controller
    {
        private readonly ApplicationDbContext db;

        public ListingsController(ApplicationDbContext context)
        {
            db = context;
        }

        public async Task<IActionResult> Index()
        {
            var listings = await db.Listings
                          .Include(e => e.Category)
                          .OrderByDescending(e => e.CreatedAt)
                          .ToListAsync();    

            if (TempData.ContainsKey("Message"))
                ViewBag.Message = TempData["Message"];

            return View(listings);
        }

        public async Task<IActionResult> Show(int id)
        {
            Listing? ls = await db.Listings
                                .Include(e => e.Category)
                                .Include(e => e.Reviews)
                                .FirstOrDefaultAsync(e => e.Id == id);

            if (ls is null)
                return NotFound();

            return View(ls);
        }

        public async Task<IActionResult> New()
        {
            Listing ls = new Listing();
            ls.CategorySelection = await GetAllCategories();

            return View(ls);
        }

        [HttpPost]
        public async Task<IActionResult> New(Listing ls)
        {
            if (ModelState.IsValid)
            {
                db.Listings.Add(ls);
                await db.SaveChangesAsync();
                TempData["Message"] = "Anunțul " + ls.Title + " a fost adăugat";
                return RedirectToAction("Index");
            }
            else
            {
                ls.CategorySelection = await GetAllCategories();
                return View(ls);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            Listing? ls = await db.Listings
                                   .Include (e => e.Category)
                                   .FirstOrDefaultAsync(e => e.Id == id);
            if (ls is null)
                return NotFound();

            ls.CategorySelection = await GetAllCategories();
            return View(ls);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Listing requestListing)
        {
            Listing? ls = await db.Listings.FindAsync(id);

            if (ls is null)
                return NotFound();
            if (ModelState.IsValid)
            {
                ls.Title = requestListing.Title;
                ls.Description = requestListing.Description;
                ls.Price = requestListing.Price;
                ls.Stock = requestListing.Stock;
                ls.CategoryId = requestListing.CategoryId;
                ls.ProductStatus = requestListing.ProductStatus;
                ls.ImagePath = requestListing.ImagePath;
                await db.SaveChangesAsync();
                TempData["Message"] = "Anunțul " + ls.Title + " a fost modificat";
                return RedirectToAction("Index");
            }
            else
            {
                requestListing.CategorySelection = await GetAllCategories();
                return View(requestListing);
            }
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
