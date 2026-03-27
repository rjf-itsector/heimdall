using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class VaultServerKeyRepository(HeimdallDbContext context)
    : RepositoryBase<VaultServerKey>(context), IVaultServerKeyRepository
{
}
