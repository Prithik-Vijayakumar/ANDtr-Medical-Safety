using ANDtrMedicalSafety.Controllers;
using ANDtrMedicalSafety.Data;
using ANDtrMedicalSafety.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ANDtrMedicalSafety.Tests
{
    public class AuthenticationTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public void HashPassword_SameInput_ProducesConsistentHash()
        {
            string hash1 = ApplicationDbContext.HashPassword("Admin@123");
            string hash2 = ApplicationDbContext.HashPassword("Admin@123");

            Assert.Equal(hash1, hash2);
            Assert.NotEqual("Admin@123", hash1);
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsViewWithModelError()
        {
            using var context = GetInMemoryDbContext();
            var controller = new AccountController(context);
            var model = new LoginViewModel
            {
                Email = "admin@andtr.com",
                Password = "WrongPassword"
            };

            var result = await controller.Login(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }
    }
}