using MediatR;
using NGO.PMS.ImportExport.Application.Abstractions;
using NGO.PMS.ImportExport.Application.DTOs;

namespace NGO.PMS.ImportExport.Application.Commands.TriggerDataSync;

public sealed class TriggerDataSyncCommandHandler : IRequestHandler<TriggerDataSyncCommand, DataSyncRunResultDto>
{
    private readonly IDataSyncExecutor _executor;

    public TriggerDataSyncCommandHandler(IDataSyncExecutor executor)
    {
        _executor = executor;
    }

    public Task<DataSyncRunResultDto> Handle(TriggerDataSyncCommand request, CancellationToken ct)
        => _executor.ExecuteSyncAsync(request.DataSyncConfigId, ct);
}
