using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Tlapaleria.Application.Services;
using Tlapaleria.Application.Validators;

namespace Tlapaleria.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();
        services.AddScoped<ProductService>();
        services.AddScoped<InventoryService>();
        services.AddScoped<SaleService>();
        return services;
    }
}
