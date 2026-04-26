using Azure.Storage.Blobs.Models;
using CS.Base.Enums.MicrosoftDocument.Word;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(ParagraphBlock), "paragraph")]
    [JsonDerivedType(typeof(HeadingBlock), "heading")]
    [JsonDerivedType(typeof(ListBlock), "list")]
    [JsonDerivedType(typeof(TableBlock), "table")]
    public abstract class Block
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public int Order { get; set; }

        public BlockType Type { get; set; }

        public BlockMetadata Metadata { get; set; } = new();
    }
}
