namespace Easy_Learn.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserAccountManager _userManager;
        private readonly IMapper _mapper;
        private readonly ITokenService _tokenService;
        private readonly IMessageSender _messageSender;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly ICurrentUser _currentUser;
        public UserService(IUserAccountManager userManager, IMapper mapper, ITokenService tokenService, IMessageSender messageSender, IUnitOfWork unitOfWork, IAuditService auditService, ICurrentUser currentUser)
        {
            _userManager = userManager;
            _mapper = mapper;
            _tokenService = tokenService;
            _messageSender = messageSender;
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _currentUser = currentUser;
        }

        public async Task<Response> ChangePassword(ChangePasswordDto dto, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var result = await _userManager.ChangePasswordAsync(user, dto.currentPassword, dto.newPassword, cancellationToken);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "عملیات تغییر رمز عبور با شکست مواجه شد";
                response.SuccessFul = false;
                // Identity turns a DbUpdateConcurrencyException into ConcurrencyFailure.
                response.ErrorType = result.ToResponseErrorType();
                await _auditService.LogAsync(userName, "ChangePassword-Failed", string.Join(" | ", response.errors), cancellationToken: cancellationToken);
                return response;
            }

            response.Message = "عملیات تغییر رمز عبور با موفقیت انجام شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(userName, "ChangePassword", "رمز عبور با موفقیت تغییر کرد", cancellationToken: cancellationToken);
            return response;
        }

        public async Task<Response> ConfirmEmail(string userName, string token, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByNameAsync(userName, cancellationToken);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            var result = await _userManager.ConfirmEmailAsync(user, token, cancellationToken);
            if (!result.Succeeded)
            {
                response.Message = "تایید ایمیل با خطا مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Validation;
                return response;
            }

            response.Message = "تایید ایمیل با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<Response> ForgotPassword(string Email, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            response.SuccessFul = true;
            var user = await _userManager.FindByEmailAsync(Email, cancellationToken);
            if (user == null)
            {
                response.SuccessFul = false;
            }
            else
            {
                var resetPasswordToken = await _userManager.GeneratePasswordResetTokenAsync(user, cancellationToken);

                response.Data = resetPasswordToken;

                await _auditService.LogAsync(user.UserName, "ForgotPassword", $"درخواست لینک بازیابی رمز: {Email}", cancellationToken: cancellationToken);

                // Test Email Send
                // await _messageSender.SendEmailAsync(user.Email, "Forgot password", resetPasswordToken, cancellationToken: cancellationToken);
            }

            response.Message = "اگر ایمیل وارد شده درست باشد لینک فراموشی کلمه عبور برای شما فرستاده خواهد شد";
            return response;
        }


        public async Task<ProfileUserDto> GetProfile(string userName, CancellationToken cancellationToken = default)
        {
            const int recent = 3;
            const int recentNotificationsTake = 5;
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var comment = await _unitOfWork.Comment.GetRecentByUser(userName, recent, cancellationToken);
            var course = await _unitOfWork.Course.GetRecentByUser(user.Id, recent, cancellationToken);
            var question = await _unitOfWork.QuestionCourse.GetRecentForUser(user.Id, recent, cancellationToken);
            var answer = await _unitOfWork.AnswerQuestion.GetRecentForUser(user.Id, recent, cancellationToken);
            var unreadNotificationCount = await _unitOfWork.Notification.GetUnreadCount(user.Id, cancellationToken);
            var recentNotifications = await _unitOfWork.Notification.GetRecentByUser(user.Id, recentNotificationsTake, cancellationToken);
            var profile = new ProfileUserDto()
            {
                Email = user.Email,
                Full_Name = user.Full_Name,
                Age = user.Age,
                Avatar = user.Avatar,
                UnreadNotificationCount = unreadNotificationCount,
                RecentNotifications = recentNotifications,
                answers = answer.Items,
                AnswerCount = answer.Total,
                comments = comment.Items,
                CommentCount = comment.Total,
                courses = course.Items,
                CourseCount = course.Total,
                QuestionCount = question.Total,
                questions = question.Items
            };
            return profile;
        }

        public async Task<Response> UpdateProfile(UpdateProfileDto dto, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            user.Full_Name = dto.Full_Name.Trim();
            user.Age = dto.Age;
            if (dto.Avatar is not null)
            {
                user.Avatar = string.IsNullOrWhiteSpace(dto.Avatar) ? null : dto.Avatar.Trim();
            }

            var result = await _userManager.UpdateAsync(user, cancellationToken);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "ویرایش پروفایل با خطا مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = result.ToResponseErrorType();
                await _auditService.LogAsync(userName, "UpdateProfile-Failed", string.Join(" | ", response.errors), cancellationToken: cancellationToken);
                return response;
            }

            response.Message = "پروفایل با موفقیت به‌روزرسانی شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(userName, "UpdateProfile", "اطلاعات پروفایل با موفقیت به‌روزرسانی شد", cancellationToken: cancellationToken);
            return response;
        }

        public async Task<LoginResponse> Login(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByNameAsync(dto.UserName, cancellationToken);

            if (user == null)
            {
                return await FailedLogin(
                    dto.UserName, "اطلاعات اشتباه است", "نام کاربری یا رمز عبور اشتباه بود",
                    ResponseErrorType.Unauthorized, cancellationToken);
            }

            // Goes through Identity's sign-in manager: a wrong password increments the
            // failed-attempt counter (and eventually locks the account), a locked account
            // is reported as such, and an unconfirmed email is rejected before issue.
            var signIn = await _userManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true, cancellationToken);

            if (signIn.IsLockedOut)
            {
                const string lockoutMessage =
                    "حساب کاربری به دلیل تلاش‌های ناموفق موقتاً قفل شده است. لطفاً چند دقیقه بعد دوباره تلاش کنید";
                return await FailedLogin(
                    dto.UserName, lockoutMessage, lockoutMessage,
                    ResponseErrorType.TooManyRequests, cancellationToken);
            }

            if (signIn.IsNotAllowed)
            {
                return await FailedLogin(
                    dto.UserName, "لطفاً ایمیل خود را تایید کنید", "ایمیل تایید نشده بود",
                    ResponseErrorType.Forbidden, cancellationToken);
            }

            if (!signIn.Succeeded)
            {
                return await FailedLogin(
                    dto.UserName, "اطلاعات اشتباه است", "نام کاربری یا رمز عبور اشتباه بود",
                    ResponseErrorType.Unauthorized, cancellationToken);
            }

            var roles = await _userManager.GetRolesAsync(user, cancellationToken);
            var tokens = await _tokenService.IssueAsync(user, roles, cancellationToken);

            await _auditService.LogAsync(user.UserName, "Login", "ورود موفق به حساب کاربری", cancellationToken: cancellationToken);

            return new LoginResponse
            {
                Message = "ورود با موفقیت انجام شد",
                SuccessFul = true,
                Data = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken,
                FullName = user.Full_Name
            };
        }

        private async Task<LoginResponse> FailedLogin(
            string userName,
            string message,
            string auditMessage,
            ResponseErrorType errorType,
            CancellationToken cancellationToken)
        {
            await _auditService.LogAsync(userName, "Login-Failed", auditMessage, cancellationToken: cancellationToken);

            return new LoginResponse
            {
                Message = message,
                SuccessFul = false,
                ErrorType = errorType
            };
        }

        public async Task<LoginResponse> Refresh(string refreshToken, CancellationToken cancellationToken = default)
        {
            var tokens = await _tokenService.RefreshAsync(refreshToken, cancellationToken);
            if (tokens is null)
            {
                // Unknown, expired, revoked or replayed: the caller must sign in again.
                return new LoginResponse
                {
                    Message = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید",
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Unauthorized
                };
            }

            return new LoginResponse
            {
                Message = "نشست با موفقیت تمدید شد",
                SuccessFul = true,
                Data = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken
            };
        }

        public async Task<Response> Revoke(string refreshToken, CancellationToken cancellationToken = default)
        {
            await _tokenService.RevokeAsync(refreshToken, cancellationToken);
            return new Response
            {
                Message = "خروج با موفقیت انجام شد",
                SuccessFul = true
            };
        }

        public async Task<Response> Register(RegisterDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByNameAsync(dto.UserName, cancellationToken);
            if (user != null)
            {
                response.Message = "کاربری با این مشخصات قبلاً ثبت شده است";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Conflict;
                return response;
            }
            var userEntity = _mapper.Map<UserEntity>(dto);
            var result = await _userManager.CreateAsync(userEntity, dto.Password, cancellationToken);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "ثبت نام با خطا مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")
                    ? ResponseErrorType.Conflict
                    : ResponseErrorType.Validation;
                await _auditService.LogAsync(dto.UserName, "Register-Failed", string.Join(" | ", response.errors), cancellationToken: cancellationToken);
                return response;
            }

            var emailConfirmationToken =
                        await _userManager.GenerateEmailConfirmationTokenAsync(userEntity, cancellationToken);


            // Test Email Send
            // await _messageSender.SendEmailAsync(dto.Email, "Email confirmation", emailConfirmationToken, cancellationToken: cancellationToken);

            await _userManager.AddToRoleAsync(userEntity, "User", cancellationToken);
            response.Data = emailConfirmationToken;
            response.Message = "کاربر با موفقیت ثبت شد و لینک تایید ایمیل برای شما ارسال شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(userEntity.UserName, "Register", $"ثبت‌نام جدید: {dto.Email}", cancellationToken: cancellationToken);
            return response;

        }

        public async Task<Response> ResetPassword(ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByEmailAsync(dto.Email, cancellationToken);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.Password, cancellationToken);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(result => result.Description).ToList();
                response.Message = "عملیات بازنشانی رمز عبور با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Validation;
                await _auditService.LogAsync(user.UserName, "ResetPassword-Failed", string.Join(" | ", response.errors), cancellationToken: cancellationToken);
                return response;
            }

            response.Message = "عملیات بازنشانی رمز عبور با موفقیت انجام شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(user.UserName, "ResetPassword", "رمز عبور با لینک بازیابی بازنشانی شد", cancellationToken: cancellationToken);
            return response;
        }

    }
}
