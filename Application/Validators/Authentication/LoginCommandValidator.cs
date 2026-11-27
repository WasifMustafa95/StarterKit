using Application.CQRS.Commands.Authentication;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Validators.Authentication
{
    public class LoginCommandValidator : AbstractValidator<LoginUserCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(command => command.UsernameOrEmail)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Username or email is required.")
                .MaximumLength(254)
                .WithMessage(
                    "Username or email cannot exceed 254 characters.");

            RuleFor(command => command.Password)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Password is required.")
                .MaximumLength(128)
                .WithMessage(
                    "Password cannot exceed 128 characters.");

            RuleFor(command => command.ClientType)
                .IsInEnum()
                .WithMessage("A valid client type is required.");

            RuleFor(command => command.DeviceId)
                .NotEmpty()
                .When(command =>
                    command.ClientType ==
                    Domain.Enums.SessionClientType.Mobile)
                .WithMessage(
                    "Device ID is required for mobile login.");

            RuleFor(command => command.DeviceId)
                .MaximumLength(200)
                .When(command =>
                    !string.IsNullOrWhiteSpace(command.DeviceId))
                .WithMessage(
                    "Device ID cannot exceed 200 characters.");
        }
    }
}
