using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterApp.Features.Auth.ViewModels;

namespace StarterApp.Features.Auth.Validators
{
    public class LoginValidator : AbstractValidator<AuthenticationViewModel>
    {
        public LoginValidator()
        {
            RuleFor(x => x.LoginUsernameOrEmail)
                .NotEmpty().WithMessage("Username is required.");

            RuleFor(x => x.LoginPassword)
                .NotEmpty().WithMessage("Password is required.");
        }
    }
}
