#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IDiscountCodeRepository
{
    Task<ICollection<DiscountCode>> GetAllAsync();
    Task<DiscountCode?> GetByCodeAsync(string code);
    Task<DiscountCode?> GetByIdAsync(int id);
    Task<bool> CodeExistsAsync(string code);
    Task AddAsync(DiscountCode discountCode);
    Task<bool> DeleteAsync(int id);
    Task<DiscountCodeUsage?> GetUsageByPassengerAndCodeAsync(int passengerId, int discountCodeId);
    Task AddUsageAsync(DiscountCodeUsage usage);
}

public sealed class DiscountCodeRepository(NovaDriveDbContext _context) : IDiscountCodeRepository
{
    public async Task<ICollection<DiscountCode>> GetAllAsync()
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .OrderBy(discountCode => discountCode.Code)
            .ToListAsync();
    }

    public async Task<DiscountCode?> GetByCodeAsync(string code)
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == code && d.Active);
    }

    public async Task<DiscountCode?> GetByIdAsync(int id)
    {
        return await _context.DiscountCodes
            .FirstOrDefaultAsync(discountCode => discountCode.Id == id);
    }

    public async Task<bool> CodeExistsAsync(string code)
    {
        return await _context.DiscountCodes
            .AsNoTracking()
            .AnyAsync(discountCode => discountCode.Code == code);
    }

    public async Task AddAsync(DiscountCode discountCode)
    {
        _context.DiscountCodes.Add(discountCode);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var discountCode = await GetByIdAsync(id);
        if (discountCode == null)
        {
            return false;
        }

        _context.DiscountCodes.Remove(discountCode);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<DiscountCodeUsage?> GetUsageByPassengerAndCodeAsync(int passengerId, int discountCodeId)
    {
        return await _context.DiscountCodeUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.PassengerId == passengerId && u.DiscountCodeId == discountCodeId);
    }

    public async Task AddUsageAsync(DiscountCodeUsage usage)
    {
        _context.DiscountCodeUsages.Add(usage);
        await _context.SaveChangesAsync();
    }
}
