using ANDtrMedicalSafety.Controllers;
using ANDtrMedicalSafety.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace ANDtrMedicalSafety.Tests
{
    public class EmployeeCommentsControllerTests
    {
        [Fact]
        public async Task Index_WithoutValidUserId_ReturnsForbid()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            using var context = new ApplicationDbContext(options);

            var controller = new EmployeeCommentsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity())
                }
            };

            // Act
            var result = await controller.Index();

            // Assert
            Assert.IsType<ForbidResult>(result);
        }
        [Fact]
        public async Task Index_WithoutSharedFindings_ReturnsEmptyList()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            using var context = new ApplicationDbContext(options);

            var controller = new EmployeeCommentsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(new[]
                        {
                    new Claim(ClaimTypes.NameIdentifier, "1"),
                    new Claim(ClaimTypes.Role, "Customer")
                        }, "TestAuth"))
                }
            };

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsAssignableFrom<
                IEnumerable<ANDtrMedicalSafety.ViewModels.EmployeeCommentViewModel>>
                (viewResult.Model);

            Assert.Empty(model);
        }
        [Fact]
        public async Task Index_WithSharedFinding_ReturnsEmployeeComment()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            using var context = new ApplicationDbContext(options);

            context.Roles.Add(new ANDtrMedicalSafety.Models.Role
            {
                RoleID = 1,
                RoleName = "Employee"
            });

            context.Roles.Add(new ANDtrMedicalSafety.Models.Role
            {
                RoleID = 2,
                RoleName = "Customer"
            });

            context.Users.Add(new ANDtrMedicalSafety.Models.User
            {
                UserID = 1,
                FullName = "Test Employee",
                RoleID = 1
            });

            context.Users.Add(new ANDtrMedicalSafety.Models.User
            {
                UserID = 2,
                FullName = "Test Customer",
                RoleID = 2
            });

            context.Findings.Add(new ANDtrMedicalSafety.Models.Finding
            {
                FindingID = 1,
                FindingDetails = "Medical device safety risk",
                CreatedDate = DateTime.Now
            });

            context.SharedFindings.Add(
                new ANDtrMedicalSafety.Models.SharedFinding
                {
                    ShareID = 1,
                    FindingID = 1,
                    CustomerID = 2,
                    SharedDate = DateTime.Now
                });

            context.Comments.Add(new ANDtrMedicalSafety.Models.Comment
            {
                CommentID = 1,
                FindingID = 1,
                UserID = 1,
                CommentText = "The device requires further inspection.",
                CommentDate = DateTime.Now
            });

            await context.SaveChangesAsync();

            var controller = new EmployeeCommentsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(new[]
                        {
                    new Claim(ClaimTypes.NameIdentifier, "2"),
                    new Claim(ClaimTypes.Role, "Customer")
                        }, "TestAuth"))
                }
            };

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsAssignableFrom<
                IEnumerable<ANDtrMedicalSafety.ViewModels.EmployeeCommentViewModel>>
                (viewResult.Model);

            var comment = Assert.Single(model);

            Assert.Equal("Test Employee", comment.EmployeeName);
            Assert.Equal("The device requires further inspection.",
                comment.CommentText);
            Assert.Equal(1, comment.FindingID);
        }

        [Fact]
        public async Task Index_WithAnotherCustomersFinding_ReturnsEmptyList()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            using var context = new ApplicationDbContext(options);

            context.Roles.Add(new ANDtrMedicalSafety.Models.Role
            {
                RoleID = 1,
                RoleName = "Employee"
            });

            context.Roles.Add(new ANDtrMedicalSafety.Models.Role
            {
                RoleID = 2,
                RoleName = "Customer"
            });

            context.Users.Add(new ANDtrMedicalSafety.Models.User
            {
                UserID = 1,
                FullName = "Test Employee",
                RoleID = 1
            });

            context.Users.Add(new ANDtrMedicalSafety.Models.User
            {
                UserID = 2,
                FullName = "Customer One",
                RoleID = 2
            });

            context.Users.Add(new ANDtrMedicalSafety.Models.User
            {
                UserID = 3,
                FullName = "Customer Two",
                RoleID = 2
            });

            context.Findings.Add(new ANDtrMedicalSafety.Models.Finding
            {
                FindingID = 1,
                FindingDetails = "Medical device safety risk",
                CreatedDate = DateTime.Now
            });

            context.SharedFindings.Add(
                new ANDtrMedicalSafety.Models.SharedFinding
                {
                    ShareID = 1,
                    FindingID = 1,
                    CustomerID = 2,
                    SharedDate = DateTime.Now
                });

            context.Comments.Add(new ANDtrMedicalSafety.Models.Comment
            {
                CommentID = 1,
                FindingID = 1,
                UserID = 1,
                CommentText = "Further inspection is required.",
                CommentDate = DateTime.Now
            });

            await context.SaveChangesAsync();

            var controller = new EmployeeCommentsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(new[]
                        {
                    new Claim(ClaimTypes.NameIdentifier, "3"),
                    new Claim(ClaimTypes.Role, "Customer")
                        }, "TestAuth"))
                }
            };

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsAssignableFrom<
                IEnumerable<ANDtrMedicalSafety.ViewModels.EmployeeCommentViewModel>>
                (viewResult.Model);

            Assert.Empty(model);
        }
    }
}
