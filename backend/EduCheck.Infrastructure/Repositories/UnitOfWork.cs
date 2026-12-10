using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduCheck.Infrastructure.Repositories;

public sealed class UnitOfWork(ApplicationDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("Ma'lumot boshqa so'rov tomonidan o'zgartirildi.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Masalan, bir vaqtda yuborilgan ikki urinish bir xil raqam oldi: ikkinchisi rad etiladi.
            throw new ConcurrencyConflictException("Bir vaqtda bir nechta so'rov yuborildi. Qayta urining.", ex);
        }
    }
}
