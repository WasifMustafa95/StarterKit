using Application.CQRS.Commands.Authentication;
using Application.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Validators.Authentication
{
    public class RegisterCommandValidator : AbstractValidator<RegisterUserCommand>
    {
        readonly IApplicationDbContext _context;

        public RegisterCommandValidator(IApplicationDbContext context)
        {
            _context = context;

            RuleFor(command => command.Username)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Username is required.")
                .MinimumLength(3)
                .WithMessage(
                    "Username must contain at least 3 characters.")
                .MaximumLength(50)
                .WithMessage(
                    "Username cannot exceed 50 characters.")
                .Matches(@"^[a-zA-Z0-9._-]+$")
                .WithMessage(
                    "Username may only contain letters, numbers, " +
                    "periods, underscores and hyphens.")
                .MustAsync(BeUniqueUsernameAsync)
                .WithMessage("Username is already taken.");

            RuleFor(command => command.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Email is required.")
                .MaximumLength(254)
                .WithMessage(
                    "Email cannot exceed 254 characters.")
                .EmailAddress()
                .WithMessage(
                    "A valid email address is required.")
                .MustAsync(BeUniqueEmailAsync)
                .WithMessage("Email is already registered.");

            RuleFor(command => command.Password)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Password is required.")
                .MinimumLength(8)
                .WithMessage(
                    "Password must contain at least 8 characters.")
                .MaximumLength(128)
                .WithMessage(
                    "Password cannot exceed 128 characters.");
        }

        private async Task<bool> BeUniqueUsernameAsync(
           string username,
           CancellationToken cancellationToken)
        {
            var normalizedUsername = username
                .Trim()
                .ToLowerInvariant();

            return !await _context.Users
                .AsNoTracking()
                .AnyAsync(
                    user => user.Username == normalizedUsername,
                    cancellationToken);
        }

        private async Task<bool> BeUniqueEmailAsync(
            string email,
            CancellationToken cancellationToken)
        {
            var normalizedEmail = email
                .Trim()
                .ToLowerInvariant();

            return !await _context.Users
                .AsNoTracking()
                .AnyAsync(
                    user => user.Email == normalizedEmail,
                    cancellationToken);
        }
    }
}
