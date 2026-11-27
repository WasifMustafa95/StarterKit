using Application.CQRS.Commands.UserDevice;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Validators.UserDevice
{
    public sealed class RegisterUserDeviceCommandValidator : AbstractValidator<RegisterUserDeviceCommand>
    {
        public RegisterUserDeviceCommandValidator()
        {
            RuleFor(command => command.DeviceToken)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Device token is required.")
                .MaximumLength(500)
                .WithMessage(
                    "Device token cannot exceed 500 characters.");

            RuleFor(command => command.DeviceId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Device ID is required.")
                .MaximumLength(200)
                .WithMessage(
                    "Device ID cannot exceed 200 characters.");

            RuleFor(command => command.Platform)
                .IsInEnum()
                .WithMessage(
                    "A valid device platform is required.");

            RuleFor(command => command.DeviceName)
                .MaximumLength(200)
                .When(command =>
                    !string.IsNullOrWhiteSpace(
                        command.DeviceName))
                .WithMessage(
                    "Device name cannot exceed 200 characters.");

            RuleFor(command => command.AppVersion)
                .MaximumLength(50)
                .When(command =>
                    !string.IsNullOrWhiteSpace(
                        command.AppVersion))
                .WithMessage(
                    "App version cannot exceed 50 characters.");
        }
    }
}
