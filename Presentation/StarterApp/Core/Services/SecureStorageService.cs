using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using StarterApp.Core.Interfaces;

namespace StarterApp.Core.Services
{
    public class SecureStorageService : ISecureStorageService
    {
        public async Task SetAsync(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be null or empty.", nameof(key));

            await SecureStorage.Default.SetAsync(key, value);
        }

        public async Task<string?> GetAsync(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be null or empty.", nameof(key));

            try
            {
                return await SecureStorage.Default.GetAsync(key);
            }
            catch
            {
                return null;
            }
        }

        public async Task SetAsync<T>(string key, T value)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be empty.", nameof(key));

            if (value is null)
                throw new ArgumentNullException(nameof(value));

            var json = JsonSerializer.Serialize(value, JsonSerializerOptions.Default);
            await SecureStorage.Default.SetAsync(key, json);
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be empty.", nameof(key));

            try
            {
                var json = await SecureStorage.Default.GetAsync(key);

                if (string.IsNullOrWhiteSpace(json))
                    return default;

                return JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Default);
            }
            catch
            {
                return default;
            }
        }

        public Task RemoveAsync(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key cannot be null or empty.", nameof(key));

            SecureStorage.Default.Remove(key);
            return Task.CompletedTask;
        }

        public Task RemoveAllAsync()
        {
            SecureStorage.Default.RemoveAll();
            return Task.CompletedTask;
        }
    }
}
