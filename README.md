# LundBot Discord

## Introduction

This bot is written for the [Infinite Warfare PC](https://discord.gg/FycARMT2YR) (IWPC) discord server.<br>
The functionality of this bot is therefore focused on that server's needs.<br>
However the functionality is generic enough, to be used on any discord server and multiple servers at once.

You can read more about the discord server on our [website](https://infinitewarfarecommunity.com).

## Setup

### Env

1. Create a .env file in the root directory (together with the docker-compose file).
2. Within the .env file, add `ASPNETCORE_ENVIRONMENT=Production` or `ASPNETCORE_ENVIRONMENT=Development`.
3. Within the .env file, add `COMPOSE_PROFILES=Production` or `COMPOSE_PROFILES=Development`. Ideally it should be the same value as `ASPNETCORE_ENVIRONMENT`.
4. Within the .env file, add `USE_WATCH=true` or `USE_WATCH=false` depending on if you want to use dotnet watch

### appsettings

1. Within the bot `/bot/src/LundBot.Presentation` directory, add `appsettings.Development.json` or `appsettings.Production.json` depending on the value you set in the .env file for `ASPNETCORE_ENVIRONMENT`.
2. You can now mess with the following values, within the json file that you just created:

```json
{
  "Discord": {
    "Token": "",
    "FastUpdateGuildIds": [0],
    "ShouldRegisterGlobalCommands": false
  },
  "Database": {
    "ConnectionString": "Server=lundbot-mariadb-dev;Port=3306;Database=LundBotDiscord;User=root;Password=password;"
  },
  "DeveloperEnvironment": {
    "GenerateIpAddresses": false
  },
  "Server": {
    "ApiKey": ""
  }
}
```

Note that configs under the `DeveloperEnvironment` object is only available when using `ASPNETCORE_ENVIRONMENT=Development` in the .env file. It can be safely removed from the `appsettings.Production.json` file.<br>
The Database connection string is setup to work with the development docker compose profile.

The `ApiKey` is a value that you decide.
It is a basic layer of security, to prevent anyone from calling the protected HTTP endpoints.

## Run project

1. Docker has to be installed and running on the host machine
2. Write `docker compose up` within the root directory of this project

## EF Core migrations

To run migrations, run `bot/migrations.sh` from the root directory.<br>
You will be prompted for the environment, which is either `dev` or `prod`.<br>
Then you will be prompted for a migration name.<br>
The script will then create a migration.<br>

The project targets .NET 11. The migration script restores the pinned `dotnet-ef` tool from `bot/dotnet-tools.json`, so no global installation is needed.

Note that you must have jq installed.
`https://jqlang.org/download/`

## Features

1. Upvote leaderboard so members can upvote members of their choosing, depending on the purpose of the leaderboard
2. Invite leaderboards, tracks who has brought in the most new members
3. Warnings leaderboard, track who has had warnings.
4. Custom IW inspired join messages, when new members join the discord server.
5. Possibility to kick users if they get a specific role (Useful in the onboarding flow, for filtering specific users)
6. Remove welcome message for new user, if they were kicked in the onboarding flow
7. Get random IW zombies map
8. Basic telemetry for website navigation, through endpoints
9. Protected endpoints for administration purposes of commands, leaderboards and server info.
10. Creator signups with non-expiring invite links and manual ad validation for Twitch, YouTube, and Kick links.

## Commands

The command names and options below match the registered slash commands.

### Leaderboards

Creates a leaderboard of the selected type. There can only be one leaderboard per channel. The command creates a public leaderboard message and sends the invoker an ephemeral response.

Command: `/create-leaderboard` (Administrator)

Parameters:

1. **channel** — Text channel to place the leaderboard in.
2. **type** — Leaderboard type: `Upvote`, `Invite`, or `Warning`.
3. **title** — Title, 1–64 characters.
4. **message** — Optional text above the title, up to 256 characters.

Removes the selected leaderboard and its related data. The command requires confirmation and responds ephemerally.

Command: `/remove-leaderboard` (Administrator)

Parameters:

1. **channel** — Leaderboard channel ID, with autocomplete suggestions.
2. **confirm** — Boolean confirmation. Must be `true` to remove the leaderboard.

The upvote leaderboard lets members upvote other server members. A member can upvote the same target only once per leaderboard.

Command: `/upvote` (Anyone)

Parameters:

1. **channel** — Channel ID of the upvote leaderboard, with autocomplete suggestions.
2. **user** — Server member to upvote.

The warning leaderboard allows a member to be warned multiple times. The user is not notified by the command.

Command: `/warn` (Administrator)

Parameters:

1. **channel** — Channel ID of the warning leaderboard, with autocomplete suggestions.
2. **user** — Server member to register a warning for.

Invite leaderboards track members who join through tracked invite links. Joins through a registered creator's personal invite count toward that creator on the leaderboard. The bot must be online to observe invite-use changes.

### Messages

Posts a message as LundBot.

Command: `/post-message` (Administrator)

Parameters:

1. **channel** — Channel where LundBot will post.
2. **content** — Message content, 1–2,000 characters.

Edits a message posted by LundBot. The message must be in the current server and authored by LundBot.

Command: `/edit-message` (Administrator)

Parameters:

1. **message_link** — Link to the LundBot message to edit.
2. **content** — Replacement content, 1–2,000 characters.

Removes a message posted by LundBot. The message must be in the current server and authored by LundBot.

Command: `/remove-message` (Administrator)

Parameters:

1. **message** — Link to the LundBot message to remove.
2. **confirm** — Boolean confirmation. Must be `true` to remove the message.

### Role assignment buttons

Adds a role assignment button to a message authored by LundBot. The selected role must be assignable by the bot.

Command: `/create-role-assignment-button` (Administrator)

Parameters:

1. **message_link** — Link to the message that will receive the button.
2. **label** — Button text, 1–80 characters.
3. **role** — Role assigned when members click the button.

Removes the selected role assignment button from a message authored by LundBot.

Command: `/remove-role-assignment-button` (Administrator)

Parameters:

1. **message_link** — Link to the message containing the button.
2. **role** — Role button to remove.

### Random map

Selects a random Infinite Warfare Zombies or Multiplayer map. The response is ephemeral by default.

Command: `/random-map` (Anyone)

Parameters:

1. **map-type** — `Zombies` or `Multiplayer`. Defaults to `Zombies`.
2. **only-you** — Whether the response is ephemeral. Defaults to `true`.

### Ping

Checks whether the bot responds to commands. The response is ephemeral.

Command: `/ping` (Administrator)

Parameters: none

### Creators

Configures creator registration and manually submitted advertisements.

Command: `/configure-creators` (Administrator)

Parameters:

1. **creator-role** — Role assigned when a member registers. Lundbot needs `Manage Roles`, and the role must be below Lundbot's highest role.

Configure the advertising channel with the authenticated `POST /api/creators/advertising-channel` endpoint. Its JSON body contains `guildId` and `channelId`. Lundbot must have `Send Messages`, `Create Invite`, `Manage Messages`, and `Read Message History` in that channel. It creates creator invites there.

`/creator-register` is an Administrator command that registers a selected member and privately returns their unique, non-expiring invite for the administrator to send to them. Register one account per platform for each Discord member.

Command: `/creator-register` (Administrator)

Parameters:

1. **creator** — Member being registered.
2. **platform** — `Twitch`, `YouTube`, or `Kick`.
3. **account** — Twitch/Kick channel name or URL, or YouTube channel ID, `@handle`, or channel URL.

`/creator-unregister` removes the current member's registration for a platform. Lundbot removes the Creator role when the member has no linked accounts left.

Command: `/creator-unregister` (Anyone)

Parameters:

1. **platform** — `Twitch`, `YouTube`, or `Kick`.

`/creator-invites` lists the registered members, linked accounts, and invite URLs privately to an administrator.

Command: `/creator-invites` (Administrator)

Creators can advertise once every 20 hours by default. An administrator can change the per-creator cooldown from 1 to 168 hours with `/set-creator-cooldown`. Only validated posts start the cooldown.

Command: `/set-creator-cooldown` (Administrator)

When a message is posted in the advertising channel, Lundbot deletes it and DMs the author unless a linked Twitch channel description/About text, YouTube video description, or Kick channel bio/channel description contains that creator's invite code. Kick validation can use the official channel API or its public profile metadata as a fallback. Kick validation also checks the current stream title when the API is available. Twitch and Kick About panels are not part of the supported verification path. The linked channel or video must belong to an account registered to that Discord member. Lundbot checks the invite only and does not check whether the content is Call of Duty; creators are responsible for advertising CoD content.

Enable the privileged **Message Content** intent for the bot in the Discord Developer Portal. Set these provider values through environment variables (for example in `.env`) rather than committing secrets:

```text
CreatorIntegrations__Twitch__ClientId=
CreatorIntegrations__Twitch__ClientSecret=
CreatorIntegrations__YouTube__ApiKey=
CreatorIntegrations__Kick__ClientId=
CreatorIntegrations__Kick__ClientSecret=
```

Create developer credentials for Twitch and Kick, and a Google Cloud API key with the YouTube Data API enabled. Posts can be checked only when the relevant provider integration is configured.

## Endpoints

The endpoints are meant to be used only by bot administrators.
It is not something that a normal user or administrator should be using.
This is with the exception of the traffic endpoints, as they are not used for bot management.

Endpoints gets authenticated with an api-key, which is set in `appsettings.Production.json` and `appsettings.Development.json`.
When calling the endpoint, you must add the `Authorization` header.

[Refer to the http files](/bot/http/). To make production API calls, create a file called `name.prod.http`. Replace the "name" part with the actual name.
For example `health.prod.http`. These files are gitignored. `name.dev.http` is also gitignored.

The endpoint sections are just short descriptions. To see how to actually call the API, refer to the http files linked above.

### Command endpoints

The command endpoints are used for managing the bot's Discord application commands.

#### Unregister command endpoint

Unregisters a Discord application command using its ID.
The endpoint can be used to unregister either a global command or a guild-specific command. It can also be used to unregister all commands at once.

#### Sync commands endpoint

Synchronizes the bot's Discord application commands.
This refreshes the registered commands to ensure that Discord has the commands currently configured by the bot.

### Leaderboard endpoints

The leaderboard endpoints are used to manage the bot's Discord leaderboards.

#### Refresh leaderboard endpoint

Refreshes a leaderboard for a specified Discord guild and channel.
The guild ID and channel ID must be provided to identify which leaderboard should be refreshed.

### Health endpoints

The health endpoints are used to check the current status of the bot API.
The endpoint returns the bot's health status and current version.

### Traffic endpoints

These endpoints are related to events that happen on the [community's website](https://infinitewarfarecommunity.com).

When either of the 2 endpoints are being executed, a discord message is being updated, to display the data for administrators.
The channel to use is configured in the `appsettings.Production.json` and `appsettings.Development.json` files.
The visitor IP is read from Cloudflare's `CF-Connecting-IP` header when it contains a valid IP address; otherwise, the request connection IP is used. Keep the API origin inaccessible directly so callers cannot spoof this header.

#### Visit endpoint

Registers a visit to the community's website.
The requester's IP address is used to track the visit, to avoid repeat visitors.
The ip address is hashed, so it is not possible to reverse which ip's have visited the website.

#### Discord invite click endpoint

Registers a click on the Discord invite link on the community's website.
The requester's IP address is recorded to allow the invite-link click to be tracked.
