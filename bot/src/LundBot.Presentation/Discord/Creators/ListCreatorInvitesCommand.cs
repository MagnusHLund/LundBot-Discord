using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Features.Creators;
using LundBot.Domain.Creators;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Creators
{
    public sealed class ListCreatorInvitesCommand : AbstractBaseCommand
    {
        private readonly ICreatorService _creatorService;

        public ListCreatorInvitesCommand(
            IDiscordInteractionService discordInteractionService,
            ICreatorService creatorService
        )
            : base(discordInteractionService)
        {
            _creatorService = creatorService;
        }

        [Command("creator-invites")]
        [Description("Lists registered creators and their Discord invite links privately.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task ListAsync(CommandContext context)
        {
            if (!await IsCommandSentFromGuild(context) || !await DeferResponseAsync(context))
            {
                return;
            }

            IReadOnlyList<CreatorProfile> profiles = await _creatorService.GetCreatorDirectoryAsync(context.Guild!.Id);
            if (profiles.Count == 0)
            {
                await EditResponseAsync(context, "No creators are registered in this server.");
                return;
            }

            List<string> pages = BuildPages(profiles);
            await EditResponseAsync(context, pages[0]);
            foreach (string page in pages.Skip(1))
            {
                await SendFollowUpAsync(context, page);
            }
        }

        private static List<string> BuildPages(IReadOnlyList<CreatorProfile> profiles)
        {
            const int MaxPageLength = 1800;
            const string Header = "**Creator invites**\nCreator | Registered account(s) | Invite\n";
            List<string> pages = new() { Header };
            foreach (CreatorProfile profile in profiles)
            {
                string accounts = profile.Accounts.Count == 0
                    ? "No accounts"
                    : string.Join(", ", profile.Accounts.Select(account =>
                        $"{account.Platform}: {account.DisplayName} ({account.AccountUrl})"
                    ));
                string row = $"<@{profile.DiscordUserId}> | {accounts} | https://discord.gg/{profile.InviteCode}\n";
                if (pages[^1].Length + row.Length > MaxPageLength)
                {
                    pages.Add(Header);
                }
                pages[^1] += row;
            }
            return pages;
        }
    }
}
