namespace Poseidon.Core.Contracts.Repositories;

public interface IQuery<T>
{
    IQueryable<T> Query();
}

