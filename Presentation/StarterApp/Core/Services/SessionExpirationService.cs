using StarterApp.Common.Constants;
using StarterApp.Core.Interfaces;
using StarterKit.Shared.Models.Auth.Responses;
using System;
using System.Collections.Generic;
using System.Text;

namespace StarterApp.Core.Services
{
    public sealed class SessionExpirationService(ISecureStorageService secureStorageService) : ISessionExpirationService
    {
        private readonly SemaphoreSlim _expirationLock = new(1, 1);

        public async Task ExpireSessionAsync(string message = "Your session has expired. Please log in again.", Guid? expectedSessionId = null)
        {
            await _expirationLock.WaitAsync();

            try
            {
                var session = await secureStorageService.GetAsync<UserResponse>(GlobalConstants.UserSession);

                // Another failed request already cleared the session
                // and displayed the popup.
                if (session is null || (expectedSessionId.HasValue && session.SessionId != expectedSessionId.Value))
                {
                    return;
                }

                await secureStorageService.RemoveAsync(GlobalConstants.UserSession);

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (Shell.Current is null)
                    {
                        return;
                    }

                    await Shell.Current.GoToAsync("//MainPage");

                    await Shell.Current.DisplayAlertAsync("Session expired", message, "OK");
                });
            }
            finally
            {
                _expirationLock.Release();
            }
        }
    }
}
