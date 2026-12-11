using System.ComponentModel;
using DSharpPlus.Commands;
using LundBot.Application.Features.InfiniteWarfare.Maps;
using LundBot.Domain.Common.Enums;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.InfiniteWarfare.Maps
{
    public sealed class RandomMapCommand : AbstractBaseCommand
    {
        private readonly IRandomMapService _randomMapService;

        private readonly ILogger _logger = Log.ForContext<RandomMapCommand>();

        public RandomMapCommand(
            IDiscordInteractionService discordInteractionService,
            IRandomMapService randomMapService
        )
            : base(discordInteractionService)
        {
            _randomMapService = randomMapService;
        }

        [Command("random-map")]
        [Description("Selects a random Zombies or Multiplayer map.")]
        public async Task RandomMapAsync(
            CommandContext context,
            [Parameter("map-type")]
            [Description("Whether to choose from Zombies or Multiplayer maps.")]
                InfiniteWarfareMapTypeEnum mapType = InfiniteWarfareMapTypeEnum.Zombies,
            [Parameter("only-visible-to-you")]
            [Description("Whether the response is visible only to you. Defaults to true.")]
                bool showOnlyToUser = true
        )
        {
            string randomMap;

            try
            {
                randomMap = _randomMapService.GetRandomMap(mapType);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "An error occurred while selecting a random map.");
                await SendResponseAsync(context, "An error occurred while selecting a random map.");
                return;
            }

            await SendResponseAsync(context, $"Random map: {randomMap}", showOnlyToUser);
        }
    }
}
