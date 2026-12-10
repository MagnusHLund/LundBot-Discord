using System.Reflection;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Presentation.Discord.Interactions;
using NSubstitute;

namespace LundBot.IntegrationTests.Discord.Commands;

internal static class DiscordCommandTestDoubles
{
    public static CommandContext CreateContext()
    {
        return CreateContext(out _);
    }

    public static CommandContext CreateContext(out DiscordClient client)
    {
        var context = Substitute.For<CommandContext>();
        client = DiscordClientBuilder
            .CreateDefault("offline-test-token", DiscordIntents.All)
            .DisableDefaultLogging()
            .Build();
        DiscordEventData.AddGuild(client, 1531717575338102913);
        DiscordUser botUser = DiscordEventData.Create<DiscordUser>();
        DiscordEventData.Set(botUser, "Id", 1531717575338102922UL);
        DiscordEventData.Set(botUser, "Username", "LundBot");
        DiscordEventData.Set(client, "CurrentUser", botUser);
        var channel = DiscordEventData.Create<DiscordChannel>();
        DiscordEventData.Set(channel, "Id", (ulong)1531717575338102914);
        DiscordEventData.Set(channel, "GuildId", (ulong)1531717575338102913);
        SetBackingField(channel, "Discord", client);
        SetBackingField(context, "Channel", channel);

        var user = DiscordEventData.Create<DiscordUser>();
        DiscordEventData.Set(user, "Id", (ulong)1531717575338102915);
        DiscordEventData.Set(user, "Username", "User");
        DiscordEventData.Set(user, "GlobalName", "User");
        SetBackingField(context, "User", user);

        return context;
    }

    public static DiscordChannel CreateForeignChannel()
    {
        DiscordClient client = DiscordClientBuilder
            .CreateDefault("offline-test-token", DiscordIntents.All)
            .DisableDefaultLogging()
            .Build();
        DiscordEventData.AddGuild(client, 1531717575338102913);
        DiscordChannel channel = DiscordEventData.Create<DiscordChannel>();
        DiscordEventData.Set(channel, "Id", 1531717575338102914UL);
        DiscordEventData.Set(channel, "GuildId", 1531717575338102920UL);
        SetBackingField(channel, "Discord", client);
        return channel;
    }

    public static DiscordMessage CreateMessage(
        CommandContext context,
        DiscordClient client,
        bool authoredByBot,
        ulong messageId = 1531717575338102918,
        DiscordChannel? channel = null
    )
    {
        DiscordUser author = client.CurrentUser;
        if (!authoredByBot)
        {
            author = DiscordEventData.Create<DiscordUser>();
            DiscordEventData.Set(author, "Id", 1531717575338102921UL);
            DiscordEventData.Set(author, "Username", "Other user");
        }

        DiscordMessage message = DiscordEventData.Create<DiscordMessage>();
        DiscordEventData.Set(message, "Id", messageId);
        DiscordEventData.Set(message, "Channel", channel ?? context.Channel);
        DiscordEventData.Set(message, "Author", author);
        return message;
    }

    private static void SetBackingField(object instance, string name, object value)
    {
        for (Type? type = instance.GetType(); type is not null; type = type.BaseType)
        {
            foreach (
                FieldInfo field in type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                )
            )
            {
                if (
                    field.Name.Equals($"<{name}>k__BackingField", StringComparison.Ordinal)
                    || field.Name.Equals($"_{name}", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                )
                {
                    field.SetValue(instance, value);
                    return;
                }
            }
        }

        string fields = string.Join(
            ", ",
            GetHierarchy(instance.GetType())
                .SelectMany(type => type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                .Select(field => $"{field.DeclaringType?.Name}.{field.Name}:{field.FieldType.Name}")
        );
        throw new InvalidOperationException(
            $"Could not find a backing field for CommandContext.{name}. Available fields: {fields}"
        );
    }

    private static IEnumerable<Type> GetHierarchy(Type type)
    {
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            yield return current;
        }
    }

    public static IDiscordInteractionService CreateInteractionService(bool isGuild = true)
    {
        IDiscordInteractionService interactionService = Substitute.For<IDiscordInteractionService>();
        interactionService.IsCommandSentFromGuild(Arg.Any<CommandContext>()).Returns(new ValueTask<bool>(isGuild));
        interactionService.DeferResponseAsync(Arg.Any<CommandContext>()).Returns(Task.FromResult(true));
        interactionService
            .EditResponseAsync(Arg.Any<CommandContext>(), Arg.Any<string>())
            .Returns(Task.FromResult(true));
        return interactionService;
    }
}
