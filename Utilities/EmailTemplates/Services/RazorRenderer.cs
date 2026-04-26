using CS.Utilities.EmailTemplates.Interfaces;
using CS.Utilities.EmailTemplates.Models;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.Extensions.Logging;
using RazorLight;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace CS.Utilities.EmailTemplates.Services
{
    public class RazorRenderer : IEmailRenderer
    {
        private readonly RazorLightEngine _engine;
        private readonly IEmailTemplateStore _templateStore;
        private readonly ILogger<RazorRenderer> _logger;

        public RazorRenderer(IEmailTemplateStore templateStore, ILogger<RazorRenderer> logger)
        {
            _templateStore = templateStore;
            _logger = logger;
            _engine = new RazorLightEngineBuilder()
                //.UseFileSystemProject(Path.Combine(AppContext.BaseDirectory, "EmailTemplates"))
                .UseMemoryCachingProvider()
                .Build();
        }

        public async Task<RenderedEmail> RenderAsync<TModel>(string templateName, TModel model, string culture/*string templateName, object model, string locale*/)
        {
            // Get the Razor template content from the store
            var templateKey = $"{templateName}.{culture}.cshtml";

            //var fullPath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates", templateKey);
            string templateContent = await _templateStore.GetTemplateContentAsync(templateName, culture);
            if (string.IsNullOrWhiteSpace(templateContent))
                throw new InvalidOperationException($"Template not found: {templateKey}");

           /* if (!File.Exists(fullPath))
            {
                _logger.LogError("Email template not found: {Path}", fullPath);
                throw new FileNotFoundException($"Template not found: {templateKey}");
            }*/

            var htmlBody = await _engine.CompileRenderStringAsync<TModel>(templateKey, templateContent, model);

            //var subject = GetSubjectFromModel(model) ?? "No Subject";
            var subject = ExtractComment(htmlBody, "Subject");
            
            var text = ExtractComment(htmlBody, "TextBody");

            return new RenderedEmail
            {
                Subject = subject ?? "No Subject",
                HtmlBody = htmlBody,
                TextBody = text
            };
        }
        private string? ExtractComment(string html, string key)
        {
            var marker = $"<!-- {key}:";
            var startIndex = html.IndexOf(marker);
            if (startIndex == -1) return null;

            var endIndex = html.IndexOf("-->", startIndex);
            if (endIndex == -1) return null;

            var valueStart = startIndex + marker.Length;
            return html.Substring(valueStart, endIndex - valueStart).Trim();
        }
        private string? GetSubjectFromModel(object model)
        {
            var prop = model.GetType().GetProperty("Subject", BindingFlags.Public | BindingFlags.Instance);
            return prop?.GetValue(model)?.ToString();
        }
    }
}
