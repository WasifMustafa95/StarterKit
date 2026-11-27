using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Core.Interfaces
{
    public interface ISecureStorageService
    {
        Task SetAsync(string key, string value);
        Task SetAsync<T>(string key, T value);
        Task<string?> GetAsync(string key);
        Task<T?> GetAsync<T>(string key);
        Task RemoveAsync(string key);
        Task RemoveAllAsync();
    }
}
