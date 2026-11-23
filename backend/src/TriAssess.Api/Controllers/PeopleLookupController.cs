using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Api.Contracts;
using TriAssess.Application.Academic.Queries;
using TriAssess.Application.Common.Models;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.Controllers;

/// <summary>PM assignment lookup, separate from the Admin user directory.</summary>
[ApiController]
[Route("api/v1/people-lookup")]
[Authorize(Roles = RoleNames.ProgramManager)]
public sealed class PeopleLookupController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PersonOption>>>> Find(
        [FromQuery] string q, [FromQuery] string kind, CancellationToken cancellationToken)
    {
        return Payload(await sender.Send(new FindPeopleQuery(q, kind), cancellationToken));
    }
}
