using System;
using System.Collections.Generic;
using System.Text;

namespace StarterApp.Core.Interfaces
{
    public interface ISessionExpirationService
    {
        Task ExpireSessionAsync(string message = "Your session has expired. Please log in again.", Guid? expectedSessionId = null);
    }
}
