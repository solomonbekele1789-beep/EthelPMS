using MediatR;
using NGO.PMS.ImportExport.Application.DTOs;

namespace NGO.PMS.ImportExport.Application.Commands.TriggerDataSync;

public sealed record TriggerDataSyncCommand(Guid DataSyncConfigId) : IRequest<DataSyncRunResultDto>;
