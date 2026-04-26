using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Streams.Services
{
    // runs logic with a guaranteed seekable stream
    public static class StreamSafetyWrapper
    {
        public static async Task<TResult> WithSeekableStreamAsync<TResult>(
            Stream input,
            Func<Stream, Task<TResult>> action)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (action == null) throw new ArgumentNullException(nameof(action));

            Stream safeStream;

            if (input.CanSeek)
            {
                input.Seek(0, SeekOrigin.Begin);
                safeStream = input;
            }
            else
            {
                var ms = new MemoryStream();
                await input.CopyToAsync(ms);
                ms.Seek(0, SeekOrigin.Begin);
                safeStream = ms;
            }

            return await action(safeStream);
        }
    }
}
