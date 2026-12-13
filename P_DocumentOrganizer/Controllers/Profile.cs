
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace P_DocumnetOrganizer.Controllers
{
    [Authorize]
    public class Profile : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;

        public Profile(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        // Profile page
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // Edit page
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // Update profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string userName, string email)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(userName) ||
                string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Username and email are required.";
                return View(user);
            }

            var usernameResult =
                await _userManager.SetUserNameAsync(user, userName);

            var emailResult =
                await _userManager.SetEmailAsync(user, email);

            if (!usernameResult.Succeeded || !emailResult.Succeeded)
            {
                foreach (var error in usernameResult.Errors)
                    ModelState.AddModelError("", error.Description);

                foreach (var error in emailResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(user);
            }

            TempData["Success"] = "Profile updated successfully!";

            return RedirectToAction("Index");
        }
    }
}
