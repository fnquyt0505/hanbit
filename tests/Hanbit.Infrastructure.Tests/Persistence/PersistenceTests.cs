using Hanbit.Domain.Progress;
using Hanbit.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

using Shouldly;

namespace Hanbit.Infrastructure.Tests.Persistence;

/// <summary>
/// Chỉ chạy khi có biến môi trường <c>HANBIT_TEST_DB</c> (chuỗi kết nối tới một PostgreSQL thử nghiệm — CI dùng container
/// postgres; máy dev có thể dùng một branch Neon riêng). Không có → bỏ qua (Skip).
/// </summary>
public sealed class DatabaseFactAttribute : FactAttribute
{
    public const string EnvironmentVariable = "HANBIT_TEST_DB";

    public DatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable)))
        {
            Skip = $"Chưa đặt {EnvironmentVariable} — bỏ qua test cần PostgreSQL.";
        }
    }
}

/// <summary>T8.1: model EF Core + migration Initial (không cần DB).</summary>
public class PersistenceModelTests
{
    private static HanbitDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<HanbitDbContext>().UseNpgsql("Host=localhost;Database=unused").Options);

    [Fact]
    public void Model_HasNoChangesWithoutMigration()
    {
        using var db = CreateContext();

        db.Database.HasPendingModelChanges().ShouldBeFalse("Model đổi nhưng chưa có migration — chạy dotnet ef migrations add.");
    }

    [Fact]
    public void Migrations_StartWithInitial()
    {
        using var db = CreateContext();

        db.Database.GetMigrations().First().ShouldEndWith("_Initial");
    }

    [Fact]
    public void LearnerProgress_MapsToSnakeCaseJsonbTable()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LearnerProgressRecord))!;

        entity.GetTableName().ShouldBe("learner_progress");
        entity.FindPrimaryKey()!.Properties.Single().GetColumnName().ShouldBe("user_id");
        entity.FindProperty(nameof(LearnerProgressRecord.Data))!.GetColumnType().ShouldBe("jsonb");
    }
}

/// <summary>T8.1: áp migration lên PostgreSQL thật + đọc/ghi jsonb.</summary>
public class PersistenceDatabaseTests
{
    [DatabaseFact]
    public async Task Migrate_ThenRoundTripJsonbProgress()
    {
        var baseConnection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(DatabaseFactAttribute.EnvironmentVariable))
        {
            Database = $"hanbit_test_{Guid.NewGuid():N}",
        };
        var options = new DbContextOptionsBuilder<HanbitDbContext>().UseNpgsql(baseConnection.ConnectionString).Options;

        await using var db = new HanbitDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();

            var now = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
            db.Users.Add(new AppUser { Id = "user-1", UserName = "google-1", CreatedAt = now }); // FK learner_progress → tài khoản (T8.2)
            db.LearnerProgress.Add(new LearnerProgressRecord
            {
                UserId = "user-1",
                SchemaVersion = 1,
                Data = """{"schemaVersion":1,"totalXp":42,"lessons":{"beginner/chao-hoi":{"status":"completed"}}}""",
                CreatedAt = now,
                UpdatedAt = now,
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var stored = await db.LearnerProgress.SingleAsync(p => p.UserId == "user-1");
            stored.SchemaVersion.ShouldBe(1);
            stored.UpdatedAt.ShouldBe(now);
            stored.Data.ShouldContain("\"totalXp\": 42"); // jsonb chuẩn hóa JSON (thêm khoảng trắng)

            var xp = await db.Database.SqlQuery<int>($"SELECT (data->>'totalXp')::int AS \"Value\" FROM learner_progress WHERE user_id = 'user-1'").SingleAsync();
            xp.ShouldBe(42);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}

/// <summary>T8.3: <see cref="EfProgressStore"/> — đọc/ghi jsonb, đồng bộ song song không mất cập nhật (khóa dòng). Cần PostgreSQL.</summary>
public class EfProgressStoreTests
{
    private sealed class Clock : Hanbit.Application.Abstractions.IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 11, 28, 5, 0, 0, TimeSpan.Zero);
    }

    [DatabaseFact]
    public async Task Update_CreatesThenUpdates_ParallelUpdatesAllApplied()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(DatabaseFactAttribute.EnvironmentVariable))
        {
            Database = $"hanbit_store_{Guid.NewGuid():N}",
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<HanbitDbContext>()
            .UseNpgsql(connection, npgsql => npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(1), null))
            .Options;
        var clock = new Clock();

        await using var setup = new HanbitDbContext(options);
        try
        {
            await setup.Database.MigrateAsync();
            setup.Users.Add(new AppUser { Id = "u1", UserName = "google-u1", CreatedAt = clock.UtcNow });
            await setup.SaveChangesAsync();

            (await new EfProgressStore(setup, clock).GetAsync("u1", default)).ShouldBeNull();

            // 10 thiết bị cùng lúc, mỗi lần +1 XP (cả lần tạo dòng đầu tiên chạy song song)
            await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var db = new HanbitDbContext(options);
                await new EfProgressStore(db, clock).UpdateAsync(
                    "u1",
                    current => (current ?? LearnerProgress.Empty(clock.UtcNow)) with { TotalXp = (current?.TotalXp ?? 0) + 1 },
                    default);
            }));

            await using var read = new HanbitDbContext(options);
            var stored = await new EfProgressStore(read, clock).GetAsync("u1", default);
            stored.ShouldNotBeNull();
            stored.TotalXp.ShouldBe(10);
            (await read.LearnerProgress.SingleAsync()).Data.ShouldContain("\"totalXp\": 10");
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>T12.5: bản lưu trước schema 2 (không có <c>games</c>) đọc ra thành schema 2, thành tích trò chơi rỗng.</summary>
    [DatabaseFact]
    public async Task Get_SchemaOneRow_ReadAsCurrentSchemaWithNoGames()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(DatabaseFactAttribute.EnvironmentVariable))
        {
            Database = $"hanbit_store_{Guid.NewGuid():N}",
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<HanbitDbContext>().UseNpgsql(connection).Options;
        var clock = new Clock();

        await using var db = new HanbitDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            db.Users.Add(new AppUser { Id = "u1", UserName = "google-u1", CreatedAt = clock.UtcNow });
            db.LearnerProgress.Add(new LearnerProgressRecord
            {
                UserId = "u1",
                SchemaVersion = 1,
                Data = """{"schemaVersion":1,"createdAt":"2026-11-20T00:00:00Z","lessons":{},"cards":{},"activity":[],"totalXp":7}""",
                CreatedAt = clock.UtcNow,
                UpdatedAt = clock.UtcNow,
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var stored = await new EfProgressStore(db, clock).GetAsync("u1", default);

            stored.ShouldNotBeNull();
            stored.SchemaVersion.ShouldBe(LearnerProgress.CurrentSchemaVersion);
            stored.TotalXp.ShouldBe(7);
            stored.Games.ShouldBeEmpty();
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
