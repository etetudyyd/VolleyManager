using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Database;

public interface ITransactionScope : IDisposable
{
    UnitResult<Error> Commit(CancellationToken cancellationToken);

    UnitResult<Error> Rollback(CancellationToken cancellationToken);
}