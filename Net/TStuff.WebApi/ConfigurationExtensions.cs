using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using TStuff.WebApi.Middleware;
using TStuff.WebApi.ProblemDetails;
using Hellang.Middleware.ProblemDetails;
using TStuff.Model.Exceptions;
using TStuff.Logic.Services.Abstractions;
using TStuff.WebApi.Services;

namespace TStuff.WebApi
{
    public static class ConfigurationExtensions
    {
        public static IServiceCollection AddTStuffWebApi(this IServiceCollection services)
        {
            services.AddProblemDetails(options =>
            {
                // Customize problem details
                options.MapToStatusCode<NotAuthorizedException>(StatusCodes.Status403Forbidden);
                options.MapToStatusCode<NotFoundException>(StatusCodes.Status404NotFound);
                options.MapToStatusCode<BadRequestException>(StatusCodes.Status400BadRequest);

                // Don't include exception details in production
                options.IncludeExceptionDetails = (ctx, ex) => false;
            });

            services.AddControllers()
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.InvalidModelStateResponseFactory = context =>
                    {
                        var problemDetails = new ValidationProblemDetails(context.ModelState)
                        {
                            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                            Title = "One or more validation errors occurred.",
                            Status = StatusCodes.Status400BadRequest,
                            Detail = "See the errors property for details.",
                            Instance = context.HttpContext.Request.Path
                        };

                        return new BadRequestObjectResult(problemDetails)
                        {
                            ContentTypes = { "application/problem+json" }
                        };
                    };
                });

            // Register the custom problem details factory
            services.AddSingleton<Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory, CustomProblemDetailsFactory>();

            services.AddHttpContextAccessor();
            services.AddScoped<IUserIdProvider, HttpContextUserIdProvider>();

            return services;
        }

        public static IApplicationBuilder UseTStuffWebApi(this IApplicationBuilder app)
        {
            app.UseMiddleware<ExceptionHandlingMiddleware>();
            app.UseProblemDetails();

            return app;
        }
    }
}
