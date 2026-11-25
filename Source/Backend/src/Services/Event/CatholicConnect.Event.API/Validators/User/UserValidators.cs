namespace CatholicConnect.Event.API.Validators.User
{
    /// <summary>
    /// FluentValidation validator for UserBaseDTO (the editable columns of a staff user, shared by the add and the update): the role (required; that it belongs to the organisation is a
    /// business rule of the procedure), the first name (1 to 50) and the last name (1 to 50, required like the first name)
    /// of letters, spaces, apostrophes, hyphens and dots, and the phone (optional; 10 to 15 digits after removing spaces, parentheses, hyphens, dots and a leading plus, at most
    /// 20 as typed).
    /// </summary>
    public class UserBaseDTOValidator: AbstractValidator<UserBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the name and phone fields.
        /// </summary>
        public UserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(EventMessages.UserFirstNameRequired).Must(name => name.Trim().Length <= UserLimits.NameMaxLength).WithMessage(EventMessages.UserFirstNameRequired).Matches(UserLimits.NamePattern).WithMessage(EventMessages.UserNameInvalid);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(EventMessages.UserLastNameRequired).Must(name => name!.Trim().Length <= UserLimits.NameMaxLength).WithMessage(EventMessages.UserLastNameRequired).Matches(UserLimits.NamePattern).WithMessage(EventMessages.UserNameInvalid);
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(EventMessages.UserRoleRequired);
            RuleFor(input => input.Phone).Must(phone => phone!.Trim().Length <= UserLimits.PhoneMaxLength).WithMessage(EventMessages.UserPhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(EventMessages.UserPhoneInvalid).Must(phone => phone!.Count(char.IsAsciiDigit) is >= UserLimits.PhoneDigitsMin and <= UserLimits.PhoneDigitsMax).WithMessage(EventMessages.UserPhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
        }
    }

    /// <summary>
    /// FluentValidation validator for UserDTO (the add form): the rules of UserBaseDTOValidator, the e-mail (required, valid, at most 50) and the password (8 to 40 characters with
    /// a lower-case letter, an upper-case letter, a digit and a special character). Whether the e-mail already has an account is a business rule of the procedure.
    /// </summary>
    public class UserDTOValidator: AbstractValidator<UserDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public UserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserBaseDTOValidator());
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.UserEmailInvalid).Must(email => email.Trim().Length <= UserLimits.EmailMaxLength).WithMessage(EventMessages.UserEmailInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.UserEmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(EventMessages.UserPasswordRequired).MinimumLength(UserLimits.PasswordMinLength).WithMessage(EventMessages.UserPasswordTooShort).MaximumLength(UserLimits.PasswordMaxLength).WithMessage(EventMessages.UserPasswordTooLong).Matches(UserLimits.PasswordPattern).WithMessage(EventMessages.UserPasswordWeak);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserPasswordDTO (the Set Password dialog): 8 to 40 characters with a lower-case letter, an upper-case letter, a digit and a special character.
    /// </summary>
    public class UserPasswordDTOValidator: AbstractValidator<UserPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the password.
        /// </summary>
        public UserPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Password).NotEmpty().WithMessage(EventMessages.UserPasswordRequired).MinimumLength(UserLimits.PasswordMinLength).WithMessage(EventMessages.UserPasswordTooShort).MaximumLength(UserLimits.PasswordMaxLength).WithMessage(EventMessages.UserPasswordTooLong).Matches(UserLimits.PasswordPattern).WithMessage(EventMessages.UserPasswordWeak);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserQueryDTO (the Users list): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class UserQueryDTOValidator: AbstractValidator<UserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public UserQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
