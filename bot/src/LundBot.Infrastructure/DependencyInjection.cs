using LundBot.Application.Common.Caching;
using LundBot.Application.Common.Persistence;
using LundBot.Application.Discord.Bot;
using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Commands;
using LundBot.Application.Discord.Guilds;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Members;
using LundBot.Application.Discord.Messages;
using LundBot.Application.Discord.Moderation;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Discord.Stickers;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Leaderboards.Contracts;
using LundBot.Application.Features.MemberJoin;
using LundBot.Application.Features.MemberLeave;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Moderation;
using LundBot.Application.Features.WebsiteTraffic;
using LundBot.Infrastructure.Caching;
using LundBot.Infrastructure.Creators;
using LundBot.Infrastructure.Discord.Bot;
using LundBot.Infrastructure.Discord.Channels;
using LundBot.Infrastructure.Discord.Commands;
using LundBot.Infrastructure.Discord.Configuration;
using LundBot.Infrastructure.Discord.Guilds;
using LundBot.Infrastructure.Discord.Invites;
using LundBot.Infrastructure.Discord.Members;
using LundBot.Infrastructure.Discord.Messages;
using LundBot.Infrastructure.Discord.Moderation;
using LundBot.Infrastructure.Discord.Roles;
using LundBot.Infrastructure.Discord.Stickers;
using LundBot.Infrastructure.Discord.Users;
using LundBot.Infrastructure.Persistence;
using LundBot.Infrastructure.Persistence.Repositories.Leaderboards;
using LundBot.Infrastructure.Persistence.Repositories.MemberJoin;
using LundBot.Infrastructure.Persistence.Repositories.MemberLeave;
using LundBot.Infrastructure.Persistence.Repositories.Creators;
using LundBot.Infrastructure.Persistence.Repositories.Moderation;
using LundBot.Infrastructure.Persistence.Repositories.WebsiteTraffic;
using LundBot.Infrastructure.Queues;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LundBot.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration
        )
        {
            services.AddDatabase(configuration);
            services.AddConfiguration(configuration);
            services.AddHttpClient<ICreatorStreamingPlatformService, CreatorStreamingPlatformService>();

            services.AddServices();
            services.AddRepositories();

            return services;
        }

        private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = configuration.GetSection("Database")["ConnectionString"] ?? "";

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Database connection string is not configured.");
            }

            services.AddDbContext<LundBotDbContext>(options =>
            {
                options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            });

            return services;
        }

        private static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddSingleton<ILeaderboardQueue, LeaderboardQueue>();

            services.AddSingleton<ICacheService, CacheService>();

            services.AddSingleton<IDiscordBotService, DiscordBotService>();
            services.AddSingleton<IDiscordCommandService, DiscordCommandService>();
            services.AddSingleton<IDiscordUserService, DiscordUserService>();
            services.AddSingleton<IDiscordGuildService, DiscordGuildService>();
            services.AddSingleton<IDiscordMemberService, DiscordMemberService>();
            services.AddSingleton<IDiscordChannelService, DiscordChannelService>();
            services.AddSingleton<IDiscordMessageService, DiscordMessageService>();
            services.AddSingleton<IDiscordModerationService, DiscordModerationService>();
            services.AddSingleton<IDiscordRoleService, DiscordRoleService>();
            services.AddSingleton<IDiscordStickerService, DiscordStickerService>();
            services.AddSingleton<IDiscordInviteService, DiscordInviteService>();

            return services;
        }

        private static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddScoped<ILeaderboardScoreSourceRepository, LeaderboardScoreSourceRepository>();
            services.AddScoped<IWebsiteTrafficMessageRepository, WebsiteTrafficMessageRepository>();
            services.AddScoped<IWebsiteTrafficChannelRepository, WebsiteTrafficChannelRepository>();
            services.AddScoped<ILeaderboardMessageRepository, LeaderboardMessageRepository>();
            services.AddScoped<IMemberJoinMessageRepository, MemberJoinMessageRepository>();
            services.AddScoped<IMemberLeaveChannelRepository, MemberLeaveChannelRepository>();
            services.AddScoped<ICreatorRepository, CreatorRepository>();
            services.AddScoped<ILeaderboardScoreRepository, LeaderboardScoreRepository>();
            services.AddScoped<IWebsiteTrafficRepository, WebsiteTrafficRepository>();
            services.AddScoped<IAutoKickRolesRepository, AutoKickRolesRepository>();
            services.AddScoped<ILeaderboardRepository, LeaderboardRepository>();

            services.AddScoped<WebsiteTrafficMessageRepository>();
            services.AddScoped<LeaderboardMessageRepository>();
            services.AddScoped<MemberJoinMessageRepository>();

            return services;
        }

        private static IServiceCollection AddConfiguration(
            this IServiceCollection services,
            IConfiguration configuration
        )
        {
            services.Configure<DiscordIntegrationConfig>(configuration.GetSection("Discord"));
            services.Configure<CreatorIntegrationsOptions>(configuration.GetSection("CreatorIntegrations"));

            return services;
        }
    }
}
