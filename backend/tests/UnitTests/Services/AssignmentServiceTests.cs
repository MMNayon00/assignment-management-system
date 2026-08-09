using Application.Common;
using Application.Dtos.Assignments;
using Application.Dtos.Submissions;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using UnitTests.Helpers;
using Xunit;

namespace UnitTests.Services;

/// <summary>
/// Tests for the assignment access rules — mostly negative cases, since "who is
/// forbidden from what" is the part of the system most worth pinning down.
/// </summary>
public sealed class AssignmentServiceTests
{
    /// <summary>
    /// Converts a seeded entity into the CurrentUser a service expects — the test-side
    /// stand-in for what CurrentUserAccessor builds from a JWT at runtime.
    /// </summary>
    private static CurrentUser AsUser(User u) => new(u.Id, u.Email, u.Role, u.ClassId);

    [Fact]
    // A student holds no teaching allocation, so creation must be refused.
    public async Task Student_cannot_create_an_assignment()
    {
        using var h = new TestHarness();
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var student = h.AddUser(UserRole.Student, "s@example.com", cls.Id);
        var service = new AssignmentService(h.Db, h.Clock);

        var act = () => service.CreateAsync(AsUser(student),
            new CreateAssignmentRequest("T", "D", h.Clock.UtcNow.AddDays(1), 100, cls.Id, subject.Id));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    // Being a teacher is not enough — the specific class/subject pair must be allocated.
    public async Task Teacher_cannot_create_an_assignment_for_a_pair_they_do_not_teach()
    {
        using var h = new TestHarness();
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var teacher = h.AddUser(UserRole.Teacher, "t@example.com");
        // No teacher allocation created for this teacher.
        var service = new AssignmentService(h.Db, h.Clock);

        var act = () => service.CreateAsync(AsUser(teacher),
            new CreateAssignmentRequest("T", "D", h.Clock.UtcNow.AddDays(1), 100, cls.Id, subject.Id));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    // Allocation is per subject and class, so an unallocated teacher cannot edit this one.
    public async Task Teacher_cannot_act_on_another_teachers_assignment()
    {
        using var h = new TestHarness();
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var owner = h.AddUser(UserRole.Teacher, "owner@example.com");
        var other = h.AddUser(UserRole.Teacher, "other@example.com");
        h.AllocateTeacher(owner.Id, subject.Id, cls.Id);
        var assignment = h.AddAssignment(cls.Id, subject.Id, owner.Id, h.Clock.UtcNow.AddDays(2));
        var service = new AssignmentService(h.Db, h.Clock);

        var act = () => service.UpdateAsync(AsUser(other), assignment.Id,
            new UpdateAssignmentRequest("New", "New", h.Clock.UtcNow.AddDays(3), 100));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    // Unpublished work must stay invisible to students.
    public async Task Student_assignment_list_excludes_drafts()
    {
        using var h = new TestHarness();
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var teacher = h.AddUser(UserRole.Teacher, "t@example.com");
        var student = h.AddUser(UserRole.Student, "s@example.com", cls.Id);
        h.AddAssignment(cls.Id, subject.Id, teacher.Id, h.Clock.UtcNow.AddDays(2), AssignmentStatus.Published, title: "Published");
        h.AddAssignment(cls.Id, subject.Id, teacher.Id, h.Clock.UtcNow.AddDays(2), AssignmentStatus.Draft, title: "Draft");
        var service = new AssignmentService(h.Db, h.Clock);

        var result = await service.ListForStudentAsync(AsUser(student), new AssignmentListQuery());

        result.Items.Should().ContainSingle();
        result.Items.Single().Title.Should().Be("Published");
    }

    [Fact]
    // Students see only their own class, even when the subject names match.
    public async Task Student_assignment_list_excludes_other_classes()
    {
        using var h = new TestHarness();
        var myClass = h.AddClass("Grade 9", "G9");
        var otherClass = h.AddClass("Grade 10", "G10");
        var mySubject = h.AddSubject("Maths", "MATH", myClass.Id);
        var otherSubject = h.AddSubject("Maths", "MATH", otherClass.Id);
        var teacher = h.AddUser(UserRole.Teacher, "t@example.com");
        var student = h.AddUser(UserRole.Student, "s@example.com", myClass.Id);
        h.AddAssignment(myClass.Id, mySubject.Id, teacher.Id, h.Clock.UtcNow.AddDays(2), title: "Mine");
        h.AddAssignment(otherClass.Id, otherSubject.Id, teacher.Id, h.Clock.UtcNow.AddDays(2), title: "Theirs");
        var service = new AssignmentService(h.Db, h.Clock);

        var result = await service.ListForStudentAsync(AsUser(student), new AssignmentListQuery());

        result.Items.Should().ContainSingle();
        result.Items.Single().Title.Should().Be("Mine");
    }

    [Fact]
    // Uses the real SubmissionService to create the submission, so the test proves the
    // guard against the same state the application would actually produce.
    public async Task Deleting_an_assignment_with_submissions_is_blocked()
    {
        using var h = new TestHarness();
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var teacher = h.AddUser(UserRole.Teacher, "t@example.com");
        var student = h.AddUser(UserRole.Student, "s@example.com", cls.Id);
        h.AllocateTeacher(teacher.Id, subject.Id, cls.Id);
        var assignment = h.AddAssignment(cls.Id, subject.Id, teacher.Id, h.Clock.UtcNow.AddDays(2));

        var submissions = new SubmissionService(h.Db, h.Clock, new SettingsService(h.Db));
        await submissions.SubmitAsync(AsUser(student), assignment.Id, new CreateSubmissionRequest("Answer", null));

        var service = new AssignmentService(h.Db, h.Clock);
        var act = () => service.DeleteAsync(AsUser(teacher), assignment.Id);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*submissions*");
    }
}
