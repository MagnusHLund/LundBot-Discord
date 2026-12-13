namespace LundBot.Application.Discord.Users
{
    public interface IDiscordUserService
    {
        Task<DiscordUserDto?> GetUserAsync(ulong userId);
        Task<bool> SendDirectMessageAsync(ulong userId, string content);
    }
}
