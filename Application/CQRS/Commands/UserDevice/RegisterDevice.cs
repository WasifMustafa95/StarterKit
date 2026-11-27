using Application.Interfaces;
using Application.Interfaces.Services.Authentication;
using Application.Interfaces.Services.Email;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shared.Models.UserDevice;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.CQRS.Commands.UserDevice
{
    public record RegisterUserDeviceCommand(string DeviceToken,
                                            DevicePlatform Platform,
                                            string DeviceId,
                                            string? DeviceName,
                                            string? AppVersion) : IRequest;

    public class RegisterUserDeviceCommandHandler(IApplicationDbContext context,
                                              ICurrentUserService currentUserService) : IRequestHandler<RegisterUserDeviceCommand>
    {
        public async Task Handle(RegisterUserDeviceCommand request, CancellationToken cancellationToken)
        {
            var userId = currentUserService.UserId;
            var now = DateTime.UtcNow;

            var normalizedDeviceId = request.DeviceId.Trim();
            var normalizedDeviceToken = request.DeviceToken.Trim();


            var existingDevice = await context.UserDevices
                .SingleOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.DeviceId == normalizedDeviceId,
                    cancellationToken);

            if (existingDevice is null)
            {
                var device = new Domain.Entities.UserDevice
                {
                    UserDeviceId = Guid.NewGuid(),
                    UserId = userId,
                    DeviceToken = normalizedDeviceToken,
                    Platform = request.Platform,
                    DeviceId = normalizedDeviceId,
                    DeviceName = NormalizeOptional(
                    request.DeviceName),
                    AppVersion = NormalizeOptional(
                    request.AppVersion),
                    IsActive = true,
                    CreatedAt = now,
                    LastUsedAt = now
                };

                await context.UserDevices.AddAsync(device, cancellationToken);
            }
            else
            {
                existingDevice.DeviceToken = normalizedDeviceToken;
                existingDevice.Platform = request.Platform;
                existingDevice.DeviceName = NormalizeOptional(request.DeviceName);
                existingDevice.AppVersion = NormalizeOptional(request.AppVersion);
                existingDevice.IsActive = true;
                existingDevice.LastUsedAt = now;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }
    }
}
