using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Repositories;

namespace StarEventsTicketing.Services
{
    public class PromotionService : IPromotionService
    {
        private readonly IPromotionRepository _promotionRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<PromotionService> _logger;

        public PromotionService(
            IPromotionRepository promotionRepository,
            IBookingRepository bookingRepository,
            IUserRepository userRepository,
            ILogger<PromotionService> logger)
        {
            _promotionRepository = promotionRepository;
            _bookingRepository = bookingRepository;
            _userRepository = userRepository;
            _logger = logger;
        }

        public async Task<PromotionValidationResult> ValidatePromotionAsync(string code, decimal amount, int userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code))
                {
                    return new PromotionValidationResult
                    {
                        IsValid = false,
                        Message = "Promotion code is required"
                    };
                }

                var promotion = await _promotionRepository.GetByCodeAsync(code);
                if (promotion == null)
                {
                    return new PromotionValidationResult
                    {
                        IsValid = false,
                        Message = "Invalid promotion code"
                    };
                }

                if (!promotion.IsValid())
                {
                    return new PromotionValidationResult
                    {
                        IsValid = false,
                        Message = "Promotion code is expired or inactive"
                    };
                }

                if (!promotion.CanBeApplied(amount))
                {
                    return new PromotionValidationResult
                    {
                        IsValid = false,
                        Message = "Promotion cannot be applied to this amount"
                    };
                }

                var userBookings = await _bookingRepository.GetBookingsByUserAsync(userId);
                var hasUsedPromotion = userBookings
                    .SelectMany(b => b.BookingPromotions)
                    .Any(bp => bp.PromotionId == promotion.Id);

                if (hasUsedPromotion && !IsReusablePromotion(promotion))
                {
                    return new PromotionValidationResult
                    {
                        IsValid = false,
                        Message = "You have already used this promotion code"
                    };
                }

                var discountAmount = promotion.CalculateDiscount(amount);

                return new PromotionValidationResult
                {
                    IsValid = true,
                    Message = "Promotion code is valid",
                    Promotion = promotion,
                    DiscountAmount = discountAmount
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating promotion code {Code}", code);
                return new PromotionValidationResult
                {
                    IsValid = false,
                    Message = "Error validating promotion code"
                };
            }
        }

        public async Task<PromotionApplicationResult> ApplyPromotionAsync(string code, decimal amount, int userId)
        {
            try
            {
                var validationResult = await ValidatePromotionAsync(code, amount, userId);
                if (!validationResult.IsValid)
                {
                    return new PromotionApplicationResult
                    {
                        Success = false,
                        Message = validationResult.Message
                    };
                }

                var promotion = validationResult.Promotion;
                var discountAmount = validationResult.DiscountAmount;

                promotion.IncrementUsage();
                await _promotionRepository.SaveChangesAsync();

                _logger.LogInformation("Promotion {Code} applied by user {UserId}, discount: {DiscountAmount}",
                    code, userId, discountAmount);

                return new PromotionApplicationResult
                {
                    Success = true,
                    Message = $"Promotion applied successfully. Discount: {discountAmount:C2}",
                    DiscountAmount = discountAmount,
                    PromotionId = promotion.Id
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying promotion code {Code}", code);
                return new PromotionApplicationResult
                {
                    Success = false,
                    Message = "Error applying promotion code"
                };
            }
        }

        public async Task<LoyaltyDiscountResult> CalculateLoyaltyDiscountAsync(int userId, int pointsToRedeem, decimal amount)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return new LoyaltyDiscountResult
                    {
                        Success = false,
                        Message = "User not found"
                    };
                }

                if (pointsToRedeem <= 0)
                {
                    return new LoyaltyDiscountResult
                    {
                        Success = false,
                        Message = "Points to redeem must be positive"
                    };
                }

                if (pointsToRedeem > user.LoyaltyPoints)
                {
                    return new LoyaltyDiscountResult
                    {
                        Success = false,
                        Message = $"Insufficient loyalty points. Available: {user.LoyaltyPoints}"
                    };
                }

                var discountAmount = (decimal)pointsToRedeem;
                var maxDiscount = amount * 0.5m; 

                if (discountAmount > maxDiscount)
                {
                    discountAmount = maxDiscount;
                    pointsToRedeem = (int)maxDiscount;
                }

                return new LoyaltyDiscountResult
                {
                    Success = true,
                    Message = $"Loyalty discount applied: {discountAmount:C2}",
                    DiscountAmount = discountAmount,
                    PointsRedeemed = pointsToRedeem
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating loyalty discount for user {UserId}", userId);
                return new LoyaltyDiscountResult
                {
                    Success = false,
                    Message = "Error calculating loyalty discount"
                };
            }
        }

        public async Task<Promotion> CreatePromotionAsync(Promotion promotion)
        {
            try
            {
                if (!await _promotionRepository.IsCodeUniqueAsync(promotion.Code))
                {
                    throw new InvalidOperationException($"Promotion code '{promotion.Code}' already exists");
                }

                promotion.CreatedDate = DateTime.Now;
                promotion.IsActive = true;

                await _promotionRepository.AddAsync(promotion);
                await _promotionRepository.SaveChangesAsync();

                _logger.LogInformation("Promotion created: {Code} ({PromotionId})", promotion.Code, promotion.Id);
                return promotion;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating promotion {Code}", promotion.Code);
                throw;
            }
        }

        public async Task<bool> DeactivatePromotionAsync(int promotionId)
        {
            try
            {
                var promotion = await _promotionRepository.GetByIdAsync(promotionId);
                if (promotion == null)
                    return false;

                promotion.IsActive = false;
                promotion.ModifiedDate = DateTime.Now;

                await _promotionRepository.SaveChangesAsync();

                _logger.LogInformation("Promotion deactivated: {PromotionId}", promotionId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating promotion {PromotionId}", promotionId);
                return false;
            }
        }

        private bool IsReusablePromotion(Promotion promotion)
        {
            return promotion.Code.StartsWith("LOYALTY") || promotion.Code.StartsWith("VIP");
        }
    }
}