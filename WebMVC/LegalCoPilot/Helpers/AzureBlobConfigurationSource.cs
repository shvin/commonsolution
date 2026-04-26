namespace LegalCoPilot.Helpers
{
    public class AzureBlobConfigurationSource : IConfigurationSource
    {
        public required string ConnectionString { get; init; }
        public required string ContainerName { get; init; }
        public required string BlobName { get; init; }

        public IConfigurationProvider Build(IConfigurationBuilder builder)
            => new AzureBlobConfigurationProvider(
                ConnectionString,
                ContainerName,
                BlobName);
    }
}
