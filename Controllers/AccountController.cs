using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Repositories;
using StarEventsTicketing.Services;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IEmailService _emailService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            IUserRepository userRepository,
            IBookingRepository bookingRepository,
            IEmailService emailService,
            ILogger<AccountController> logger)
        {
            _userRepository = userRepository;
            _bookingRepository = bookingRepository;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = "/Account/Login")
        {
            try
            {
                if (User.Identity.IsAuthenticated)
                {
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                var model = new LoginViewModel
                {
                    ReturnUrl = returnUrl
                };

                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading login page");
                TempData["Error"] = "An error occurred while loading the login page.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                _logger.LogInformation("Login attempt for email: {Email}", model.Email);

                var loginResult = await ValidateUserCredentialsAsync(model.Email, model.Password);

                if (!loginResult.Success)
                {
                    ModelState.AddModelError("", loginResult.Message);
                    _logger.LogWarning("Failed login attempt for email: {Email}", model.Email);
                    return View(model);
                }

                var user = loginResult.User;

                if (await IsAccountLockedAsync(user.Id))
                {
                    ModelState.AddModelError("", "Your account has been temporarily locked. Please try again later or contact support.");
                    _logger.LogWarning("Login attempt for locked account: {Email}", model.Email);
                    return View(model);
                }

                await SignInUserAsync(user, model.RememberMe);

                await UpdateLastLoginAsync(user.Id);

                _logger.LogInformation("User logged in successfully: {Email} (ID: {UserId})", model.Email, user.Id);

                await ProcessPendingBookingsAsync(user.Id);
             
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login process for email: {Email}", model.Email);
                ModelState.AddModelError("", "An error occurred during login. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            try
            {
                if (User.Identity.IsAuthenticated)
                {
                    return RedirectToAction("Index", "Home");
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading registration page");
                TempData["Error"] = "An error occurred while loading the registration page.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                _logger.LogInformation("Registration attempt for email: {Email}", model.Email);

                if (await _userRepository.EmailExistsAsync(model.Email))
                {
                    ModelState.AddModelError("Email", "This email address is already registered.");
                    _logger.LogWarning("Registration attempt with existing email: {Email}", model.Email);
                    return View(model);
                }

                var user = new User
                {
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim(),
                    Email = model.Email.ToLower().Trim(),
                    PasswordHash = model.Password, 
                    Phone = model.Phone?.Trim(),
                    Role = UserRole.Customer,
                    CreatedDate = DateTime.Now
                };

                await _userRepository.AddAsync(user);
                await _userRepository.SaveChangesAsync();

                _logger.LogInformation("New user registered successfully: {Email} (ID: {UserId})", model.Email, user.Id);

                await SignInUserAsync(user, false);

                await SendWelcomeEmailAsync(user);

                TempData["Success"] = $"Welcome to StarEvents, {user.FirstName}! Your account has been created successfully.";

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during user registration for email: {Email}", model.Email);
                ModelState.AddModelError("", "An error occurred during registration. Please try again.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                _logger.LogInformation("User logged out: {Email} (ID: {UserId})", userEmail, userId);

                TempData["Success"] = "You have been logged out successfully.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                TempData["Error"] = "An error occurred during logout.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var user = await _userRepository.GetByIdAsync(userId);

                if (user == null)
                {
                    _logger.LogWarning("Profile page accessed for non-existent user: {UserId}", userId);
                    await HttpContext.SignOutAsync();
                    return RedirectToAction("Login");
                }

                var model = new ProfileViewModel
                {
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Phone = user.Phone,
                    LoyaltyPoints = user.LoyaltyPoints
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile page for user: {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                TempData["Error"] = "An error occurred while loading your profile.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            try
            {              
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var user = await _userRepository.GetByIdAsync(userId);

                if (user == null)
                {
                    _logger.LogWarning("Profile update attempted for non-existent user: {UserId}", userId);
                    await HttpContext.SignOutAsync();
                    return RedirectToAction("Login");
                }

                user.FirstName = model.FirstName.Trim();
                user.LastName = model.LastName.Trim();
                user.Phone = model.Phone?.Trim();
                user.ModifiedDate = DateTime.Now;

                _userRepository.Update(user);
                await _userRepository.SaveChangesAsync();

                _logger.LogInformation("Profile updated successfully for user: {Email} (ID: {UserId})", user.Email, user.Id);

                await UpdateUserClaimsAsync(user);

                TempData["Success"] = "Your profile has been updated successfully!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile for user: {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                ModelState.AddModelError("", "An error occurred while updating your profile. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var user = await _userRepository.GetByIdAsync(userId);

                if (user == null)
                {
                    _logger.LogWarning("Password change attempted for non-existent user: {UserId}", userId);
                    await HttpContext.SignOutAsync();
                    return RedirectToAction("Login");
                }

                if (!user.VerifyPassword(model.CurrentPassword))
                {
                    ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                    return View(model);
                }

                user.PasswordHash = model.NewPassword;
                user.ModifiedDate = DateTime.Now;

                _userRepository.Update(user);
                await _userRepository.SaveChangesAsync();

                _logger.LogInformation("Password changed successfully for user: {Email} (ID: {UserId})", user.Email, user.Id);

                TempData["Success"] = "Your password has been changed successfully!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password for user: {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                ModelState.AddModelError("", "An error occurred while changing your password. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var user = await _userRepository.GetByEmailAsync(model.Email);
                if (user != null)
                {
                  
                    _logger.LogInformation("Password reset requested for email: {Email}", model.Email);

                    await _emailService.SendSystemNotificationAsync(
                        model.Email,
                        "Password Reset Request",
                        "We received a request to reset your password. Please contact support for assistance."
                    );
                }

                TempData["Success"] = "If your email address exists in our system, you will receive a password reset link shortly.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing forgot password request for email: {Email}", model.Email);
                ModelState.AddModelError("", "An error occurred while processing your request. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        #region Private Methods

        private async Task<LoginResult> ValidateUserCredentialsAsync(string email, string password)
        {
            try
            {
                var user = await _userRepository.GetByEmailAsync(email);

                if (user == null)
                {
                    return LoginResult.Failure("Invalid email or password.");
                }

                if (!user.VerifyPassword(password))
                {
                    return LoginResult.Failure("Invalid email or password.");
                }

                return LoginResult.SuccessData(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating user credentials for email: {Email}", email);
                return LoginResult.Failure("An error occurred while validating your credentials.");
            }
        }

        private async Task SignInUserAsync(User user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.GetFullName()),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("LoyaltyPoints", user.LoyaltyPoints.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : DateTimeOffset.UtcNow.AddHours(2),
                IssuedUtc = DateTimeOffset.UtcNow
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        private async Task UpdateLastLoginAsync(int userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user != null)
                {
                    user.ModifiedDate = DateTime.Now;
                    _userRepository.Update(user);
                    await _userRepository.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating last login date for user: {UserId}", userId);
            }
        }

        private async Task UpdateUserClaimsAsync(User user)
        {
            try
            {
                var identity = User.Identity as ClaimsIdentity;
                if (identity != null)
                {
                    var nameClaim = identity.FindFirst(ClaimTypes.Name);
                    if (nameClaim != null)
                    {
                        identity.RemoveClaim(nameClaim);
                        identity.AddClaim(new Claim(ClaimTypes.Name, user.GetFullName()));
                    }

                    var loyaltyClaim = identity.FindFirst("LoyaltyPoints");
                    if (loyaltyClaim != null)
                    {
                        identity.RemoveClaim(loyaltyClaim);
                        identity.AddClaim(new Claim("LoyaltyPoints", user.LoyaltyPoints.ToString()));
                    }

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identity));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user claims for user: {UserId}", user.Id);
            }
        }

        private async Task SendWelcomeEmailAsync(User user)
        {
            try
            {
                await _emailService.SendSystemNotificationAsync(
                    user.Email,
                    "Welcome to StarEvents!",
                    $@"
                    <h2>Welcome to StarEvents, {user.FirstName}!</h2>
                    <p>Thank you for creating an account with us. We're excited to have you on board!</p>
                    <p>You can now:</p>
                    <ul>
                        <li>Browse and book events</li>
                        <li>Track your bookings</li>
                        <li>Earn loyalty points</li>
                        <li>Receive special offers</li>
                    </ul>
                    <p>If you have any questions, please don't hesitate to contact our support team.</p>
                    <p>Best regards,<br>The StarEvents Team</p>
                    "
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending welcome email to user: {Email}", user.Email);
            }
        }

        private async Task<bool> IsAccountLockedAsync(int userId)
        {
            return await Task.FromResult(false);
        }

        private async Task ProcessPendingBookingsAsync(int userId)
        {
            try
            {
                var userBookings = await _bookingRepository.GetBookingsByUserAsync(userId);
                var pendingBookings = userBookings.Where(b => b.Status == BookingStatus.Pending).ToList();

                if (pendingBookings.Any())
                {
                    _logger.LogInformation("Found {Count} pending bookings for user: {UserId}", pendingBookings.Count, userId);                
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing pending bookings for user: {UserId}", userId);
            }
        }

        #endregion
    }

    #region Supporting Classes

    public class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public User User { get; set; }

        public static LoginResult SuccessData(User user)
        {
            return new LoginResult
            {
                Success = true,
                Message = "Login successful",
                User = user
            };
        }

        public static LoginResult Failure(string message)
        {
            return new LoginResult
            {
                Success = false,
                Message = message,
                User = null
            };
        }
    }

    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; }
    }

    #endregion
}