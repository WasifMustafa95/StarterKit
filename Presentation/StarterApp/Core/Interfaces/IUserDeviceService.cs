using Shared.Models.UserDevice;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Core.Interfaces
{
    public interface IUserDeviceService
    {
        Task RegisterDeviceAsync(RegisterUserDeviceRequest registerUserDevice);
    }
}
