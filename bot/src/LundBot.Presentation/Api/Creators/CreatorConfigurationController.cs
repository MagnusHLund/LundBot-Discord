using LundBot.Application.Features.Creators;
using LundBot.Presentation.Api.Common;
using LundBot.Presentation.Api.Creators.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LundBot.Presentation.Api.Creators
{
    [ApiController]
    [Route("api/creators")]
    public sealed class CreatorConfigurationController : AbstractBaseController
    {
        private readonly ICreatorService _creatorService;

        public CreatorConfigurationController(ICreatorService creatorService)
        {
            _creatorService = creatorService;
        }

        [Authorize]
        [HttpPost("advertising-channel")]
        public async Task<IActionResult> SetAdvertisingChannel(
            [FromBody] SetCreatorAdvertisingChannelRequestDto request
        )
        {
            CreatorAdvertisingChannelConfigurationResultEnum result = await _creatorService.ConfigureAdvertisingChannelAsync(
                request.GuildId,
                request.ChannelId
            );

            return result switch
            {
                CreatorAdvertisingChannelConfigurationResultEnum.Configured => NoContent(),
                CreatorAdvertisingChannelConfigurationResultEnum.InvalidChannel => BadRequest(),
                _ => StatusCode(StatusCodes.Status500InternalServerError),
            };
        }
    }
}
