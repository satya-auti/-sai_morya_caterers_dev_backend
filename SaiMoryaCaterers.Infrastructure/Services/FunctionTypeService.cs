using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Menus;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class FunctionTypeService : IFunctionTypeService
{
    private readonly IApplicationDbContext _dbContext;

    public FunctionTypeService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FunctionTypeDto>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FunctionTypes.AsNoTracking().AsQueryable();
        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new FunctionTypeDto(x.Id, x.Name, x.Description, x.DisplayOrder, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<FunctionTypeDto> CreateAsync(SaveFunctionTypeRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await _dbContext.FunctionTypes.AnyAsync(x => x.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new BusinessRuleException($"Function type '{name}' already exists.");
        }

        var entity = new FunctionType
        {
            Name = name,
            Description = request.Description?.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        await _dbContext.FunctionTypes.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new FunctionTypeDto(entity.Id, entity.Name, entity.Description, entity.DisplayOrder, entity.IsActive);
    }

    public async Task<FunctionTypeDto> UpdateAsync(Guid id, SaveFunctionTypeRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.FunctionTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FunctionType), id);

        var name = request.Name.Trim();
        if (await _dbContext.FunctionTypes.AnyAsync(x => x.Id != id && x.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new BusinessRuleException($"Function type '{name}' already exists.");
        }

        entity.Name = name;
        entity.Description = request.Description?.Trim();
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new FunctionTypeDto(entity.Id, entity.Name, entity.Description, entity.DisplayOrder, entity.IsActive);
    }
}
