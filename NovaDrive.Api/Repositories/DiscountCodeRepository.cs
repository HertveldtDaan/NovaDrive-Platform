#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IDiscountCodeRepository
{
    Task<ICollection<DiscountCode>> GetAll();
    Task<DiscountCode?> GetByCode(string code);
    Task<DiscountCode?> GetById(int id);
    Task<bool> CodeExists(string code);
    Task Add(DiscountCode discountCode);
    Task<bool> Delete(int id);
    Task<DiscountCodeUsage?> GetUsageByPassengerAndCode(int passengerId, int discountCodeId);
    Task AddUsage(DiscountCodeUsage usage);
}

public sealed class DiscountCodeRepository(NovaDriveDbContext _context) : IDiscountCodeRepository
{
    public async Task<ICollection<DiscountCode>> GetAll()
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .OrderBy(discountCode => discountCode.Code)
            .ToListAsync();
    }

    public async Task<DiscountCode?> GetByCode(string code)
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == code && d.Active);
    }

    public async Task<DiscountCode?> GetById(int id)
    {
        return await _context.DiscountCodes
            .FirstOrDefaultAsync(discountCode => discountCode.Id == id);
    }

    public async Task<bool> CodeExists(string code)
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .AnyAsync(discountCode => discountCode.Code == code);
    }

    public async Task Add(DiscountCode discountCode)
    {
        _context.DiscountCodes.Add(discountCode);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> Delete(int id)
    {
        var discountCode = await GetById(id);
        if (discountCode == null)
        {
            return false;
        }

        _context.DiscountCodes.Remove(discountCode);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<DiscountCodeUsage?> GetUsageByPassengerAndCode(int passengerId, int discountCodeId)
    {
        return await _context.DiscountCodeUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.PassengerId == passengerId && u.DiscountCodeId == discountCodeId);
    }

    public async Task AddUsage(DiscountCodeUsage usage)
    {
        _context.DiscountCodeUsages.Add(usage);
        await _context.SaveChangesAsync();
    }
}
