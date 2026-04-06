using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDashboard;

public record GetDashboardQuery : IRequest<DashboardDto>;
