using System;
using System.Threading.Tasks;
using GymManagementSystem.Core.Entities;
using GymManagementSystem.Core.Enums;
using GymManagementSystem.Core.Helpers;
using GymManagementSystem.Infrastructure;
using GymManagementSystem.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GymManagementSystem.Tests.Services
{
    public class SubscriptionServiceTests
    {
        private static AppDbContext NewDb(int planDays)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new AppDbContext(options);
            db.Members.Add(new Member { Id = 1, FullName = "Test Member", Phone = "0900000000", Gender = Gender.Male, IsActive = true });
            db.Plans.Add(new Plan { Id = 1, Name = "Test Plan", DurationInDays = planDays, Price = 1000, WithCoach = false, ProgramPrice = 0 });
            db.SaveChanges();
            return db;
        }

        private static async Task AddOldSubscription(AppDbContext db, DateOnly start, DateOnly end)
        {
            db.Subscriptions.Add(new Subscription { MemberId = 1, PlanId = 1, StartDate = start, EndDate = end, PriceCharged = 1000, CreatedByUserId = 1 });
            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task Create_WhenNoHistory_StartsToday()
        {
            var today = GymClock.Today();
            var db = NewDb(planDays: 30);
            var service = new SubscriptionService(db);

            var result = await service.CreateAsync(1, 1, 1, null, false);

            Assert.Null(result.Error);
            Assert.Equal(today, result.Subscription!.StartDate);
            Assert.Equal(today.AddDays(29), result.Subscription.EndDate);
        }

        [Fact]
        public async Task Create_WhenLastEndedExactlySevenDaysAgo_KeepsTheCycle()
        {
            var today = GymClock.Today();
            var db = NewDb(planDays: 30);
            await AddOldSubscription(db, today.AddDays(-37), today.AddDays(-7));
            var service = new SubscriptionService(db);

            var result = await service.CreateAsync(1, 1, 1, null, false);

            Assert.Equal(today.AddDays(-6), result.Subscription!.StartDate);
            Assert.Equal(today.AddDays(23), result.Subscription.EndDate);
        }

        [Fact]
        public async Task Create_WhenLastEndedEightDaysAgo_StartsToday()
        {
            var today = GymClock.Today();
            var db = NewDb(planDays: 30);
            await AddOldSubscription(db, today.AddDays(-38), today.AddDays(-8));
            var service = new SubscriptionService(db);

            var result = await service.CreateAsync(1, 1, 1, null, false);

            Assert.Equal(today, result.Subscription!.StartDate);
            Assert.Equal(today.AddDays(29), result.Subscription.EndDate);
        }

        [Fact]
        public async Task Create_WhenDailyPassCycleEndsInThePast_ResetsToToday()
        {
            var today = GymClock.Today();
            var db = NewDb(planDays: 1);
            await AddOldSubscription(db, today.AddDays(-5), today.AddDays(-5));
            var service = new SubscriptionService(db);

            var result = await service.CreateAsync(1, 1, 1, null, false);

            Assert.Equal(today, result.Subscription!.StartDate);
            Assert.Equal(today, result.Subscription.EndDate);
        }

        [Fact]
        public async Task Create_WhenRenewalAlreadyWaiting_ReturnsErrorAndAddsNothing()
        {
            var today = GymClock.Today();
            var db = NewDb(planDays: 30);
            await AddOldSubscription(db, today.AddDays(3), today.AddDays(32));
            var service = new SubscriptionService(db);

            var result = await service.CreateAsync(1, 1, 1, null, false);

            Assert.Null(result.Subscription);
            Assert.Equal("This member already has a renewal waiting", result.Error);
            Assert.Equal(1, await db.Subscriptions.CountAsync());
        }
    }
}