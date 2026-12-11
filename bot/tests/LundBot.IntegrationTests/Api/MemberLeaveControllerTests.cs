using LundBot.Application.Features.MemberLeave;
using LundBot.Presentation.Api.MemberLeave;
using LundBot.Presentation.Api.MemberLeave.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Api;

public sealed class MemberLeaveControllerTests
{
    [Fact]
    public async Task CreateChannel_returns_server_error_when_service_fails()
    {
        IMemberLeaveService service = Substitute.For<IMemberLeaveService>();
        service
            .CreateChannelAsync(Arg.Any<ulong>(), Arg.Any<ulong>())
            .Returns(MemberLeaveChannelCreateResultEnum.Failed);
        MemberLeaveController controller = new(service);

        IActionResult result = await controller.CreateChannel(
            new CreateMemberLeaveChannelRequestDto { GuildId = 123, ChannelId = 456 }
        );

        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<StatusCodeResult>(result).StatusCode);
    }

    [Fact]
    public async Task RemoveChannel_returns_server_error_when_service_fails()
    {
        IMemberLeaveService service = Substitute.For<IMemberLeaveService>();
        service.RemoveChannelAsync(Arg.Any<ulong>()).Returns(MemberLeaveChannelRemoveResultEnum.Failed);
        MemberLeaveController controller = new(service);

        IActionResult result = await controller.RemoveChannel(123);

        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<StatusCodeResult>(result).StatusCode);
    }
}
