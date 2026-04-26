using CS.Infra.Pinecone;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.RAGCore.Extensions
{
    public static class RAGExtensions
    {
        public static IServiceCollection AddRAGServices(this IServiceCollection services)
        {
            services.AddScoped<PineconeRagService>();

            return services;
        }
    }
}
