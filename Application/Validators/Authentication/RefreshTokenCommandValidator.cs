using Application.CQRS.Commands.Authentication;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Validators.Authentication
{
    public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
    {
        public RefreshTokenCommandValidator()
        {
            RuleFor(command => command.SessionId)
                .NotEmpty()
                .WithMessage("Session ID is required.");

            RuleFor(command => command.RefreshToken)
                .NotEmpty()
                .WithMessage("Refresh token is required.")
                .MaximumLength(500)
                .WithMessage(
                    "Refresh token is invalid.");
        }
    }
}
