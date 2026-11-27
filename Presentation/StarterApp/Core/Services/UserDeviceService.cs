using Shared.Models.UserDevice;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterApp.Core.Http;
using StarterApp.Core.Interfaces;

namespace StarterApp.Core.Services
{
    public class UserDeviceService(ApiClient _apiClient) : IUserDeviceService
    {
        public async Task RegisterDeviceAsync(RegisterUserDeviceRequest registerUserDevice)
        {
            await _apiClient.PostAsync<RegisterUserDeviceRequest, object>(
                ApiRoutes.UserDevices.Register,
                registerUserDevice);
        }
    }
}
