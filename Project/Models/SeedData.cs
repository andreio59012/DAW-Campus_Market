using CampusMarket.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CampusMarket.Models;

// rolurile Admin, Seller, User și câte un cont pentru fiecare rol
// (admin@test.com / Admin1!, seller@test.com / Seller1!, user@test.com / User1!)
public static class SeedData
{
	public static void Initialize(IServiceProvider serviceProvider)
	{
		using (var context = new ApplicationDbContext(serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
		{
			if (context.Roles.Any())
				return;

			context.Roles.AddRange(
				new IdentityRole {
					Id = "2c5e174e-3b0e-446f-86af-483d56fd7210",
					Name = "Admin",
					NormalizedName = "Admin".ToUpper()
				},
				new IdentityRole {
					Id = "2c5e174e-3b0e-446f-86af-483d56fd7211",
					Name = "Seller",
					NormalizedName = "Seller".ToUpper()
				},
				new IdentityRole {
					Id = "2c5e174e-3b0e-446f-86af-483d56fd7212",
					Name = "User",
					NormalizedName = "User".ToUpper()
				}
			);

			var hasher = new PasswordHasher<ApplicationUser>();
			context.Users.AddRange(
				new ApplicationUser
				{
					Id = "8e445865-a24d-4543-a6c6-9443d048cdb0",
					UserName = "admin@test.com",
					EmailConfirmed = true,
					NormalizedEmail = "ADMIN@TEST.COM",
					Email = "admin@test.com",
					NormalizedUserName = "ADMIN@TEST.COM",
					PasswordHash = hasher.HashPassword(null!, "Admin1!")
				},
				new ApplicationUser
				{
					Id = "8e445865-a24d-4543-a6c6-9443d048cdb1",
					UserName = "seller@test.com",
					EmailConfirmed = true,
					NormalizedEmail = "SELLER@TEST.COM",
					Email = "seller@test.com",
					NormalizedUserName = "SELLER@TEST.COM",
					PasswordHash = hasher.HashPassword(null!, "Seller1!")
				},
				new ApplicationUser
				{
					Id = "8e445865-a24d-4543-a6c6-9443d048cdb2",
					UserName = "user@test.com",
					EmailConfirmed = true,
					NormalizedEmail = "USER@TEST.COM",
					Email = "user@test.com",
					NormalizedUserName = "USER@TEST.COM",
					PasswordHash = hasher.HashPassword(null!, "User1!")
				},
				new ApplicationUser
				{
					Id = "8e445865-a24d-4543-a6c6-9443d048cdb3",
					UserName = "andreea46264@gmail.com",
					EmailConfirmed = true,
					NormalizedEmail = "ANDREEA46264@GMAIL.COM",
					Email = "andreea46264@gmail.com",
					NormalizedUserName = "ANDREEA46264@GMAIL.COM",
					PasswordHash = hasher.HashPassword(null!, "User1!")
				},
                new ApplicationUser
                {
                    Id = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    UserName = "cristi5@gmail.com",
                    EmailConfirmed = true,
                    NormalizedEmail = "CRISTI5@GMAIL.COM",
                    Email = "cristi5@gmail.com",
                    NormalizedUserName = "CRISTI5@GMAIL.COM",
                    PasswordHash = hasher.HashPassword(null!, "User1!")
                }
            );

			context.UserRoles.AddRange(
				new IdentityUserRole<string>
				{
					RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7210",
					UserId = "8e445865-a24d-4543-a6c6-9443d048cdb0"
				},
				new IdentityUserRole<string>
				{
					RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7211",
					UserId = "8e445865-a24d-4543-a6c6-9443d048cdb1"
				},
				new IdentityUserRole<string>
				{
					RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7212",
					UserId = "8e445865-a24d-4543-a6c6-9443d048cdb2"
				},
                new IdentityUserRole<string>
                {
                    RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7210",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb3", //andreea
                },
                new IdentityUserRole<string>
                {
                    RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7211",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4" //cristi
                }
            );

            context.Categories.AddRange(
				new Category
				{
					//Id = 1,
					CategoryName = "Rechizite",
				},
				new Category
				{
					//Id = 2,
					CategoryName = "Imbracaminte",
				}, new Category
				{
					//Id = 3,
					CategoryName = "Electronice",
				}
			);

            context.Listings.AddRange(
                new Listing
                { // caiete goale
                    //Id = 1,
					Title = "Caiete A4",
					UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
					Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
					Price = 10.0M,
					CategoryId = 1,
					ProductStatus = ProductStatus.New,
					ListingStatus = ListingStatus.Approved,
					Stock = 5,
					Image = "/images/3a7f1a42-4c0e-4fc2-b36d-03cf288b9be7.jpg"
                },
                new Listing
                { // penar
                    //Id = 2,
                    Title = "Penar cu creioane inauntru",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                    Price = 20.0M,
                    CategoryId = 1,
                    ProductStatus = ProductStatus.LikeNew,
                    ListingStatus = ListingStatus.Approved,
                    Stock = 1,
                    Image = "/images/ddda1900-97fc-4792-9a92-016a5d868a80.jpg"
                },
                new Listing
                { // stilouri
                    //Id = 3,
                    Title = "Stilouri",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                    Price = 10.0M,
                    CategoryId = 1,
                    ProductStatus = ProductStatus.New,
                    ListingStatus = ListingStatus.Approved,
                    Stock = 10,
                    Image = "/images/8c0b4eb6-ed18-4c84-a9fc-f6dd246aec03.jpg"
                },
                new Listing
                { // jacheta mov
                    //Id = 4,
                    Title = "Jacheta mov cu gluga",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                    Price = 50.0M,
                    CategoryId = 2,
                    ProductStatus = ProductStatus.Used,
                    ListingStatus = ListingStatus.Approved,
                    Stock = 1,
                    Image = "/images/8920b0d0-da75-4440-9f62-9e826117ae50.jpg"
                },
                new Listing
                { // caciula
                    //Id = 5,
                    Title = "Caciula de iarna neagra",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                    Price = 30.0M,
                    CategoryId = 2,
                    ProductStatus = ProductStatus.LikeNew,
                    ListingStatus = ListingStatus.Approved,
                    Stock = 1,
                    Image = "/images/79593234-298c-49b9-a8c9-9b92fc3b80a1.jpg"
                },
                new Listing
                { // Notebook
                    //Id = 6,
					Title = "Notebook",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb4",
                    Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                    Price = 300.0M,
                    CategoryId = 3,
                    ProductStatus = ProductStatus.Used,
                    ListingStatus = ListingStatus.Approved,
                    Stock = 2,
                    Image = "/images/92f6349e-ddd2-4e0a-b2aa-ed323d9e26cd.jpeg"
                }
            );

			context.Reviews.AddRange(
				new Review
				{
					Content = "Acest produs mi-a salvat viata!",
					Rating = 2,
					UserId = "8e445865-a24d-4543-a6c6-9443d048cdb3",
                    ListingId = 3
                },
                new Review
                {
                    Content = "Este foarte rapid si am instalat minecraft pe el",
                    Rating = 4,
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb3",
                    ListingId = 6
                },
                new Review
                {
                    Content = "",
                    Rating = 3,
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb2",
                    ListingId = 6
                },
                new Review
                {
                    Content = "Nu imi place culoarea",
                    UserId = "8e445865-a24d-4543-a6c6-9443d048cdb3",
                    ListingId = 4
                }
            );

            context.SaveChanges();
		}
	}
}
