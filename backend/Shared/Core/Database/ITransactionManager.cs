using System.Data.Common;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Database;

public interface ITransactionManager<TModule>
{
    Type ModuleType => typeof(TModule);

    Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<UnitResult<Error>> SaveChangesAsync(CancellationToken cancellationToken = default);

    DbConnection GetDbConnection();
}
