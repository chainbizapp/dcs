using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Queries.GetWorkflow;

public record GetWorkflowQuery(Guid DocumentId, Guid VersionId) : IRequest<WorkflowInstanceDto?>;
