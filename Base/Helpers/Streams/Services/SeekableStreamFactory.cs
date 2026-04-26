using CS.Base.Helpers.Streams.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Streams.Services
{
    public class SeekableStreamFactory : ISeekableStreamFactory
    {
        public Stream EnsureSeekable(Stream input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            if (input.CanSeek)
            {
                input.Seek(0, SeekOrigin.Begin);
                return input;
            }

            var memoryStream = new MemoryStream();
            input.CopyTo(memoryStream);
            memoryStream.Seek(0, SeekOrigin.Begin);
            return memoryStream;
        }
    }
}
