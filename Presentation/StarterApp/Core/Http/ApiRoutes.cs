using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Core.Http
{
    public static class ApiRoutes
    {
        public static class Auth
        {
            private const string Base = "api/Auth";

            public const string CreateUser = $"{Base}/CreateUser";
            public const string Authenticate = $"{Base}/Authenticate";
            public const string ForgotPassword = $"{Base}/ForgotPassword";
            public const string VerifyResetCode = $"{Base}/VerifyResetCode";
            public const string ResetPassword = $"{Base}/ResetPassword";
            public const string RefreshTokens = $"{Base}/RefreshTokens";
            public const string Logout = $"{Base}/Logout";
        }

        public static class UserDevices
        {
            private const string Base = "api/UserDevice";
            public const string Register = $"{Base}/devices";
        }
    }
}
