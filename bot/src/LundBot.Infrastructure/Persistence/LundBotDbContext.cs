using System.Globalization;
using LundBot.Domain.Leaderboards;
using LundBot.Domain.MemberLeave;
using LundBot.Domain.MemberJoin;
using LundBot.Domain.Moderation;
using LundBot.Domain.Creators;
using LundBot.Domain.WebsiteTraffic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LundBot.Infrastructure.Persistence
{
    public sealed class LundBotDbContext : DbContext
    {
        public DbSet<Leaderboard> Leaderboards { get; set; } = null!;
        public DbSet<LeaderboardScore> LeaderboardScores { get; set; } = null!;
        public DbSet<LeaderboardScoreSource> LeaderboardScoreSources { get; set; } = null!;
        public DbSet<LeaderboardMessage> LeaderboardMessages { get; set; } = null!;
        public DbSet<WebsiteTrafficAnalytics> WebsiteTraffic { get; set; } = null!;
        public DbSet<WebsiteTrafficAnalyticsMessage> WebsiteTrafficMessages { get; set; } = null!;
        public DbSet<MemberJoinMessage> MemberJoinMessages { get; set; } = null!;
        public DbSet<MemberLeaveChannel> MemberLeaveChannels { get; set; } = null!;
        public DbSet<WebsiteTrafficAnalyticsChannel> WebsiteTrafficAnalyticsChannels { get; set; } = null!;
        public DbSet<AutoKickRole> AutoKickRoles { get; set; } = null!;
        public DbSet<CreatorProfile> CreatorProfiles { get; set; } = null!;
        public DbSet<CreatorAccount> CreatorAccounts { get; set; } = null!;
        public DbSet<CreatorAcceptedAdvertisement> CreatorAcceptedAdvertisements { get; set; } = null!;
        public DbSet<CreatorGuildSettings> CreatorGuildSettings { get; set; } = null!;

        public LundBotDbContext() { }

        public LundBotDbContext(DbContextOptions<LundBotDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            bool isMySql = Database.ProviderName?.Contains("MySql", StringComparison.OrdinalIgnoreCase) ?? false;
            bool isSqlite = Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) ?? false;

            ConfigureLeaderboards(modelBuilder.Entity<Leaderboard>(), isMySql);
            ConfigureLeaderboardScores(modelBuilder.Entity<LeaderboardScore>(), isMySql);
            ConfigureLeaderboardScoreSource(modelBuilder.Entity<LeaderboardScoreSource>(), isMySql);
            ConfigureLeaderboardMessages(modelBuilder.Entity<LeaderboardMessage>(), isMySql);
            ConfigureWebsiteTraffic(modelBuilder.Entity<WebsiteTrafficAnalytics>(), isMySql);
            ConfigureWebsiteTrafficMessages(modelBuilder.Entity<WebsiteTrafficAnalyticsMessage>(), isMySql);
            ConfigureMemberJoinMessages(modelBuilder.Entity<MemberJoinMessage>(), isMySql);
            ConfigureMemberLeaveChannels(modelBuilder.Entity<MemberLeaveChannel>(), isMySql);
            ConfigureWebsiteTrafficChannels(modelBuilder.Entity<WebsiteTrafficAnalyticsChannel>(), isMySql);
            ConfigureAutoKickRoles(modelBuilder.Entity<AutoKickRole>(), isMySql);
            ConfigureCreatorProfiles(modelBuilder.Entity<CreatorProfile>(), isMySql);
            ConfigureCreatorAccounts(modelBuilder.Entity<CreatorAccount>(), isMySql);
            ConfigureCreatorAcceptedAdvertisements(modelBuilder.Entity<CreatorAcceptedAdvertisement>(), isMySql);
            ConfigureCreatorGuildSettings(modelBuilder.Entity<CreatorGuildSettings>(), isMySql);

            if (isSqlite)
            {
                ValueConverter<ulong, string> discordIdConverter = new ValueConverter<ulong, string>(
                    value => value.ToString(CultureInfo.InvariantCulture),
                    value => ulong.Parse(value, CultureInfo.InvariantCulture)
                );

                foreach (
                    var property in modelBuilder
                        .Model.GetEntityTypes()
                        .SelectMany(entity => entity.GetProperties())
                        .Where(property => property.ClrType == typeof(ulong))
                )
                {
                    property.SetValueConverter(discordIdConverter);
                }
            }
        }

        private static void ConfigureLeaderboards(EntityTypeBuilder<Leaderboard> entity, bool isMySql)
        {
            entity.ToTable("Leaderboards");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("LeaderboardsId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.DiscordServerId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordChannelId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.Title).IsRequired(), isMySql, "varchar(64)");
            ConfigureMySqlColumnType(entity.Property(e => e.Message).IsRequired(), isMySql, "varchar(256)");

            ConfigureMySqlColumnType(
                entity.Property(e => e.LeaderboardType).HasConversion<string>().IsRequired(),
                isMySql,
                "varchar(32)"
            );

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity
                .HasIndex(nameof(Leaderboard.DiscordServerId), nameof(Leaderboard.DiscordChannelId))
                .IsUnique()
                .HasDatabaseName("leaderboards_index_2");

            entity
                .HasIndex(nameof(Leaderboard.DiscordServerId), nameof(Leaderboard.LeaderboardType))
                .HasDatabaseName("leaderboards_index_3");

            entity.HasIndex(e => e.LeaderboardType);
        }

        private static void ConfigureLeaderboardScores(EntityTypeBuilder<LeaderboardScore> entity, bool isMySql)
        {
            entity.ToTable("LeaderboardScores");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("LeaderboardScoreId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.LeaderboardId).IsRequired(), isMySql, "int unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordUserId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.Score).IsRequired(), isMySql, "int unsigned");

            ConfigureMySqlColumnType(
                entity
                    .Property(e => e.UpdatedAt)
                    .ValueGeneratedOnAddOrUpdate()
                    .HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.LeaderboardId).HasDatabaseName("IX_LeaderboardScore_LeaderboardsId");

            entity
                .HasIndex(e => new { e.DiscordUserId, e.LeaderboardId })
                .IsUnique()
                .HasDatabaseName("LeaderboardScore_index_2");

            entity
                .HasOne(e => e.Leaderboard)
                .WithMany(l => l.LeaderboardScores)
                .HasForeignKey(e => e.LeaderboardId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_leaderboard_scores_leaderboards");
        }

        private static void ConfigureLeaderboardScoreSource(
            EntityTypeBuilder<LeaderboardScoreSource> entity,
            bool isMySql
        )
        {
            entity.ToTable("LeaderboardScoreSource");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("LeaderboardScoreSourceId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.LeaderboardId).IsRequired(), isMySql, "int unsigned");
            ConfigureMySqlColumnType(
                entity.Property(e => e.DiscordUserIdActor).IsRequired(),
                isMySql,
                "bigint unsigned"
            );
            ConfigureMySqlColumnType(
                entity.Property(e => e.DiscordUserIdTarget).IsRequired(),
                isMySql,
                "bigint unsigned"
            );

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.LeaderboardId).HasDatabaseName("IX_LeaderboardScoreSource_LeaderboardsId");

            entity
                .HasIndex(e => new
                {
                    e.LeaderboardId,
                    e.DiscordUserIdActor,
                    e.DiscordUserIdTarget,
                })
                .HasDatabaseName("LeaderboardScoreSource_index_2");

            entity
                .HasOne(e => e.Leaderboard)
                .WithMany(l => l.LeaderboardScoreSources)
                .HasForeignKey(e => e.LeaderboardId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_leaderboard_score_source_leaderboards");
        }

        private static void ConfigureLeaderboardMessages(EntityTypeBuilder<LeaderboardMessage> entity, bool isMySql)
        {
            entity.ToTable("LeaderboardMessages");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("LeaderboardMessagesId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.LeaderboardId).IsRequired(), isMySql, "int unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordMessageId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.LeaderboardId).HasDatabaseName("IX_LeaderboardMessages_LeaderboardsId");

            entity
                .HasIndex(e => new { e.LeaderboardId, e.DiscordMessageId })
                .IsUnique()
                .HasDatabaseName("LeaderboardMessages_index_2");

            entity
                .HasOne(e => e.Leaderboard)
                .WithMany(l => l.LeaderboardMessages)
                .HasForeignKey(e => e.LeaderboardId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_leaderboard_messages_leaderboards");
        }

        private static void ConfigureWebsiteTraffic(EntityTypeBuilder<WebsiteTrafficAnalytics> entity, bool isMySql)
        {
            entity.ToTable("WebsiteTraffic");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("WebsiteTrafficId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.HashedIp).IsRequired(), isMySql, "binary(32)");
            ConfigureMySqlColumnType(
                entity.Property(e => e.ClickedInviteButton).HasDefaultValue(false),
                isMySql,
                "tinyint(1)"
            );
            ConfigureMySqlColumnType(
                entity.Property(e => e.WebsiteTrafficAnalyticsChannelId).IsRequired(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity
                .HasIndex(e => new { e.HashedIp, e.WebsiteTrafficAnalyticsChannelId })
                .IsUnique()
                .HasDatabaseName("UniqueIp");

            entity
                .HasOne(e => e.Channel)
                .WithMany()
                .HasForeignKey(e => e.WebsiteTrafficAnalyticsChannelId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_website_traffic_channels");
        }

        private static void ConfigureWebsiteTrafficMessages(
            EntityTypeBuilder<WebsiteTrafficAnalyticsMessage> entity,
            bool isMySql
        )
        {
            entity.ToTable("WebsiteTrafficMessages");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("WebsiteTrafficMessageId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.DiscordMessageId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.DiscordMessageId).IsUnique().HasDatabaseName("WebsiteTrafficMessage_index_1");

            entity
                .HasOne(e => e.Channel)
                .WithMany()
                .HasForeignKey(e => e.WebsiteTrafficAnalyticsChannelId)
                .HasPrincipalKey(e => e.Id)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_website_traffic_messages_channels");
        }

        private static void ConfigureWebsiteTrafficChannels(
            EntityTypeBuilder<WebsiteTrafficAnalyticsChannel> entity,
            bool isMySql
        )
        {
            entity.ToTable("WebsiteTrafficAnalyticsChannels");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("WebsiteTrafficAnalyticsChannelId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.ChannelId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.ChannelId).HasDatabaseName("WebsiteTrafficAnalyticsChannels_index_1");
            entity.HasIndex(e => e.GuildId).IsUnique().HasDatabaseName("WebsiteTrafficAnalyticsChannels_index_2");
        }

        private static void ConfigureMemberJoinMessages(EntityTypeBuilder<MemberJoinMessage> entity, bool isMySql)
        {
            entity.ToTable("MemberJoinMessages");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("MemberJoinMessageId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.DiscordMessageId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordChannelId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordUserId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity
                .HasIndex(e => new { e.GuildId, e.DiscordUserId })
                .IsUnique()
                .HasDatabaseName("MemberJoinMessages_index_1");
        }

        private static void ConfigureMemberLeaveChannels(EntityTypeBuilder<MemberLeaveChannel> entity, bool isMySql)
        {
            entity.ToTable("MemberLeaveChannels");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("MemberLeaveChannelId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.ChannelId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.ChannelId).HasDatabaseName("MemberLeaveChannels_index_1");
            entity.HasIndex(e => e.GuildId).IsUnique().HasDatabaseName("MemberLeaveChannels_index_2");
        }

        private static void ConfigureAutoKickRoles(EntityTypeBuilder<AutoKickRole> entity, bool isMySql)
        {
            entity.ToTable("RolesThatTriggerKicks");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("AutoKickRoleId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.RoleId).IsRequired(), isMySql, "bigint unsigned");

            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.GuildId).HasDatabaseName("RolesThatTriggerKicks_index_1");
            entity.HasIndex(e => e.RoleId).IsUnique().HasDatabaseName("RolesThatTriggerKicks_index_2");
        }

        private static void ConfigureCreatorProfiles(EntityTypeBuilder<CreatorProfile> entity, bool isMySql)
        {
            entity.ToTable("CreatorProfiles");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("CreatorProfileId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordUserId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.LastAdvertisedAtUtc), isMySql, "datetime(3)");
            PropertyBuilder<string> inviteCode = ConfigureMySqlColumnType(
                entity.Property(e => e.InviteCode).IsRequired(),
                isMySql,
                "varchar(64)"
            );
            if (isMySql)
            {
                inviteCode.UseCollation("utf8mb4_bin");
            }
            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity
                .HasIndex(e => new { e.GuildId, e.DiscordUserId })
                .IsUnique()
                .HasDatabaseName("CreatorProfiles_index_1");
            entity.HasIndex(e => e.InviteCode).IsUnique().HasDatabaseName("CreatorProfiles_index_2");
        }

        private static void ConfigureCreatorAcceptedAdvertisements(
            EntityTypeBuilder<CreatorAcceptedAdvertisement> entity,
            bool isMySql
        )
        {
            entity.ToTable("CreatorAcceptedAdvertisements");
            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("CreatorAcceptedAdvertisementId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );
            ConfigureMySqlColumnType(entity.Property(e => e.CreatorProfileId).IsRequired(), isMySql, "int unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.DiscordMessageId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );
            entity
                .HasIndex(e => new { e.CreatorProfileId, e.DiscordMessageId })
                .IsUnique()
                .HasDatabaseName("CreatorAcceptedAdvertisements_index_1");
            entity
                .HasOne(e => e.CreatorProfile)
                .WithMany(profile => profile.AcceptedAdvertisements)
                .HasForeignKey(e => e.CreatorProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private static void ConfigureCreatorAccounts(EntityTypeBuilder<CreatorAccount> entity, bool isMySql)
        {
            entity.ToTable("CreatorAccounts");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("CreatorAccountId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.CreatorProfileId).IsRequired(), isMySql, "int unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(
                entity.Property(e => e.Platform).HasConversion<string>().IsRequired(),
                isMySql,
                "varchar(16)"
            );
            PropertyBuilder<string> providerAccountId = ConfigureMySqlColumnType(
                entity.Property(e => e.ProviderAccountId).IsRequired(),
                isMySql,
                "varchar(128)"
            );
            if (isMySql)
            {
                providerAccountId.UseCollation("utf8mb4_bin");
            }
            ConfigureMySqlColumnType(entity.Property(e => e.DisplayName).IsRequired(), isMySql, "varchar(128)");
            ConfigureMySqlColumnType(entity.Property(e => e.AccountUrl).IsRequired(), isMySql, "varchar(512)");
            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity
                .HasIndex(e => new { e.CreatorProfileId, e.Platform })
                .IsUnique()
                .HasDatabaseName("CreatorAccounts_index_1");
            entity
                .HasIndex(e => new { e.GuildId, e.Platform, e.ProviderAccountId })
                .IsUnique()
                .HasDatabaseName("CreatorAccounts_index_2");

            entity
                .HasOne(e => e.CreatorProfile)
                .WithMany(p => p.Accounts)
                .HasForeignKey(e => e.CreatorProfileId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_creator_accounts_profiles");
        }

        private static void ConfigureCreatorGuildSettings(EntityTypeBuilder<CreatorGuildSettings> entity, bool isMySql)
        {
            entity.ToTable("CreatorGuildSettings");

            entity.HasKey(e => e.Id);
            ConfigureMySqlColumnType(
                entity.Property(e => e.Id).HasColumnName("CreatorGuildSettingsId").ValueGeneratedOnAdd(),
                isMySql,
                "int unsigned"
            );

            ConfigureMySqlColumnType(entity.Property(e => e.GuildId).IsRequired(), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.AdvertisingChannelId), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(entity.Property(e => e.CreatorRoleId), isMySql, "bigint unsigned");
            ConfigureMySqlColumnType(
                entity.Property(e => e.CooldownMinutes).HasDefaultValue(1200).IsRequired(),
                isMySql,
                "int"
            );
            ConfigureMySqlColumnType(
                entity.Property(e => e.CreatedAt).HasDefaultValueSql(GetCreatedAtDefaultSql(isMySql)),
                isMySql,
                "datetime(3)"
            );

            entity.HasIndex(e => e.GuildId).IsUnique().HasDatabaseName("CreatorGuildSettings_index_1");
        }

        private static string GetCreatedAtDefaultSql(bool isMySql) =>
            isMySql ? "UTC_TIMESTAMP(3)" : "CURRENT_TIMESTAMP";

        private static PropertyBuilder<TProperty> ConfigureMySqlColumnType<TProperty>(
            PropertyBuilder<TProperty> property,
            bool isMySql,
            string mySqlColumnType
        )
        {
            // Apply MySQL/MariaDB-specific column types only when using a MySQL provider.
            // Tests use SQLite, which has different type mappings and does not support these
            // provider-specific declarations consistently.

            if (isMySql)
            {
                property.HasColumnType(mySqlColumnType);
            }

            return property;
        }
    }
}
