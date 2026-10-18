using System.Globalization;
using Discord;
using Discord.WebSocket;
using DiscordBotLib.Helpers;
using DiscordBotLib.Models;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// Discord.Net の <see cref="SocketAutocompleteInteraction"/> をラップした <see cref="IAutocompleteContext"/> の実装。
    /// </summary>
    internal sealed class SocketAutocompleteContext : IAutocompleteContext
    {
        private readonly SocketAutocompleteInteraction _interaction;
        private readonly Func<CultureInfo> _cultureProvider;

        /// <summary>
        /// 受信した問い合わせと、解決済みの情報を指定して初期化する。
        /// </summary>
        public SocketAutocompleteContext(SocketAutocompleteInteraction interaction, InteractionScope scope, Func<CultureInfo> cultureProvider)
        {
            _interaction = interaction;
            _cultureProvider = cultureProvider;
            GuildId = scope.GuildId;
            ChannelId = scope.ChannelId;
            ParentChannelId = scope.ParentChannelId;
            UserRoleIds = scope.UserRoleIds;
            IsUserAdministrator = scope.IsUserAdministrator;
        }

        /// <inheritdoc />
        public string CommandName => _interaction.Data.CommandName;

        /// <inheritdoc />
        public string OptionName => _interaction.Data.Current?.Name ?? string.Empty;

        /// <inheritdoc />
        public string CurrentValue => _interaction.Data.Current?.Value?.ToString() ?? string.Empty;

        /// <inheritdoc />
        public ulong GuildId { get; }

        /// <inheritdoc />
        public ulong ChannelId { get; }

        /// <inheritdoc />
        public ulong? ParentChannelId { get; }

        /// <inheritdoc />
        public ulong UserId => _interaction.User.Id;

        /// <inheritdoc />
        public IReadOnlyList<ulong> UserRoleIds { get; }

        /// <inheritdoc />
        public bool IsUserAdministrator { get; }

        /// <inheritdoc />
        public async Task RespondAsync(IReadOnlyList<AutocompleteChoice> choices, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(choices);
            IEnumerable<AutocompleteResult> results = AutocompleteChoiceLimiter.Limit(choices)
                .Select(c => new AutocompleteResult(c.Name, c.Value));
            try
            {
                await _interaction.RespondAsync(results, new RequestOptions { CancelToken = cancellationToken });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new DiscordBotException(LibStrings.Get("Error_InteractionResponseFailed", _cultureProvider()), ex);
            }
        }
    }
}
