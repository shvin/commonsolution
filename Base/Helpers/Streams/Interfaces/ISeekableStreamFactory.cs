using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Streams.Interfaces
{
    // ensures stream is seekable
    public interface ISeekableStreamFactory
    {
        Stream EnsureSeekable(Stream input);
    }
}
