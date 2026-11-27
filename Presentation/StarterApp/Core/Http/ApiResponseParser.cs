using StarterApp.Common.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace StarterApp.Core.Http
{
    internal static class ApiResponseParser
    {
        public static ApiResult<T> BuildFailure<T>(string responseContent, string fallbackMessage)
        {
            if (string.IsNullOrWhiteSpace(responseContent))
            {
                return ApiResult<T>.Failure(fallbackMessage);
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(responseContent);

                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    return ApiResult<T>.Failure(fallbackMessage);
                string message = GetMessage(root, fallbackMessage);
                Dictionary<string, string> errors = GetErrors(root);

                return ApiResult<T>.Failure(message, errors);
            }
            catch (JsonException)
            {
                return ApiResult<T>.Failure(fallbackMessage);
            }
        }

        private static string GetMessage(JsonElement root, string fallbackMessage)
        {
            if ((root.TryGetProperty("message", out JsonElement messageElement) || root.TryGetProperty("title", out messageElement)) &&
                messageElement.ValueKind == JsonValueKind.String)
            {
                string? message = messageElement.GetString();

                if (!string.IsNullOrWhiteSpace(message))
                {
                    return message;
                }
            }

            return fallbackMessage;
        }

        private static Dictionary<string, string> GetErrors(JsonElement root)
        {
            var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (!root.TryGetProperty("errors", out JsonElement errorsElement))
            {
                return errors;
            }

            if (errorsElement.ValueKind != JsonValueKind.Object)
            {
                return errors;
            }

            foreach (JsonProperty property in errorsElement.EnumerateObject())
            {
                string errorMessage = GetErrorMessage(property.Value);

                if (!string.IsNullOrWhiteSpace(errorMessage))
                {
                    errors[property.Name] = errorMessage;
                }
            }

            return errors;
        }

        private static string GetErrorMessage(JsonElement errorElement)
        {
            if (errorElement.ValueKind == JsonValueKind.Array)
            {
                string[] messages = errorElement
                    .EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString())
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .Select(message => message!)
                    .ToArray();

                return string.Join(Environment.NewLine, messages);
            }

            if (errorElement.ValueKind == JsonValueKind.String)
            {
                return errorElement.GetString() ?? string.Empty;
            }

            return string.Empty;
        }
    }
}
