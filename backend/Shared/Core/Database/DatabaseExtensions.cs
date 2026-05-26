using System.Reflection;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel;

namespace Core.Database;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDapperJson(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (Assembly assembly in assemblies)
        {
            List<Type> jsonTypes = assembly.GetTypes()
                .Where(t => t.IsClass && typeof(IDapperJson).IsAssignableFrom(t))
                .ToList();

            foreach (Type type in jsonTypes)
            {
                Type handlerType = typeof(JsonTypeHandler<>).MakeGenericType(type);
                object? handler = Activator.CreateInstance(handlerType);
                SqlMapper.AddTypeHandler(
                    type,
                    handler as SqlMapper.ITypeHandler ?? throw new InvalidOperationException("Failed to create JsonTypeHandler"));
            }
        }

        return services;
    }
}