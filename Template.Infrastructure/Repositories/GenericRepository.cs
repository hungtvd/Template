namespace Template.Shared;
using Template.Core;
using System.Collections.Generic;

public class GenericRepository<T> : IRepository<T> where T : class
{
    public void Add(T entity) { }
    public IEnumerable<T> GetAll() => new List<T>();
    public T? GetById(object id) => default;
}
