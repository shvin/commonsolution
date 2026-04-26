using CS.Base.Common;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Helpers
{
    public static class EntityMapperHelper
    {
        /// <summary>
        /// Maps values from a structured extraction object (e.g., from AI) to a domain entity.
        /// Supports string, DateTime, double, int, and bool mapping.
        /// Logs any skipped properties (missing or null) for traceability.
        /// </summary>
        public static TEntity MapExtractionToEntity<TExtraction, TEntity>(
            TExtraction extraction,
            TEntity entity,
            ILogger logger)
            where TEntity : class, new()
        {
            if (extraction == null)
                throw new ArgumentNullException(nameof(extraction));

            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            var extractionProps = typeof(TExtraction).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var entityProps = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var eProp in entityProps)
            {
                if (eProp.Name is "PartitionKey" or "RowKey" or "Timestamp" or "ETag" or "PublicId" or "CreatedBy" or "CreatedOn")
                {
                    continue;
                }

                var extractionProp = Array.Find(extractionProps, p => p.Name.Equals(eProp.Name, StringComparison.OrdinalIgnoreCase));

                if (extractionProp == null)
                {
                    logger.LogDebug("No matching property found in extraction object for '{PropertyName}'. Skipping.", eProp.Name);
                    continue;
                }

                var extractionValueObj = extractionProp.GetValue(extraction);

                if (extractionValueObj == null)
                {
                    logger.LogDebug("Extraction property '{PropertyName}' is null. Skipping.", eProp.Name);
                    continue;
                }

                // Handle StringField
                if (extractionValueObj is StringField strField)
                {
                    if (!string.IsNullOrWhiteSpace(strField.Value))
                    {
                        if (eProp.PropertyType == typeof(DateTime))
                        {
                            if (DateTime.TryParse(strField.Value, out var dateValue))
                            {
                                eProp.SetValue(entity, dateValue);
                            }
                            else
                            {
                                logger.LogDebug("Failed to parse DateTime for '{PropertyName}'. Value: '{Value}'.", eProp.Name, strField.Value);
                            }
                        }
                        else if (eProp.PropertyType == typeof(bool))
                        {
                            if (bool.TryParse(strField.Value, out var boolValue))
                            {
                                eProp.SetValue(entity, boolValue);
                            }
                            else
                            {
                                logger.LogDebug("Failed to parse bool for '{PropertyName}'. Value: '{Value}'.", eProp.Name, strField.Value);
                            }
                        }
                        else if (eProp.PropertyType == typeof(int))
                        {
                            if (int.TryParse(strField.Value, out var intValue))
                            {
                                eProp.SetValue(entity, intValue);
                            }
                            else
                            {
                                logger.LogDebug("Failed to parse int for '{PropertyName}'. Value: '{Value}'.", eProp.Name, strField.Value);
                            }
                        }
                        else if (eProp.PropertyType == typeof(string))
                        {
                            eProp.SetValue(entity, strField.Value);
                        }
                    }
                    else
                    {
                        logger.LogDebug("Extraction property '{PropertyName}' is empty. Skipping.", eProp.Name);
                    }
                }
                // Handle NumericField
                else if (extractionValueObj is NumericField numField)
                {
                    if (eProp.PropertyType == typeof(double))
                    {
                        eProp.SetValue(entity, numField.Value);
                    }
                    else if (eProp.PropertyType == typeof(int))
                    {
                        eProp.SetValue(entity, Convert.ToInt32(numField.Value));
                    }
                }
                else
                {
                    logger.LogDebug("Unsupported extraction type for '{PropertyName}'. Skipping.", eProp.Name);
                }
            }

            return entity;
        }
    }

    // Below code does not handle missing props and has no logger
    /*public static class EntityMapperHelper
    {
        /// <summary>
        /// Maps values from a structured extraction object (e.g., from AI) to a domain entity.
        /// Supports string, DateTime, double, int, and bool mapping.
        /// </summary>
        public static TEntity MapExtractionToEntity<TExtraction, TEntity>(
            TExtraction extraction,
            TEntity entity)
            where TEntity : class, new()
        {
            if (extraction == null)
                throw new ArgumentNullException(nameof(extraction));

            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            var extractionProps = typeof(TExtraction).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var entityProps = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var eProp in entityProps)
            {
                // Skip system or special fields
                if (eProp.Name is "PartitionKey" or "RowKey" or "Timestamp" or "ETag" or "PublicId" or "CreatedBy" or "CreatedOn")
                {
                    continue;
                }

                var extractionProp = Array.Find(extractionProps, p => p.Name.Equals(eProp.Name, StringComparison.OrdinalIgnoreCase));
                if (extractionProp != null)
                {
                    var extractionValueObj = extractionProp.GetValue(extraction);

                    Console.WriteLine($"extractionValueObj.GetType().FullName: {extractionValueObj.GetType().FullName}");
                    Console.WriteLine($"extractionValueObj.GetType().Assembly.FullName: {extractionValueObj.GetType().Assembly.FullName}");

                    Console.WriteLine($"typeof(StringField).FullName: {typeof(StringField).FullName}");
                    Console.WriteLine($"typeof(StringField).Assembly.FullName: {typeof(StringField).Assembly.FullName}");


                    if (extractionValueObj is StringField strField)
                    {
                        if (!string.IsNullOrWhiteSpace(strField.Value))
                        {
                            if (eProp.PropertyType == typeof(DateTime))
                            {
                                if (DateTime.TryParse(strField.Value, out var dateValue))
                                {
                                    eProp.SetValue(entity, dateValue);
                                }
                            }
                            else if (eProp.PropertyType == typeof(bool))
                            {
                                if (bool.TryParse(strField.Value, out var boolValue))
                                {
                                    eProp.SetValue(entity, boolValue);
                                }
                            }
                            else if (eProp.PropertyType == typeof(int))
                            {
                                if (int.TryParse(strField.Value, out var intValue))
                                {
                                    eProp.SetValue(entity, intValue);
                                }
                            }
                            else if (eProp.PropertyType == typeof(string))
                            {
                                eProp.SetValue(entity, strField.Value);
                            }
                        }
                    }
                    else if (extractionValueObj is NumericField numField)
                    {
                        if (eProp.PropertyType == typeof(double))
                        {
                            eProp.SetValue(entity, numField.Value);
                        }
                        else if (eProp.PropertyType == typeof(int))
                        {
                            eProp.SetValue(entity, Convert.ToInt32(numField.Value));
                        }
                    }
                }
            }

            return entity;
        }
    }*/
}
