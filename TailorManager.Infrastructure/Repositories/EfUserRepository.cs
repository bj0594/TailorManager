using Microsoft.EntityFrameworkCore;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The users in PostgreSQL. The username is unique (an index in TailorManagerDbContext).
public class EfUserRepository : IUserRepository
{
    private readonly TailorManagerDbContext _db;

    public EfUserRepository(TailorManagerDbContext db) => _db = db;

    public void Add(User user)
    {
        _db.Users.Add(user);
        _db.SaveChanges();
    }

    public User? GetByUsername(string username) => _db.Users.FirstOrDefault(u => u.Username == username);

    public List<User> GetByRole(string role) => _db.Users.Where(u => u.Role == role).ToList();

    // One query in the database, without reading the users.
    public bool HasAny() => _db.Users.Any();

    public User? GetById(Guid id) => _db.Users.Find(id);

    public List<User> GetAll() => _db.Users.ToList();

    // A user read through this repository is tracked, and SaveChanges finds what changed. One from somewhere else is attached first.
    public void Update(User user)
    {
        if (_db.Entry(user).State == EntityState.Detached)
        {
            _db.Users.Update(user);
        }
        _db.SaveChanges();
    }
}
