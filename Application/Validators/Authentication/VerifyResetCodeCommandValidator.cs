using Application.CQRS.Commands.Authentication;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Validators.Authentication
{
    public class VerifyResetCodeCommandValidator : AbstractValidator<VerifyResetCodeCommand>
    {
        public VerifyResetCodeCommandValidator()
        {
            RuleFor(command => command.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Email is required.")
                .MaximumLength(254)
                .WithMessage(
                    "Email cannot exceed 254 characters.")
                .EmailAddress()
                .WithMessage(
                    "A valid email address is required.");

            RuleFor(command => command.Code)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Reset code is required.")
                .Matches(@"^\d{6}$")
                .WithMessage(
                    "Reset code must contain exactly 6 digits.");
        }
    }
}
