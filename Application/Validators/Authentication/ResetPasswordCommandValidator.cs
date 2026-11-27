using Application.CQRS.Commands.Authentication;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Validators.Authentication
{
    public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
    {
        public ResetPasswordCommandValidator()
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

            RuleFor(command => command.NewPassword)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("New password is required.")
                .MinimumLength(12)
                .WithMessage(
                    "New password must contain at least 12 characters.")
                .MaximumLength(128)
                .WithMessage(
                    "New password cannot exceed 128 characters.");
        }
    }
}
