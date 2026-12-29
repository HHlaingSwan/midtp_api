using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Organizations;

namespace Idtp.Service.Interfaces.Services;

public interface IAdminHotelImportService
{
    Task<Result<HotelImportResultDto>> ImportHotelsFromExcelAsync(
        ICurrentUser actor,
        Stream xlsxStream,
        bool dryRun,
        bool verifyImmediately,
        CancellationToken cancellationToken = default);
}
