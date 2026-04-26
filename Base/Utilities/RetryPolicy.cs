using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Utilities
{
    /// <summary>
    /// Generic exponential-backoff retry helpers.
    /// Overload #1 retries on EXCEPTIONS.
    /// Overload #2 retries based on the returned RESULT via a shouldRetry predicate.
    /// </summary>
    public static class RetryPolicy
    {
        // Retry on exceptions (HttpRequestException, TaskCanceledException/timeout by default)
        public static async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> operation,
            int maxRetries = 3,
            int initialDelayMs = 500,
            Func<Exception, bool>? isTransient = null)
        {
            var delay = initialDelayMs;

            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex) when (IsTransient(ex, isTransient))
                {
                    if (attempt >= maxRetries) throw;

                    await Task.Delay(delay);
                    delay *= 2; // exponential backoff
                }
            }
        }

        // Retry based on the RESULT (useful when your HTTP wrapper catches errors and returns a result object)
        public static async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> operation,
            Func<T, bool> shouldRetry,
            int maxRetries = 3,
            int initialDelayMs = 500)
        {
            var delay = initialDelayMs;

            for (var attempt = 0; ; attempt++)
            {
                var result = await operation();

                if (!shouldRetry(result) || attempt >= maxRetries)
                    return result;

                await Task.Delay(delay);
                delay *= 2;
            }
        }

        private static bool IsTransient(Exception ex, Func<Exception, bool>? custom)
        {
            if (custom != null && custom(ex)) return true;

            return ex is HttpRequestException
                || ex is TaskCanceledException
                || ex is TimeoutException;
        }
    }
}
