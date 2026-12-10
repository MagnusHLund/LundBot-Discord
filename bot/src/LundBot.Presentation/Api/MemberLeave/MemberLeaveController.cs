using LundBot.Application.Features.MemberLeave;
using LundBot.Presentation.Api.Common;
using LundBot.Presentation.Api.Common.Validation;
using LundBot.Presentation.Api.MemberLeave.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LundBot.Presentation.Api.MemberLeave
{
    [ApiController]
    [Route("api/[controller]")]
    public sealed class MemberLeaveController : AbstractBaseController
    {
        private readonly IMemberLeaveService _memberLeaveService;

        public MemberLeaveController(IMemberLeaveService memberLeaveService)
        {
            _memberLeaveService = memberLeaveService;
        }

        [Authorize]
        [HttpPost("create-channel")]
        public async Task<IActionResult> CreateChannel([FromBody] CreateMemberLeaveChannelRequestDto requestDto)
        {
            bool success = await _memberLeaveService.CreateChannelAsync(requestDto.ChannelId, requestDto.GuildId);
            if (!success)
            {
                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            return NoContent();
        }

        [Authorize]
        [HttpDelete("remove-channel/{guildId}")]
        public async Task<IActionResult> RemoveChannel([FromRoute, DiscordId] ulong guildId)
        {
            bool success = await _memberLeaveService.RemoveChannelAsync(guildId);
            if (!success)
            {
                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            return NoContent();
        }
    }
}
