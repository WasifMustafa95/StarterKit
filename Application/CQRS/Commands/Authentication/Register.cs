using Application.DTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Requests;

namespace Application.CQRS.Commands.Authentication
{
    public record RegisterUserCommand(string Username,
                                      string Email,
                                      string Password) : IRequest<Guid>;

    public class RegisterUserCommandHandler(IPasswordService _passwordService,
                                            IUserRepository _userRepository) : IRequestHandler<RegisterUserCommand, Guid>
    {
        public async Task<Guid> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            var normalizedUsername = request.Username.Trim().ToLowerInvariant();

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var user = new Domain.Entities.User
            {
                UserId = Guid.NewGuid(),
                Username = normalizedUsername,
                Email = normalizedEmail,
                CreatedAt = DateTime.UtcNow,
                Role = UserRole.User,
                IsActive = true
            };

            user.PasswordHash = _passwordService.HashPassword(user, request.Password);

            await _userRepository.AddAsync(user, cancellationToken);

            return user.UserId;
        }
    }
}
