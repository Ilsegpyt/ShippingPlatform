
using Content.Application.Content;
using FluentValidation;
using Content.Domain.Entities;

namespace Content.Application.Content.CreateContent;

public sealed class CreateContentCommandValidator
    : AbstractValidator<CreateContentCommand>
{

    public CreateContentCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Type)
            .IsInEnum();

        RuleFor(x => x.Body)
            .MaximumLength(100000);

        RuleFor(x => x.FeaturedImage)
            .MaximumLength(1000);

        RuleFor(x => x.LinkUrl)
            .MaximumLength(2000);

        RuleFor(x => x.Category)
            .MaximumLength(100);

        RuleFor(x => x.PageIntroText)
            .MaximumLength(100000);

        RuleFor(x => x.PageContentOrder)
            .MaximumLength(1000000);

        // Category
        When(x => x.Type == ContentType.Category, () =>
        {
            RuleFor(x => x.Body)
                .Empty()
                .WithMessage("Category content cannot have a body.");

            RuleFor(x => x.FeaturedImage)
                .Empty()
                .WithMessage("Category content cannot have a featured image.");

            RuleFor(x => x.LinkUrl)
                .Empty()
                .WithMessage("Category content cannot have a link URL.");

            RuleFor(x => x.Category)
                .Empty()
                .WithMessage("Category content cannot have a category.");

            RuleFor(x => x.PublishedAt)
                .Null()
                .WithMessage("Category content cannot have a published date.");

            RuleFor(x => x.PageIntroText)
                .Empty()
                .WithMessage("Category content cannot have page intro text.");

            RuleFor(x => x.PageContentOrder)
                .Empty()
                .WithMessage("Category content cannot have page content order.");
        });

        // Page
        When(x => x.Type == ContentType.Page, () =>
        {
            RuleFor(x => x.Body)
                .Empty()
                .WithMessage("Page content cannot have a body.");

            RuleFor(x => x.PageContentOrder)
                .NotEmpty()
                .WithMessage("Page content order is required.")
                .Must(PageContentOrderValidator.IsValid)
                .WithMessage(
                    "Page content order must be a valid supported page structure (version 1 or 2).");

            // RuleFor(x => x.FeaturedImage)
            //     .Empty()
            //     .WithMessage("Page content cannot have a featured image.");
             // Pages may use FeaturedImage as their public website hero.
            // MaximumLength(1000) is validated globally above. 
            //مهند

            RuleFor(x => x.LinkUrl)
                .Empty()
                .WithMessage("Page content cannot have a link URL.");

            RuleFor(x => x.Category)
                .Empty()
                .WithMessage("Page content cannot have a category.");

            RuleFor(x => x.PublishedAt)
                .Null()
                .WithMessage("Page content cannot have a published date.");

            // PageIntroText is optional.
        });

        // Post
        When(x => x.Type == ContentType.Post, () =>
        {
            RuleFor(x => x.Body)
                .NotEmpty()
                .WithMessage("Body is required for Post content.");

            RuleFor(x => x.FeaturedImage)
                .NotEmpty()
                .WithMessage("Featured image is required for Post content.");

            RuleFor(x => x.LinkUrl)
                .Empty()
                .WithMessage("Post content cannot have a link URL.");

            RuleFor(x => x.Category)
                .NotEmpty()
                .WithMessage("Category is required for Post content.");

            RuleFor(x => x.PublishedAt)
                .NotNull()
                .WithMessage("Published date is required for Post content.");

            RuleFor(x => x.PageIntroText)
                .Empty()
                .WithMessage("Post content cannot have page intro text.");

            RuleFor(x => x.PageContentOrder)
                .Empty()
                .WithMessage("Post content cannot have page content order.");
        });

        // Link
        When(x => x.Type == ContentType.Link, () =>
        {
            RuleFor(x => x.Body)
                .Empty()
                .WithMessage("Link content cannot have a body.");

            // Link items may optionally carry a custom Hero image.
            // The global MaximumLength(1000) rule still applies.

            RuleFor(x => x.LinkUrl)
                .NotEmpty()
                .WithMessage("Link URL is required for Link content.");

            RuleFor(x => x.Category)
                .Empty()
                .WithMessage("Link content cannot have a category.");

            RuleFor(x => x.PublishedAt)
                .Null()
                .WithMessage("Link content cannot have a published date.");

            RuleFor(x => x.PageIntroText)
                .Empty()
                .WithMessage("Link content cannot have page intro text.");

            RuleFor(x => x.PageContentOrder)
                .Empty()
                .WithMessage("Link content cannot have page content order.");
        });
    }

}