using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CS.Domain.DBEntities.Integration;
using CS.Domain.DBEntities.ClaimsAssistant;
using CS.Domain.DBEntities.SaaS;
using CS.Domain.DBEntities.OLD;

namespace CS.Infrastructure.Database
{
    public class CIGDbContext : DbContext
    {
        public CIGDbContext(DbContextOptions<CIGDbContext> options) : base(options) { }

        public DbSet<Organization> Organization { get; set; }
        public DbSet<Feature> Feature { get; set; }
        public DbSet<Plan> Plan { get; set; }
        public DbSet<PlanFeature> PlanFeature { get; set; }

        public DbSet<EventType> EventType{ get; set; }
        public DbSet<Publisher> Publisher { get; set; }
        public DbSet<Processor> Processor { get; set; }
        public DbSet<Subscriber> Subscriber { get; set; }
        public DbSet<Event> Event { get; set; }
        public DbSet<EventAdditionalProperties> EventAdditionalProperties { get; set; }
        public DbSet<EventLog> EventLog { get; set; }

        public DbSet<ChatGPTMessage> ChatGPTMessage { get; set; }

        public DbSet<DocumentUpload> DocumentUpload { get; set; }
        public DbSet<Events> Events { get; set; }
        public DbSet<AIProcessingResult> AIProcessingResult { get; set; }
        public DbSet<ViewAIProcessingResult> ViewAIProcessingResult { get; set; }
        public DbSet<EmailMessage> EmailMessage { get; set; }
        public DbSet<EmailMessageAttachment> EmailMessageAttachment { get; set; }
        public DbSet<AssessmentContent> AssessmentContent { get; set; }
        public DbSet<AssessmentContentItem> AssessmentContentItem { get; set; }
        public DbSet<PricingContentItem> PricingContentItem { get; set; }
        public DbSet<ChatCompletionLog> ChatCompletionLog { get; set; }
        public DbSet<AdobeSignLog> AdobeSignLog { get; set; }
        public DbSet<AdobeWebhookLog> AdobeWebhookLog { get; set; }
        public DbSet<Api> Api { get; set; }
        public DbSet<ApiPath> ApiPath { get; set; }
        public DbSet<ApplicationUser> ApplicationUser { get; set; }
        
        public DbSet<Workflow> Workflow { get; set; }
        
        public DbSet<Subscription> Subscription { get; set; }
        public DbSet<InventoryHeader> InventoryHeader { get; set; }
        public DbSet<InventoryLine> InventoryLine { get; set; }
        public DbSet<InventoryLineQuote> InventoryLineQuote { get; set; }
        public DbSet<InventoryLKQSearch> InventoryLKQSearch { get; set; }
        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.HasDefaultSchema("CS");
            mb.Entity<Events>().HasNoKey();
            mb.Entity<ViewAIProcessingResult>().HasNoKey();
        }
    }
}