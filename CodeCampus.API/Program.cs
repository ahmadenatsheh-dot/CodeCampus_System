global using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using CodeCampus.API.Data;
using CodeCampus.API.Middleware;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace webapi_new
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddSingleton<ClusterBridge>();
            builder.Services.AddControllers();

            // Forwarded Headers (آمن خلف Reverse Proxy محلي؛ لا يقبل تزوير الرؤوس من الإنترنت)
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            });

            // CORS
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("FrontendPolicy", policy =>
                {
                    policy.WithExposedHeaders("Retry-After","X-OTP-Expired","X-OTP-Wait","X-OTP-Remaining","X-OTP-Blocked");
                    if (builder.Environment.IsDevelopment() && (allowedOrigins == null || allowedOrigins.Length == 0))
                    {
                        policy.AllowAnyOrigin()
                              .AllowAnyMethod()
                              .AllowAnyHeader();
                    }
                    else if (allowedOrigins is { Length: > 0 })
                    {
                        policy.WithOrigins(allowedOrigins)
                              .AllowAnyMethod()
                              .AllowAnyHeader();
                    }
                });
            });

            // Rate Limiting
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                    int? retryAfterSeconds = null;
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                        context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                    }

                    string message = retryAfterSeconds.HasValue
                        ? $"Too many requests. Please try again after {retryAfterSeconds} seconds."
                        : "Too many requests. Please try again later.";

                    await context.HttpContext.Response.WriteAsJsonAsync(new
                    {
                        status = StatusCodes.Status429TooManyRequests,
                        title = "Too Many Requests",
                        message,
                        retryAfterSeconds,
                        traceId = context.HttpContext.TraceIdentifier
                    }, cancellationToken);
                };

                options.AddPolicy("AuthLoginPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetClientIp(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthVerify2faPolicy", httpContext =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: GetClientIp(httpContext),
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 3,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthResendVerificationPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetClientIp(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 3,
                            Window = TimeSpan.FromMinutes(5),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthForgotPasswordPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetClientIp(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 3,
                            Window = TimeSpan.FromMinutes(5),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthResetPasswordPolicy", httpContext =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: GetClientIp(httpContext),
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 3,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthChangePasswordPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetUserOrIpKey(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("AuthMePolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetUserOrIpKey(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 30,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("JoinSectionPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: GetUserOrIpKey(httpContext),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Paste your JWT token here (without 'Bearer ' prefix)."
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            // Database Connection
            builder.Services.AddDbContext<AppDbContext>(options => options
                .UseMySql(
                    builder.Configuration.GetConnectionString("Connection"),
                    new MySqlServerVersion(new Version(8, 2, 12))
                ));

            // JWT Authentication + Instant Revocation Check
            var jwtKey = builder.Configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
                throw new InvalidOperationException("JWT Key must be configured and at least 32 bytes long.");

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnChallenge = async context =>
                        {
                            if (!context.HttpContext.Items.ContainsKey("suspended")) return;
                            context.HandleResponse();
                            context.Response.StatusCode = 401;
                            await context.Response.WriteAsJsonAsync(new { message="Account suspended." });
                        },
                        OnTokenValidated = async context =>
                        {
                            var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                            var tokenVersionClaim = context.Principal?.FindFirstValue("tv");

                            if (!int.TryParse(userIdClaim, out int userId) ||
                                !int.TryParse(tokenVersionClaim, out int tokenVersion))
                            {
                                context.Fail("Invalid token claims.");
                                return;
                            }

                            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                            var userState = await db.Users
                                .AsNoTracking()
                                .Where(u => u.Id == userId)
                                .Select(u => new { u.IsActive, u.TokenVersion, u.Role, u.Suspended, u.SuspendedUntil })
                                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                            if (userState is { Suspended: true } && (userState.SuspendedUntil == null || userState.SuspendedUntil > DateTime.UtcNow))
                            {
                                context.HttpContext.Items["suspended"] = true;
                                context.Fail("Account suspended.");
                                return;
                            }
                            if (userState == null || !userState.IsActive || userState.TokenVersion != tokenVersion ||
                                context.Principal?.FindFirstValue(ClaimTypes.Role) != userState.Role.ToString())
                            {
                                context.Fail("Token has been revoked or account is inactive.");
                            }
                        }
                    };
                });

            // Services
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<ISemesterService, SemesterService>();
            builder.Services.AddHostedService<SemesterLifecycleHostedService>();
            builder.Services.AddHostedService<ExpiredAttemptWorker>();
            builder.Services.AddHostedService<PublicationWorker>();
            builder.Services.AddHostedService<SuspensionExpiry>();
            builder.Services.AddScoped<IExamService, ExamService>();
            builder.Services.AddScoped<ISectionService, SectionService>();
            builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IEmailService, EmailService>();
            builder.Services.AddScoped<IQuestionService, QuestionService>();
            builder.Services.AddScoped<IExamAttemptService, ExamAttemptService>();
            builder.Services.AddScoped<IStudentAnswerService, StudentAnswerService>();

            var app = builder.Build();
            if(builder.Configuration.GetValue<bool>("migrate-only")){
                await using var scope=app.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
                return;
            }

            // إنشاء حساب الأدمن الأول تلقائياً عند التشغيل إذا لم يكن موجوداً
            await AdminSeeder.SeedAsync(app.Services);

            app.UseMiddleware<GlobalExceptionMiddleware>();
            app.UseForwardedHeaders();

            if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Swagger:Enabled"))
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseDefaultFiles();
            app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = c =>
            {
                c.Context.Response.Headers.CacheControl = c.File.Name.EndsWith(".woff2") ? "public,max-age=2592000"
                    : c.Context.Request.Query.ContainsKey("v") ? "public,max-age=86400" : "no-cache";
            } });

            app.UseRouting();

            app.UseCors("FrontendPolicy");

            app.UseAuthentication();
            app.UseRateLimiter();
            app.UseMiddleware<SharedLimits>();
            app.UseAuthorization();

            app.MapGet("/live",()=>Results.NoContent()).AllowAnonymous();
            app.MapGet("/ready",async(AppDbContext db,CancellationToken ct)=>await db.Database.CanConnectAsync(ct)?Results.NoContent():Results.StatusCode(503)).AllowAnonymous();
            app.MapControllers().RequireAuthorization();

            app.Run();
        }

        private static string GetClientIp(HttpContext context)
            => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        private static string GetUserOrIpKey(HttpContext context)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return !string.IsNullOrWhiteSpace(userId)
                ? $"user:{userId}"
                : $"ip:{GetClientIp(context)}";
        }
    }
}