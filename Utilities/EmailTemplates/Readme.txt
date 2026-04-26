// DI Setup Example (for host application)
// services.AddSingleton<IEmailRenderer, RazorRenderer>();
// services.AddSingleton<IEmailTemplateStore>(sp => new AzureBlobEmailTemplateStore(blobConnStr, containerName));
// services.AddSingleton<IEmailQueueService>(sp => new EmailQueueAzureServiceBus(sbConnStr, queueName));

// Sample Razor Email Template: AccountRegistration.en.cshtml
@model dynamic

<h2>Welcome, @Model.FirstName!</h2>
<p>Thanks for registering with us. Please confirm your account using the link below:</p>
<p><a href="@Model.ConfirmationLink">Confirm Account</a></p>
<p>– The ClaimsGENIE Team</p>