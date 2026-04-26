using Azure;
using Azure.Data.Tables;
using SCS.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage
{
    // Ref: https://github.com/Azure/azure-sdk-for-net/tree/main/sdk/tables/Azure.Data.Tables/samples
    public class CSAzTableStorageClient
    {
        private TableServiceClient? _tblServiceClient;
        private TableClient? _tblClient;
        private string _tblServiceLog = "CSInfraServiceLog";

        private TableClient? _tblServiceProgressClient;
        private string _tblServiceProgress = "CSInfraServiceProgress";

        private TableClient? _tblSignalRClient;
        private string _tblSignalRLog = "CSSignalRLog";

        private int _logCounter = 0;
        private string _logSource = string.Empty;
        private string _contextId = string.Empty;

        public CSAzTableStorageClient(
            string storageUri, string accountName, string storageAccountKey)
        {
            _tblServiceClient = new TableServiceClient(
                new Uri(storageUri),
                new TableSharedKeyCredential(accountName, storageAccountKey));
        }
        public CSAzTableStorageClient(
            string storageUri, string accountName, string storageAccountKey,
            string methodName, string contextId)
        {
            _tblServiceClient = new TableServiceClient(
                new Uri(storageUri), 
                new TableSharedKeyCredential(accountName, storageAccountKey));

            _logSource = methodName;
            _contextId = contextId;
        }
        public CSAzTableStorageClient(string connectionString)
        {
            _tblServiceClient = new TableServiceClient(connectionString);
        }
        public async Task<string> LogServiceProgressAsync(string eventPublicId, string logMessage)
        {
            if (_tblServiceClient is not null)
            {
                _tblClient = _tblServiceClient.GetTableClient(_tblServiceLog);
                _tblClient.CreateIfNotExists();

                /* Ref:
                 * https://learn.microsoft.com/en-us/dotnet/api/system.datetime.ticks?view=net-6.0
                 * https://www.isjw.uk/post/azure/azure-table-storage-order/ 
                 * https://stackoverflow.com/questions/9887371/azure-table-storage-order-by
                 */

                DateTime centuryBegin = new DateTime(2001, 1, 1);
                DateTime currentDate = DateTime.Now;

                long elapsedTicks = currentDate.Ticks - centuryBegin.Ticks;

                var randomPublicId = new RandomPublicId();
                string rKey =
                    string.Concat(
                        elapsedTicks.ToString(),
                        ":", (_logCounter++).ToString() + ":",
                        Guid.NewGuid().ToString());

                _tblClient.AddEntity(
                    new TableEntity(
                        partitionKey: _contextId, 
                        rowKey: rKey)
                    {
                        { "Source" , _logSource },
                        { "EventID" , eventPublicId },
                        { "Message" , logMessage }
                    }
                );
                Console.WriteLine($"{_contextId} : {eventPublicId} : {logMessage}");
            }
            return "Ok";
        }
        public async Task<string> LogServiceProgressAsync(string rKey, string eventPublicId, int totalSteps, int currentStep)
        {
            if (_tblServiceClient is not null)
            {
                _tblClient = _tblServiceClient.GetTableClient(_tblServiceProgress);
                _tblClient.CreateIfNotExists();

                await _tblClient.UpsertEntityAsync(
                    new TableEntity(
                        partitionKey: _contextId,
                        rowKey: rKey)
                    {
                        { "TotalSteps" , totalSteps },
                        { "CurrentStep" , currentStep }
                    }
                );
                Console.WriteLine($"{_contextId} : {eventPublicId} : Completed {currentStep}/{totalSteps} steps");
            }
            return "Ok";
        }
        public async Task<string> LogSignalRLogAsync(string userName, string connectionId)
        {
            if (_tblServiceClient is not null)
            {
                _tblSignalRClient = _tblServiceClient.GetTableClient(_tblSignalRLog);
                _tblSignalRClient.CreateIfNotExists();

                DateTime centuryBegin = new DateTime(2001, 1, 1);
                DateTime currentDate = DateTime.Now;

                long elapsedTicks = currentDate.Ticks - centuryBegin.Ticks;

                var randomPublicId = new RandomPublicId();
                string rKey =
                    string.Concat(
                        elapsedTicks.ToString(),
                        ":", (_logCounter++).ToString() + ":",
                        Guid.NewGuid().ToString());

                await _tblSignalRClient.UpsertEntityAsync(
                    new TableEntity(
                        partitionKey: _contextId,
                        rowKey: rKey)
                    {
                        { "UserName" , userName },
                        { "ConnectionId" , connectionId }
                    }
                );
                //Console.WriteLine($"{_contextId} : {eventPublicId} : Completed {currentStep}/{totalSteps} steps");
            }
            return "Ok";
        }
        public async Task<List<TableEntity>> SearchServiceProgressLogAsync(string eventPublicId)
        {
            // Ref: https://stackoverflow.com/questions/68772240/how-to-filter-the-query-result-for-pagination-in-tableclient-queryasync-azure

            List<TableEntity> serviceProgressList = new List<TableEntity>();

            if (_tblServiceClient is not null)
            {
                _tblClient = _tblServiceClient.GetTableClient(_tblServiceLog);
                _tblClient.CreateIfNotExists();

                // https://stackoverflow.com/questions/25830486/possible-to-order-by-rowkey-in-azure-table-storage
                
                AsyncPageable<TableEntity> queryResultsMaxPerPage = _tblClient.QueryAsync<TableEntity>(filter: $"EventID eq '{eventPublicId}'", maxPerPage: 100);
                await foreach (Page<TableEntity> page in queryResultsMaxPerPage.AsPages())
                {
                    foreach (TableEntity intRequest in page.Values)
                    {
                        serviceProgressList.Add(intRequest);
                    }
                }
            }
            return serviceProgressList;
        }
    }
}
