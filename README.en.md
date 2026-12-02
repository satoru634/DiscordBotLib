# DiscordBotLib

[日本語](README.md) | English

A .NET library for Discord bots that wraps [Discord.Net](https://github.com/discord-net/Discord.Net). It provides connecting and disconnecting the bot with state notifications, deciding which messages to respond to and cleaning up their text, sending responses (replies, split messages, typing indicator), and registering and receiving slash commands, through interfaces (such as `IDiscordBotClient` and `IIncomingMessage`) that keep the Discord.Net types out of sight as much as possible.

It was written as the Discord part of [DiscordLLMChatBot](https://github.com/satoru634/DiscordLLMChatBot) (a Discord chatbot that uses a local LLM), which includes it as a Git submodule. It contains no code other than for Discord (no LLM or UI code).

## Features

- **Connection and state notifications**: Logs in with a token, connects to the Gateway, and notifies state changes (stopped, connecting, running, stopping, error). Temporary disconnections are left to Discord.Net's automatic reconnection, while an invalid token and unrecoverable disconnections are treated as errors.
- **Deciding which messages to respond to**: Notifies only mentions of the bot and DMs (messages from the bot itself or other bots, and messages without a mention, are not notified).
- **Cleaning up the text**: Removes mentions of the bot, and replaces mentions of other users with `@display name`. The display name is the nickname, then the global display name, then the user name.
- **Sending responses**: Sends a reply to the original message in a server, and a normal message in a DM. Responses longer than 2000 characters are split, preferably at line breaks. It can also show the typing indicator. `@everyone` and mentions in a response do not notify anyone (only the notification to the replied user is kept).
- **Slash commands**: Registering guild commands (bulk overwrite, validated against Discord's limits beforehand), receiving them, deferred responses, and autocomplete.
- **Server information**: The servers, channels, and roles the bot belongs to, and notifications when they change. The roles of the message author or command user, and whether they are an administrator.
- **Localized exception messages**: Exception messages are available in Japanese (default) and English.

## Requirements

- .NET 8
- A Discord bot (created in the [Discord Developer Portal](https://discord.com/developers/applications) with the **Message Content Intent** enabled). The library uses the `Guilds`, `GuildMessages`, `DirectMessages`, and `MessageContent` Gateway intents.

## Usage

No NuGet package is published. Get the repository (for example, as a submodule) and use it as a project reference.

```powershell
git submodule add https://github.com/satoru634/DiscordBotLib.git DiscordBotLib
dotnet add <YourProject>.csproj reference DiscordBotLib/DiscordBotLib/DiscordBotLib.csproj
```

An example that simply echoes back the received message:

```csharp
using System.Globalization;
using DiscordBotLib;
using DiscordBotLib.Models;
using DiscordBotLib.Services;

var client = new DiscordBotClient(CultureInfo.GetCultureInfo("en"));

// State changes (raised on a Discord.Net thread)
client.StateChanged += (_, e) =>
    Console.WriteLine($"{e.OldState} -> {e.NewState} {e.Error?.Message}");

// Only mentions of the bot and DMs arrive. The text has its mentions already processed
client.MessageReceived += (_, e) =>
{
    // Move slow work to another task so that receiving is not blocked
    _ = Task.Run(async () =>
    {
        IIncomingMessage message = e.Message;
        using (message.EnterTypingState())
        {
            // A reply in a server, a normal message in a DM (split if longer than 2000 characters)
            await message.SendResponseAsync($"{message.AuthorDisplayName}: {message.Content}");
        }
    });
};

try
{
    await client.StartAsync(token);
}
catch (DiscordBotException ex)
{
    Console.WriteLine(ex.Message);
}

// ...

await client.StopAsync();
```

### Notes

- Events (`StateChanged`, `MessageReceived`, `SlashCommandReceived`, and so on) are raised on Discord.Net threads. To update a UI, switch back to the UI thread.
- The `MessageReceived` handler is called synchronously while receiving. Move slow work, such as querying an LLM, to another task.
- Slash commands must be answered within 3 seconds. If the work takes longer, return a deferred response with `DeferAsync` first.
- Right after connecting, Discord has not yet sent the server information (name, channels, roles), so those servers are not included in `GetGuilds`. Get the list again when `GuildsChanged` is raised.
- A login failure (such as an invalid token) may be detected after `StartAsync` has returned. In that case, the state changes to `Error` (`StateChanged`).
- Exceptions from Discord.Net are wrapped in `DiscordBotException` (cancellation stays `OperationCanceledException`).

## Build and test

```powershell
dotnet build DiscordBotLib.sln
dotnet test DiscordBotLib.sln
```

The tests do not connect to Discord. In some environments, `dotnet test` cannot discover the xUnit v3 tests. In that case, run `DiscordBotLibTests/bin/Debug/net8.0/DiscordBotLibTests.exe` directly.

## License

[MIT License](LICENSE)
