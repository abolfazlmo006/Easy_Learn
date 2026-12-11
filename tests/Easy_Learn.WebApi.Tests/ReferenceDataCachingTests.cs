using AutoMapper;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.Mapping_Profile;
using Easy_Learn.Application.Services;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using Easy_Learn.Infrastructure.Repositories.Queries;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Reference-data caching: categories are shared data with a short TTL and explicit
/// invalidation on every write, while user/order aggregates (the admin dashboard)
/// are never served from that shared cache.
/// </summary>
public sealed class ReferenceDataCachingTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly CountingCommandInterceptor _counter = new();
    private readonly Easy_LearnDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly CategoryService _service;

    public ReferenceDataCachingTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_counter)
            .Options;
        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _context.Categories.AddRange(
            new CategoryEntity { Title = "Programming", Description = "code" },
            new CategoryEntity { Title = "Design", Description = "art" });
        _context.SaveChanges();

        _unitOfWork = new UnitOfWork(_context, TimeProvider.System);
        _cache = new MemoryCache(new MemoryCacheOptions());
        _service = CreateCategoryService(_unitOfWork, _cache);
    }

    public void Dispose()
    {
        _cache.Dispose();
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetAll_SecondCallWithinTtl_IsServedFromCache()
    {
        _counter.Reset();
        var first = await _service.GetAll();
        var queriesForFirstRead = _counter.SelectCount;

        _counter.Reset();
        var second = await _service.GetAll();

        queriesForFirstRead.Should().Be(1);
        first.Should().HaveCount(2);
        second.Should().BeEquivalentTo(first);
        _counter.SelectCount.Should().Be(0, "a second read within the TTL must not hit the database");
    }

    [Fact]
    public async Task GetAll_ReturnsACopy_CallerMutationDoesNotPoisonTheCache()
    {
        var first = await _service.GetAll();
        first[0].Title = "poisoned";
        first.Clear();

        var second = await _service.GetAll();

        second.Should().HaveCount(2, "callers receive copies, never the shared cached instances");
        second.Should().NotContain(c => c.Title == "poisoned");
    }

    [Fact]
    public async Task Add_InvalidatesTheCache_NextReadQueriesAgain()
    {
        await _service.GetAll();

        var response = await _service.Add(new CreateCategoryDto { Title = "Business", Description = "money" });
        response.SuccessFul.Should().BeTrue();
        _counter.Reset();

        var afterWrite = await _service.GetAll();

        _counter.SelectCount.Should().Be(1, "the write evicted the key, so the next read reloads");
        afterWrite.Should().HaveCount(3);
    }

    [Fact]
    public async Task Update_InvalidatesTheCache_NextReadReturnsTheNewValue()
    {
        await _service.GetAll();
        var id = _context.Categories.AsNoTracking().First().Id;

        var response = await _service.Update(
            new UpdateCategoryDto { Title = "Renamed", Description = "changed" }, id);
        response.SuccessFul.Should().BeTrue();
        _counter.Reset();

        var afterWrite = await _service.GetAll();

        _counter.SelectCount.Should().Be(1);
        afterWrite.Single(c => c.Id == id).Title.Should().Be("Renamed");
    }

    [Fact]
    public async Task Delete_InvalidatesTheCache_NextReadQueriesAgain()
    {
        await _service.GetAll();
        var id = _context.Categories.AsNoTracking().First().Id;

        await _service.Delete(id);
        _counter.Reset();

        var afterWrite = await _service.GetAll();

        _counter.SelectCount.Should().Be(1);
        afterWrite.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAll_IsSharedAcrossCallers_NotPerUser()
    {
        await _service.GetAll();

        // Another request scope / user: its own intercepted DbContext and UnitOfWork,
        // but the same process-wide cache.
        using var otherContext = new Easy_LearnDbContext(
            new DbContextOptionsBuilder<Easy_LearnDbContext>()
                .UseSqlite(_connection)
                .AddInterceptors(_counter)
                .Options);
        var otherService = CreateCategoryService(new UnitOfWork(otherContext, TimeProvider.System), _cache);

        _counter.Reset();
        var result = await otherService.GetAll();

        result.Should().HaveCount(2);
        _counter.SelectCount.Should().Be(0, "reference data is shared, not per user");

        // Control: with the shared entry gone the *same* second service must query,
        // proving the interceptor on its context is live and the 0 above is a cache hit.
        _cache.Remove(CategoryService.CategoriesCacheKey);
        _counter.Reset();
        var afterEviction = await otherService.GetAll();

        afterEviction.Should().HaveCount(2);
        _counter.SelectCount.Should().Be(1, "an evicted entry forces the second caller to query");
    }

    [Fact]
    public async Task GetAll_AfterTtlExpires_QueriesAgain()
    {
        var clock = new ManualClock();
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = clock });
        var service = CreateCategoryService(_unitOfWork, cache);

        await service.GetAll();
        clock.Advance(CategoryService.CategoriesCacheTtl + TimeSpan.FromSeconds(1));

        _counter.Reset();
        await service.GetAll();

        _counter.SelectCount.Should().Be(1, "the entry expired, so the next read reloads");
    }

    [Fact]
    public async Task AdminDashboard_IsNeverCached_EveryReadQueriesTheDatabase()
    {
        var query = new AdminDashboardQuery(_context);

        _counter.Reset();
        await query.GetDashboardAsync();
        var firstRead = _counter.SelectCount;

        _counter.Reset();
        await query.GetDashboardAsync();
        var secondRead = _counter.SelectCount;

        firstRead.Should().BeGreaterThan(0);
        secondRead.Should().Be(firstRead,
            "dashboard aggregates are user/order data and must never be served from the reference cache");
    }

    private static CategoryService CreateCategoryService(IUnitOfWork unitOfWork, IMemoryCache cache) =>
        new(unitOfWork, CreateMapper(), Mock.Of<IMessageSender>(), cache);

    private static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();

    private sealed class ManualClock : ISystemClock
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public DateTimeOffset UtcNow => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
