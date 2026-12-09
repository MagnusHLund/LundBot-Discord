using DSharpPlus.Entities;

namespace LundBot.Presentation.Discord.RoleButtons
{
    internal static class RoleAssignmentButtonMessageEditor
    {
        private const string _customIdPrefix = "roleToggle:";

        public static bool TryAddRoleButton(
            DiscordMessage message,
            DiscordRole role,
            string label,
            out DiscordMessageBuilder? builder
        )
        {
            string customId = GetCustomId(role.Id);
            IReadOnlyList<DiscordActionRowComponent> rows =
                message.ComponentActionRows ?? Array.Empty<DiscordActionRowComponent>();

            if (
                rows.SelectMany(row => row.Components)
                    .OfType<DiscordButtonComponent>()
                    .Any(button => button.CustomId == customId)
            )
            {
                builder = null;
                return false;
            }

            DiscordButtonComponent buttonToAdd = new(
                DiscordButtonStyle.Primary,
                customId,
                label
            );
            DiscordMessageBuilder messageBuilder = new(message);
            messageBuilder.ClearComponents();

            bool addedToExistingRow = false;
            foreach (DiscordActionRowComponent row in rows)
            {
                if (
                    !addedToExistingRow
                    && row.Components.Count < 5
                    && row.Components.All(component => component is DiscordButtonComponent)
                )
                {
                    DiscordButtonComponent[] buttons = row
                        .Components.OfType<DiscordButtonComponent>()
                        .Append(buttonToAdd)
                        .ToArray();
                    messageBuilder.AddActionRowComponent(buttons);
                    addedToExistingRow = true;
                }
                else
                {
                    messageBuilder.AddActionRowComponent(row);
                }
            }

            if (!addedToExistingRow)
            {
                if (rows.Count >= 5)
                {
                    builder = null;
                    return false;
                }

                messageBuilder.AddActionRowComponent(buttonToAdd);
            }

            builder = messageBuilder;
            return true;
        }

        public static bool TryRemoveRoleButton(
            DiscordMessage message,
            DiscordRole role,
            out DiscordMessageBuilder? builder
        )
        {
            string customId = GetCustomId(role.Id);
            IReadOnlyList<DiscordActionRowComponent> rows =
                message.ComponentActionRows ?? Array.Empty<DiscordActionRowComponent>();

            if (
                !rows.SelectMany(row => row.Components)
                    .OfType<DiscordButtonComponent>()
                    .Any(button => button.CustomId == customId)
            )
            {
                builder = null;
                return false;
            }

            DiscordMessageBuilder messageBuilder = new(message);
            messageBuilder.ClearComponents();

            foreach (DiscordActionRowComponent row in rows)
            {
                bool containsRoleButton = row
                    .Components.OfType<DiscordButtonComponent>()
                    .Any(button => button.CustomId == customId);

                if (!containsRoleButton)
                {
                    messageBuilder.AddActionRowComponent(row);
                    continue;
                }

                DiscordButtonComponent[] remainingButtons = row
                    .Components.OfType<DiscordButtonComponent>()
                    .Where(button => button.CustomId != customId)
                    .ToArray();

                if (remainingButtons.Length > 0)
                {
                    messageBuilder.AddActionRowComponent(remainingButtons);
                }
            }

            builder = messageBuilder;
            return true;
        }

        private static string GetCustomId(ulong roleId) => $"{_customIdPrefix}{roleId}";
    }
}
