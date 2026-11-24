namespace CatholicConnect.Event.API.Validators.Contact
{
    /// <summary>
    /// FluentValidation validator for ContactDTO (add and update, decision P7-9): the first name (1 to 50) and the last name (0 to 50) of letters, spaces, apostrophes,
    /// hyphens and dots; the category (a positive identifier); the company and the job title (1 to 50); the e-mail (valid, at most 255); the phone (10 to 15 digits
    /// after removing spaces, parentheses, hyphens, dots and a leading plus, at most 20 as typed) and the notes (at most 500). Whether the category is of the parish
    /// and the e-mail is unique in the parish are business rules of the procedure.
    /// </summary>
    public class ContactDTOValidator: AbstractValidator<ContactDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(EventMessages.ContactFirstNameRequired).Must(name => name.Trim().Length <= ContactLimits.NameMaxLength).WithMessage(EventMessages.ContactFirstNameRequired).Matches(ContactLimits.NamePattern).WithMessage(EventMessages.ContactNameInvalid);
            RuleFor(input => input.LastName).Must(name => name is null || name.Trim().Length <= ContactLimits.NameMaxLength).WithMessage(EventMessages.ContactLastNameTooLong).Matches(ContactLimits.NamePattern).WithMessage(EventMessages.ContactNameInvalid).When(input => !string.IsNullOrEmpty(input.LastName));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(EventMessages.OperationsCategoryRequired);
            RuleFor(input => input.Company).NotEmpty().WithMessage(EventMessages.ContactCompanyRequired).Must(company => company.Trim().Length <= ContactLimits.CompanyMaxLength).WithMessage(EventMessages.ContactCompanyRequired);
            RuleFor(input => input.JobTitle).NotEmpty().WithMessage(EventMessages.ContactJobTitleRequired).Must(title => title.Trim().Length <= ContactLimits.JobTitleMaxLength).WithMessage(EventMessages.ContactJobTitleRequired);
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.ContactEmailInvalid).Must(email => email.Trim().Length <= ContactLimits.EmailMaxLength).WithMessage(EventMessages.ContactEmailInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.ContactEmailInvalid);
            RuleFor(input => input.Phone).NotEmpty().WithMessage(EventMessages.ContactPhoneInvalid).Must(phone => phone.Trim().Length <= ContactLimits.PhoneMaxLength).WithMessage(EventMessages.ContactPhoneInvalid).Matches(ContactLimits.PhonePattern).WithMessage(EventMessages.ContactPhoneInvalid).Must(phone => phone.Count(char.IsAsciiDigit) is >= ContactLimits.PhoneDigitsMin and <= ContactLimits.PhoneDigitsMax).WithMessage(EventMessages.ContactPhoneInvalid);
            RuleFor(input => input.Notes).MaximumLength(ContactLimits.NotesMaxLength).WithMessage(EventMessages.OperationsNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ContactQueryDTO (the Contacts and Parish Users tabs): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class ContactQueryDTOValidator: AbstractValidator<ContactQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ContactQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EventContactsDTO (the contacts picked for an event): the event (a positive identifier) and the contact list (present, at most 50 ids, each a
    /// positive identifier). Whether the event and the contacts are of the organisation is a business rule of the procedure.
    /// </summary>
    public class EventContactsDTOValidator: AbstractValidator<EventContactsDTO>
    {
        /// <summary>
        /// Declares the rules of the picked contacts.
        /// </summary>
        public EventContactsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(EventMessages.EventIdRequired);
            RuleFor(input => input.ContactIds).NotNull().WithMessage(EventMessages.ContactPickInvalid).Must(ids => ids.Count <= ContactLimits.EventContactsMax).WithMessage(EventMessages.ContactPickTooMany).Must(ids => ids.All(id => id > 0)).WithMessage(EventMessages.ContactPickInvalid);
        }
    }
}
