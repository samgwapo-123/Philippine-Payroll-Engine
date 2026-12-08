using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Payroll.Domain;
using Payroll.Web.Models;

namespace Payroll.Web.Data;

public static class DemoCafeSeeder
{
    private static readonly (string First, string Last, decimal Salary)[] Staff =
    [
        ("Mina", "Reyes", 24800m), ("Luca", "Santos", 26500m), ("Nica", "Flores", 23900m),
        ("Paolo", "Cruz", 28200m), ("Aya", "Garcia", 25500m), ("Eli", "Ramos", 27100m),
        ("Toni", "Mendoza", 24600m), ("Bea", "Navarro", 29400m), ("Ivo", "Castro", 26100m),
        ("Lia", "Aquino", 23500m), ("Noel", "Rivera", 27800m), ("Cora", "Bautista", 25200m),
        ("Javi", "Lim", 28700m), ("Sela", "Dizon", 24300m), ("Rafi", "Tan", 26900m)
    ];

    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> users,
        string? employeeEmail, string? employeePassword, CancellationToken cancellationToken = default)
    {
        ApplicationUser? employeeUser = null;
        if (!string.IsNullOrWhiteSpace(employeeEmail) && !string.IsNullOrWhiteSpace(employeePassword))
        {
            employeeUser = await users.FindByEmailAsync(employeeEmail);
            if (employeeUser is null)
            {
                employeeUser = new ApplicationUser { UserName = employeeEmail, Email = employeeEmail, EmailConfirmed = true };
                var created = await users.CreateAsync(employeeUser, employeePassword);
                if (!created.Succeeded) throw new InvalidOperationException("Configured demo employee account could not be created.");
            }
            if (!await users.IsInRoleAsync(employeeUser, "Employee")) await users.AddToRoleAsync(employeeUser, "Employee");
        }

        var existingEmployees = await db.Employees.Where(x => x.EmployeeNumber.StartsWith("CAF-")).OrderBy(x => x.EmployeeNumber).ToListAsync(cancellationToken);
        if (existingEmployees.Count > 0)
        {
            if (employeeUser is not null && existingEmployees[0].ApplicationUserId is null)
            {
                existingEmployees[0].ApplicationUserId = employeeUser.Id;
                await db.SaveChangesAsync(cancellationToken);
            }
            return;
        }

        var employees = Staff.Select((person, index) => new Employee
        {
            EmployeeNumber = $"CAF-{index + 1:000}",
            GivenName = person.First,
            FamilyName = person.Last,
            MonthlySalary = person.Salary,
            EmploymentStart = new DateOnly(2023 + (index % 3), 1 + (index % 10), 1),
            GovernmentIdMasked = $"FAKE-ID-••••-{index + 1:0000}",
            ApplicationUserId = index == 0 ? employeeUser?.Id : null
        }).ToList();
        db.Employees.AddRange(employees);

        var periods = new[]
        {
            new PayPeriod { StartDate = new(2026, 6, 1), EndDate = new(2026, 6, 15), PayDate = new(2026, 6, 15), CutoffNumber = 1, WorkingDays = 10, State = PayrollState.Draft },
            new PayPeriod { StartDate = new(2026, 5, 16), EndDate = new(2026, 5, 31), PayDate = new(2026, 5, 31), CutoffNumber = 2, WorkingDays = 10, State = PayrollState.ForReview },
            new PayPeriod { StartDate = new(2026, 5, 1), EndDate = new(2026, 5, 15), PayDate = new(2026, 5, 15), CutoffNumber = 1, WorkingDays = 11, State = PayrollState.Approved },
            new PayPeriod { StartDate = new(2026, 4, 16), EndDate = new(2026, 4, 30), PayDate = new(2026, 4, 30), CutoffNumber = 2, WorkingDays = 11, State = PayrollState.Released },
            new PayPeriod { StartDate = new(2026, 4, 1), EndDate = new(2026, 4, 15), PayDate = new(2026, 4, 15), CutoffNumber = 1, WorkingDays = 11, State = PayrollState.Voided }
        };
        db.PayPeriods.AddRange(periods);
        for (var index = 0; index < employees.Count; index++)
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                Employee = employees[index], PayPeriod = periods[0], PaidDays = periods[0].WorkingDays - index % 3,
                EnteredBy = "demo-seed", OverrideReason = index % 3 == 0 ? null : "Fictional demo attendance"
            });
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = "demo-seed", EntityType = "DemoDataset", EntityId = "fictional-cafe",
            Action = "Seeded", AfterJson = "{\"employees\":15,\"periods\":5,\"amounts\":\"no payroll records precomputed\"}"
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
