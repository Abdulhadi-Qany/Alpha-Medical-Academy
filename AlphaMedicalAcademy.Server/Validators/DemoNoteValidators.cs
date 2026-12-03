using FluentValidation;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.DTOs;

namespace AlphaMedicalAcademy.Server.Validators;

public sealed class DemoNoteValidator : AbstractValidator<DemoNote>
{
    public DemoNoteValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MaximumLength(10000).WithMessage("Content must not exceed 10000 characters");

        RuleFor(x => x.Tags)
            .MaximumLength(500).WithMessage("Tags must not exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Tags));
    }
}

public sealed class CreateDemoNoteRequestValidator : AbstractValidator<CreateDemoNoteRequest>
{
    public CreateDemoNoteRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MaximumLength(10000).WithMessage("Content must not exceed 10000 characters");

        RuleFor(x => x.Tags)
            .MaximumLength(500).WithMessage("Tags must not exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Tags));
    }
}

public sealed class UpdateDemoNoteRequestValidator : AbstractValidator<UpdateDemoNoteRequest>
{
    public UpdateDemoNoteRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters")
            .When(x => x.Title is not null);

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MaximumLength(10000).WithMessage("Content must not exceed 10000 characters")
            .When(x => x.Content is not null);

        RuleFor(x => x.Tags)
            .MaximumLength(500).WithMessage("Tags must not exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Tags));
    }
}