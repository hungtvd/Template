namespace Template.Core;
using System.Collections.Generic;

public interface IRepository<T> where T : class
{
    IEnumerable<T> GetAll();
    T? GetById(object id);
    void Add(T entity);
}
