using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace Infrastructure.Persistence;

public static class DevelopmentDataSeeder
{
    private static readonly byte[] DemoJpegBytes = Convert.FromBase64String(
        "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAP//////////////////////////////////////////////////////////////////////////////////////2wBDAf//////////////////////////////////////////////////////////////////////////////////////wAARCAABAAEDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAb/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIQAxAAAAF//8QAFBABAAAAAAAAAAAAAAAAAAAAAP/aAAgBAQABBQJ//8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAgBAwEBPwF//8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAgBAgEBPwF//8QAFBABAAAAAAAAAAAAAAAAAAAAAP/aAAgBAQAGPwJ//8QAFBABAAAAAAAAAAAAAAAAAAAAAP/aAAgBAQABPyF//9oADAMBAAIAAwAAABD/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oACAEDAQE/EAH/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oACAECAQE/EAH/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oACAEBAAE/EAH/2Q==");

    public static async Task SeedAsync(
        AppDbContext db,
        UserManager<DashboardAccount> userManager,
        RoleManager<IdentityRole<int>> roleManager,
        string demoPassword,
        IImageStorage imageStorage,
        CancellationToken cancellationToken = default)
    {
        var seedLabs = new[]
        {
            new Lab { Name = "Innovation Lab", Capacity = 24 },
            new Lab { Name = "Robotics Studio", Capacity = 18 },
            new Lab { Name = "Computer Science Lab", Capacity = 32 },
            new Lab { Name = "Design Workshop", Capacity = 20 },
            new Lab { Name = "Research Suite", Capacity = 16 },
            new Lab { Name = "Artificial Intelligence Lab", Capacity = 28 },
            new Lab { Name = "Networking Lab", Capacity = 22 },
            new Lab { Name = "Electronics Lab", Capacity = 20 },
            new Lab { Name = "Cybersecurity Lab", Capacity = 18 },
            new Lab { Name = "Multimedia Studio", Capacity = 26 }
        };

        var existingLabNames = (await db.Labs.Select(lab => lab.Name).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingLabs = seedLabs.Where(lab => !existingLabNames.Contains(lab.Name)).ToArray();
        if (missingLabs.Length > 0)
        {
            db.Labs.AddRange(missingLabs);
            await db.SaveChangesAsync(cancellationToken);
        }

        var labs = await db.Labs.OrderBy(lab => lab.Id).ToListAsync(cancellationToken);
        if (labs.Count == 0)
            return;

        string? demoFaceImagePath = null;
        string? demoIdImagePath = null;

        async Task EnsureDemoImagesAsync()
        {
            if (demoFaceImagePath is not null && demoIdImagePath is not null)
                return;

            await using var faceImageStream = new MemoryStream(DemoJpegBytes, writable: false);
            demoFaceImagePath = await imageStorage.SaveJpegAsync(
                faceImageStream, ImageCategory.Face, cancellationToken);

            await using var idImageStream = new MemoryStream(DemoJpegBytes, writable: false);
            demoIdImagePath = await imageStorage.SaveJpegAsync(
                idImageStream, ImageCategory.Id, cancellationToken);
        }

        if (!await db.Visitors.AnyAsync(cancellationToken))
        {
            // These shared 1x1 JPEG placeholders make demo records render in the UI.
            // Empty embeddings keep them out of real face-recognition use.
            await EnsureDemoImagesAsync();
            var now = DateTime.UtcNow;
            var visitors = new[]
            {
                new Visitor { MemberId = 240101, FullName = "Maya Hassan", Email = "maya.hassan@example.test", AcademicYear = 2, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-20), MembershipEndDate = now.AddDays(40) },
                new Visitor { MemberId = 240102, FullName = "Omar Khaled", Email = "omar.khaled@example.test", AcademicYear = 3, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-15), MembershipEndDate = now.AddDays(75) },
                new Visitor { MemberId = 240103, FullName = "Lina Mostafa", Email = "lina.mostafa@example.test", AcademicYear = 1, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-10), MembershipEndDate = now.AddDays(20) },
                new Visitor { MemberId = 240104, FullName = "Youssef Adel", Email = "youssef.adel@example.test", AcademicYear = 4, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-30), MembershipEndDate = now.AddDays(60) },
                new Visitor { MemberId = 240105, FullName = "Nour Ibrahim", Email = "nour.ibrahim@example.test", AcademicYear = 2, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-5), MembershipEndDate = now.AddDays(25) },
                new Visitor { MemberId = 240106, FullName = "Adam Farouk", Email = "adam.farouk@example.test", AcademicYear = 3, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-45), MembershipEndDate = now.AddDays(45) },
                new Visitor { MemberId = 240107, FullName = "Salma Nabil", Email = "salma.nabil@example.test", AcademicYear = 1, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-7), MembershipEndDate = now.AddDays(83) },
                new Visitor { MemberId = 240108, FullName = "Ziad Samir", Email = "ziad.samir@example.test", AcademicYear = 4, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, EmbeddingData = [], MembershipStartDate = now.AddDays(-12), MembershipEndDate = now.AddDays(18) }
            };

            void AssignLabs(Visitor visitor, params int[] indexes)
            {
                foreach (var lab in indexes.Select(index => labs[Math.Min(index, labs.Count - 1)]).DistinctBy(lab => lab.Id))
                    visitor.Labs.Add(lab);
            }

            AssignLabs(visitors[0], 0, 1);
            AssignLabs(visitors[1], 0, 2);
            AssignLabs(visitors[2], 1);
            AssignLabs(visitors[3], 2);
            AssignLabs(visitors[4], 3);
            AssignLabs(visitors[5], 3);
            AssignLabs(visitors[6], 4);
            AssignLabs(visitors[7], 0);

            db.Visitors.AddRange(visitors);
            await db.SaveChangesAsync(cancellationToken);
        }

        var savedVisitors = await db.Visitors.OrderBy(visitor => visitor.Id).ToListAsync(cancellationToken);

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<int>(roleName));
        }

        if (!await db.DashboardAccounts.AnyAsync(cancellationToken))
        {
            var admin = new DashboardAccount
            {
                FullName = "Demo Administrator",
                Email = "admin@example.test",
                UserName = "admin@example.test",
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true,
                Labs = labs.ToList()
            };
            var adminResult = await userManager.CreateAsync(admin, demoPassword);
            if (!adminResult.Succeeded)
                throw new InvalidOperationException($"Failed to seed admin account: {string.Join(", ", adminResult.Errors.Select(e => e.Description))}");
            await userManager.AddToRoleAsync(admin, RoleNames.Admin);

            var coordinator = new DashboardAccount
            {
                FullName = "Lab Coordinator",
                Email = "coordinator@example.test",
                UserName = "coordinator@example.test",
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true,
                Labs = labs.Take(2).ToList()
            };
            var coordinatorResult = await userManager.CreateAsync(coordinator, demoPassword);
            if (!coordinatorResult.Succeeded)
                throw new InvalidOperationException($"Failed to seed coordinator account: {string.Join(", ", coordinatorResult.Errors.Select(e => e.Description))}");
            await userManager.AddToRoleAsync(coordinator, RoleNames.User);
        }

        if (!await db.Registration_Requests.AnyAsync(cancellationToken))
        {
            await EnsureDemoImagesAsync();
            var now = DateTime.UtcNow;
            db.Registration_Requests.AddRange(
                new Registration_Request { MemberId = 240201, FullName = "Farah Mahmoud", Email = "farah.mahmoud@example.test", AcademicYear = 1, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, status = RequestStatus.Pending, SubmittedAt = now.AddHours(-3) },
                new Registration_Request { MemberId = 240202, FullName = "Karim Tarek", Email = "karim.tarek@example.test", AcademicYear = 2, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, status = RequestStatus.Pending, SubmittedAt = now.AddDays(-1) },
                new Registration_Request { MemberId = 240203, FullName = "Dina Ashraf", Email = "dina.ashraf@example.test", AcademicYear = 3, FaceImagePath = demoFaceImagePath!, IdImagePath = demoIdImagePath!, status = RequestStatus.Rejected, SubmittedAt = now.AddDays(-3) });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.EntryLogs.AnyAsync(cancellationToken))
        {
            var now = DateTime.UtcNow;
            var logs = Enumerable.Range(0, 28).Select(index => new EntryLog
            {
                LabId = labs[index % labs.Count].Id,
                VisitorId = index % 7 == 0 ? null : savedVisitors[index % savedVisitors.Count].Id,
                EventTime = now.Date.AddDays(-(index / 5)).AddHours(8 + (index * 3 % 10)).AddMinutes(index * 7 % 60),
                Status = index % 6 == 0 ? EntryStatus.Rejected : EntryStatus.Accepted
            });
            db.EntryLogs.AddRange(logs);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Warnings.AnyAsync(cancellationToken))
        {
            db.Warnings.AddRange(
                new Warning { LabId = labs[0].Id, warning = Alert.Crowded },
                new Warning { LabId = labs[Math.Min(2, labs.Count - 1)].Id, warning = Alert.Food_Or_Drink_Detected },
                new Warning { LabId = labs[Math.Min(3, labs.Count - 1)].Id, warning = Alert.Crowded });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.LogRotationConfigs.AnyAsync(cancellationToken))
        {
            db.LogRotationConfigs.Add(new LogRotationConfig
            {
                IsEnabled = false,
                RetentionDays = 90,
                RunAtHourUtc = 2
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
