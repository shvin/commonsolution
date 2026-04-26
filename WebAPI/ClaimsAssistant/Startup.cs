using CS.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using CS.Common.Infrastructure.JwtAuthentication;
using Microsoft.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using BC.NetCore.IntegrationServices.Models;

namespace CS.WebAPI.ClaimsManager
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }
        public IConfiguration Configuration { get; }
        public Microsoft.AspNetCore.Hosting.IHostingEnvironment Env { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<CIGDbContext>(o => o.UseSqlServer(Configuration["CS_CIG_DbConnectionString"]));
            services.AddDbContext<CMDbContext>(o => o.UseSqlServer(Configuration["CS_CM_DbConnectionString"]));
            services.AddDbContext<IntSvcsContext>(o => o.UseSqlServer(Configuration["CS_CIG_DbConnectionString"]));

            services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = null;
                }); 
            
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Event API", Version = "v1" });
            });
            
            services.AddRouting(options =>
            {
                options.AppendTrailingSlash = true;
                options.LowercaseUrls = true;
            });

            services.AddApiVersioning(config =>
            {
                config.DefaultApiVersion = new ApiVersion(1, 0);
                config.AssumeDefaultVersionWhenUnspecified = true;
                config.ReportApiVersions = true;
            });
/*
            var jwt = Configuration.GetSection("Jwt");

            var issuer = jwt["Issuer"];
            var aud = jwt["Audience"];
            var secretKey = jwt["SecretKey"];
            var _signingKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));

            services.Configure<JwtIssuerOptions>(options =>
            {
                options.Issuer = issuer;
                options.Audience = aud;
                options.SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
            });

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = aud,
                IssuerSigningKey = _signingKey
            };
*/
/*
            services.AddAuthentication()
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = tokenValidationParameters;

                    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            context.Exception = new UnauthorizedAccessException();

                            return Task.FromResult(context);
                        },
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];

                            return Task.CompletedTask;
                        },
                        OnTokenValidated = context =>
                        {
                            // Add the access_token as a claim, as we may actually need it
                            var accessToken = context.SecurityToken as JwtSecurityToken;
                            if (accessToken != null)
                            {
                                *//*ClaimsIdentity identity = context.Ticket.Principal.Identity as ClaimsIdentity;
								if (identity != null)
								{
									identity.AddClaim(new Claim("access_token", accessToken.RawData));
								}*//*
                            }

                            return Task.CompletedTask;
                        },
                        OnChallenge = async (context) =>
                        {
                            context.Response.StatusCode = 401;
                            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, context.Options.Challenge);

                            if (!string.IsNullOrEmpty(context.Error))
                            {
                                await context.Response.WriteAsync(context.Error);
                            }

                            context.HandleResponse();
                        }
                    };
                });
*/
            //services.AddOptions();
            //services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> logger)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Claims WebAPI V1"));
            }

            if (env.IsDevelopment())
            {
                logger.LogInformation("In Development.");
                app.UseDeveloperExceptionPage();
            }
            else
            {
                logger.LogInformation("Not Development.");
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }
            
            //app.ConfigureCustomExceptionMiddleware();

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseRouting();
            app.UseAuthorization();

            //app.UseMiddleware<ApiKeyMiddleware>();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}