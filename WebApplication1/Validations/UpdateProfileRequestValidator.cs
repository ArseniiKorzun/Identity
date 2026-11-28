using FluentValidation;
using WebApplication1.Contracts;

namespace WebApplication1.Validations
{
    public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
    {
        public UpdateProfileRequestValidator()
        {
            RuleFor(x => x.DisplayName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Display name is required.")
                .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Display name cannot contain only spaces.")
                .Must(name => name.Trim().Length >= 3 && name.Trim().Length <= 30)
                .WithMessage("Display name must be from 3 to 30 characters.");

            RuleFor(x => x.City)
                .MaximumLength(60).WithMessage("City cannot exceed 60 characters.");

            RuleFor(x => x.FavoriteGenre)
                .MaximumLength(50).WithMessage("Favorite genre cannot exceed 50 characters.");
        }
    }
}
