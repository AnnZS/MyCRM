using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyCRM.Models;
using MyCRM.ViewModels;
using System.Net;
using MyCRM.Email;

namespace MyCRM.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<Users> _signInManager;
        private readonly UserManager<Users> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SignInManager<Users> signInManager,
            UserManager<Users> userManager,
            IEmailSender emailSender,
            IConfiguration configuration,
            ILogger<AccountController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _emailSender = emailSender;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;  //Remember and return to the page after login
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user.UserName, model.Password, model.RememberMe, false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");   //After suceed, redirect to the homepage
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");   //Redirect
        }

        //Registration--------------------------------------------------------

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new Users
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.Name
            };

            IdentityResult result;
            try
            {
                result = await _userManager.CreateAsync(user, model.Password);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // The username is the email address. Its unique index handles concurrent registrations.
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    if (error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName))
                    {
                        ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                        break;
                    }

                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            if (await TrySendConfirmationEmailAsync(user))
            {
                TempData["SuccessMessage"] = "Registration successful. Check your email to confirm your address.";
            }
            else
            {
                TempData["WarningMessage"] = "Your account was created, but the confirmation email could not be sent. Request a new link below.";
            }

            return RedirectToAction(nameof(Login));
        }

        //Verify----------------------------------------------------------
        [HttpGet]
        public IActionResult VerifyEmail()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user is { EmailConfirmed: false } && !await TrySendConfirmationEmailAsync(user))
            {
                ModelState.AddModelError(string.Empty, "The confirmation email could not be sent. Please try again later.");
                return View(model);
            }

            TempData["SuccessMessage"] = "If the address still needs confirmation, check your inbox for a link.";
            return RedirectToAction(nameof(VerifyEmail));
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(token))
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    var result = await _userManager.ConfirmEmailAsync(user, WebUtility.UrlDecode(token));
                    if (result.Succeeded)
                    {
                        TempData["SuccessMessage"] = "Your email address has been confirmed.";
                        return RedirectToAction(nameof(Login));
                    }
                }
            }

            TempData["WarningMessage"] = "This confirmation link is invalid or has expired. Request a new link below.";
            return RedirectToAction(nameof(VerifyEmail));
        }

        private async Task<bool> TrySendConfirmationEmailAsync(Users user)
        {
            try
            {
                if (!Uri.TryCreate(_configuration["App:PublicUrl"], UriKind.Absolute, out var publicUrl)
                    || publicUrl.Scheme is not ("http" or "https"))
                {
                    throw new InvalidOperationException("App:PublicUrl must be an absolute HTTP or HTTPS URL.");
                }

                var email = user.Email ?? throw new InvalidOperationException("The account has no email address.");
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var callbackUrl = Url.Action(nameof(ConfirmEmail), "Account",
                    new { userId = user.Id, token = WebUtility.UrlEncode(token) },
                    protocol: publicUrl.Scheme, host: publicUrl.Authority)
                    ?? throw new InvalidOperationException("Could not generate the email confirmation URL.");

                var name = WebUtility.HtmlEncode(user.FullName);
                var link = WebUtility.HtmlEncode(callbackUrl);
                var body = $"Hello {name},<br/><br/>Thank you for registering with MyCRM. " +
                    $"<a href=\"{link}\">Confirm your email address</a>.<br/><br/>Regards,<br/>MyCRM";

                await _emailSender.SendEmailAsync(email, "Confirm your MyCRM account", body);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to send a confirmation email for user {UserId}.", user.Id);
                return false;
            }
        }
    }
}