using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Common.Models
{
    public class ApiResult
    {
        public bool IsSuccess { get; set; }
        public bool RequiresLogin { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public Dictionary<string, string> Errors { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public static ApiResult Success()
        {
            return new ApiResult
            {
                IsSuccess = true
            };
        }

        public static ApiResult Failure(string errorMessage, Dictionary<string, string>? errors = null)
        {
            return new ApiResult
            {
                IsSuccess = false,
                ErrorMessage = errorMessage,
                Errors = errors ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };
        }

        public static ApiResult AuthenticationRequired(string message = "Your session has expired.")
        {
            return new ApiResult
            {
                IsSuccess = false,
                RequiresLogin = true,
                ErrorMessage = message
            };
        }
    }

    public class ApiResult<T> : ApiResult
    {
        public T? Data { get; set; }

        public static ApiResult<T> Success(T? data)
        {
            return new ApiResult<T>
            {
                IsSuccess = true,
                Data = data
            };
        }

        public static new ApiResult<T> Failure(string errorMessage, Dictionary<string, string>? errors = null)
        {
            return new ApiResult<T>
            {
                IsSuccess = false,
                ErrorMessage = errorMessage,
                Errors = errors ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };
        }

        public static new ApiResult<T> AuthenticationRequired(string message = "Your session has expired.")
        {
            return new ApiResult<T>
            {
                IsSuccess = false,
                RequiresLogin = true,
                ErrorMessage = message
            };
        }
    }
}
