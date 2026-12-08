using Microsoft.EntityFrameworkCore;
using TrainingLog.Data;

namespace TrainingLog.Services;

public sealed class Service<T>(WorkoutContext context) where T : class
{
    public List<T> GetAll() => context.Set<T>().AsNoTracking().ToList();

    public T? GetById(int id) => context.Set<T>().Find(id);

    public List<T> Get(Predicate<T> predicate) => GetAll().FindAll(predicate);

    public void Add(T entity)
    {
        try
        {
            context.Set<T>().Add(entity);
            context.SaveChanges();
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }
}
