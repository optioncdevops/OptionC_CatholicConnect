namespace CatholicConnect.Parish.API.Validators.Post
{
    /// <summary>
    /// FluentValidation validator for PostDTO (add): the title required and within its column, the date required, a category, at most twenty distinct positive
    /// tags, a given media link within its column and an absolute http or https address, the content required and within its bound, and a given image at most
    /// 2 MB with a file name that fits its column and a JPEG or PNG extension. Whether the image's bytes carry a JPEG or PNG signature and whether the kind takes
    /// an image are checked by the service (422); whether the title is free for the kind in the parish and the category and tags are the parish's are rules of
    /// the procedure.
    /// </summary>
    public class PostDTOValidator: AbstractValidator<PostDTO>
    {
        /// <summary>
        /// Declares the rules of the post form.
        /// </summary>
        public PostDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.PostTitleRequired).MaximumLength(PostLimits.TitleMaxLength).WithMessage(ParishMessages.PostTitleTooLong);
            RuleFor(input => input.PostDate).NotNull().WithMessage(ParishMessages.PostDateRequired);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.PostCategoryRequired);
            RuleFor(input => input.TagIds).NotNull().WithMessage(ParishMessages.PostTagInvalid).Must(tagIds => tagIds.Count <= PostLimits.TagsMax).WithMessage(ParishMessages.PostTagsTooMany)
                .Must(tagIds => tagIds.Distinct().Count() == tagIds.Count).WithMessage(ParishMessages.PostTagInvalid);
            RuleForEach(input => input.TagIds).GreaterThan(0).WithMessage(ParishMessages.PostTagInvalid);
            RuleFor(input => input.MediaLink).MaximumLength(PostLimits.MediaLinkMaxLength).WithMessage(ParishMessages.PostMediaLinkTooLong)
                .Must(link => Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishMessages.PostMediaLinkInvalid)
                .When(input => !string.IsNullOrEmpty(input.MediaLink));
            RuleFor(input => input.Content).NotEmpty().WithMessage(ParishMessages.PostContentRequired).Must(content => ConversionHelper.ToSafeRichText(content) is not null).WithMessage(ParishMessages.PostContentRequired).MaximumLength(PostLimits.ContentMaxLength).WithMessage(ParishMessages.PostContentTooLong);
            RuleFor(input => input.Image).Must(file => file is not null && file.Length <= PostLimits.MaxImageBytes).WithMessage(ParishMessages.PostImageTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= PostLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.PostImageNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.PostImageInvalid)
                .When(input => input.Image is { Length: > 0 });
        }
    }

    /// <summary>
    /// FluentValidation validator for PostUpdateDTO (update): the identifier and the rules of the post form; the image is optional (none keeps the current one).
    /// </summary>
    public class PostUpdateDTOValidator: AbstractValidator<PostUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public PostUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.PostInvalid);
            Include(new PostDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PostQueryDTO: the shared paging, search and sort rules and the sort whitelist (postDate, title).
    /// </summary>
    public class PostQueryDTOValidator: AbstractValidator<PostQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PostQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PostLimits.SortByPostDate or PostLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for PostCommentBaseDTO: the comment required and within its column.
    /// </summary>
    public class PostCommentBaseDTOValidator: AbstractValidator<PostCommentBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the comment forms.
        /// </summary>
        public PostCommentBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Comment).NotEmpty().WithMessage(ParishMessages.PostCommentRequired).MaximumLength(PostLimits.CommentMaxLength).WithMessage(ParishMessages.PostCommentTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for PostCommentDTO (add): the post and the comment; whether the post is a live one of the parish and kind is a rule of the
    /// procedure.
    /// </summary>
    public class PostCommentDTOValidator: AbstractValidator<PostCommentDTO>
    {
        /// <summary>
        /// Declares the rules of the comment box.
        /// </summary>
        public PostCommentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PostId).GreaterThan(0).WithMessage(ParishMessages.PostInvalid);
            Include(new PostCommentBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PostCommentUpdateDTO (update): the comment identifier and the comment; whether the caller is the author is a rule of the
    /// procedure.
    /// </summary>
    public class PostCommentUpdateDTOValidator: AbstractValidator<PostCommentUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the comment edit.
        /// </summary>
        public PostCommentUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.PostCommentInvalid);
            Include(new PostCommentBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PostReactionDTO: the post; whether it is a live one of the parish and kind is a rule of the procedure.
    /// </summary>
    public class PostReactionDTOValidator: AbstractValidator<PostReactionDTO>
    {
        /// <summary>
        /// Declares the rules of the like and dislike buttons.
        /// </summary>
        public PostReactionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PostId).GreaterThan(0).WithMessage(ParishMessages.PostInvalid);
        }
    }
}
