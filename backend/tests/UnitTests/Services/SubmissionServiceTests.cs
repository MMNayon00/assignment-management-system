using Application.Common;
using Application.Dtos.Submissions;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using UnitTests.Helpers;
using Xunit;

namespace UnitTests.Services;

public sealed class SubmissionServiceTests
{
    private static CurrentUser AsUser(User u) => new(u.Id, u.Email, u.Role, u.ClassId);

    private sealed record Scenario(TestHarness H, User Teacher, User Student, Assignment Assignment, SubmissionService Service)
    {
        public CurrentUser StudentUser => AsUser(Student);
        public CurrentUser TeacherUser => AsUser(Teacher);
    }

    private static Scenario Arrange(TestHarness h, DateTime deadline, int maxMarks = 100)
    {
        var cls = h.AddClass("Grade 9", "G9");
        var subject = h.AddSubject("Maths", "MATH", cls.Id);
        var teacher = h.AddUser(UserRole.Teacher, "teacher@example.com");
        var student = h.AddUser(UserRole.Student, "student@example.com", cls.Id);
        h.AllocateTeacher(teacher.Id, subject.Id, cls.Id);
        var assignment = h.AddAssignment(cls.Id, subject.Id, teacher.Id, deadline, AssignmentStatus.Published, maxMarks);
        var service = new SubmissionService(h.Db, h.Clock, new SettingsService(h.Db));
        return new Scenario(h, teacher, student, assignment, service);
    }

    [Fact]
    public async Task First_submission_succeeds()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));

        var result = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("My answer", null));

        result.Id.Should().NotBeEmpty();
        result.Status.Should().Be("Submitted");
    }

    [Fact]
    public async Task Second_submission_to_the_same_assignment_is_rejected()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));
        await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        var act = () => s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Second", null));

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*already submitted*");
    }

    [Fact]
    public async Task Submission_before_the_deadline_is_not_late()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(1));

        var result = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Answer", null));

        result.IsLate.Should().BeFalse();
    }

    [Fact]
    public async Task Submission_after_the_deadline_is_flagged_late()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(-1));

        var result = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Late answer", null));

        result.IsLate.Should().BeTrue();
    }

    [Fact]
    public async Task Editing_before_the_deadline_succeeds_when_the_setting_allows_it()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));
        h.SetEditSetting(true);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        var updated = await s.Service.UpdateAsync(s.StudentUser, created.Id, new UpdateSubmissionRequest("Revised", null));

        updated.AnswerText.Should().Be("Revised");
    }

    [Fact]
    public async Task Editing_after_the_deadline_is_blocked()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(1));
        h.SetEditSetting(true);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        h.Clock.Advance(TimeSpan.FromDays(2)); // move past the deadline

        var act = () => s.Service.UpdateAsync(s.StudentUser, created.Id, new UpdateSubmissionRequest("Too late", null));

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*deadline*");
    }

    [Fact]
    public async Task Editing_is_blocked_when_the_setting_is_disabled()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));
        h.SetEditSetting(false);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        var act = () => s.Service.UpdateAsync(s.StudentUser, created.Id, new UpdateSubmissionRequest("Revised", null));

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*disabled*");
    }

    [Fact]
    public async Task A_returned_submission_permits_one_further_edit_even_after_the_deadline()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(1));
        h.SetEditSetting(false); // editing is otherwise disabled
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        await s.Service.UpdateStatusAsync(s.TeacherUser, created.Id, new UpdateSubmissionStatusRequest("ReturnedForResubmission"));
        h.Clock.Advance(TimeSpan.FromDays(3)); // now past the deadline

        var updated = await s.Service.UpdateAsync(s.StudentUser, created.Id, new UpdateSubmissionRequest("Resubmitted", null));
        updated.AnswerText.Should().Be("Resubmitted");
        updated.Status.Should().Be("Submitted");

        // The allowance is a single edit: a second attempt now falls back to the normal rules.
        var act = () => s.Service.UpdateAsync(s.StudentUser, created.Id, new UpdateSubmissionRequest("Again", null));
        await act.Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task Marks_within_range_are_accepted_and_set_status_to_graded_with_feedback_stored()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2), maxMarks: 50);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Answer", null));

        var graded = await s.Service.GradeAsync(s.TeacherUser, created.Id, new GradeSubmissionRequest(45, "Well done"));

        graded.Status.Should().Be("Graded");
        graded.Marks.Should().Be(45);
        graded.Feedback.Should().Be("Well done");
    }

    [Fact]
    public async Task Marks_above_the_maximum_are_rejected()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2), maxMarks: 50);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Answer", null));

        var act = () => s.Service.GradeAsync(s.TeacherUser, created.Id, new GradeSubmissionRequest(60, null));

        await act.Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task Negative_marks_are_rejected()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2), maxMarks: 50);
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Answer", null));

        var act = () => s.Service.GradeAsync(s.TeacherUser, created.Id, new GradeSubmissionRequest(-5, null));

        await act.Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task A_teacher_cannot_grade_a_submission_for_a_pair_they_do_not_teach()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));
        var otherTeacher = h.AddUser(UserRole.Teacher, "other@example.com");
        var created = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Answer", null));

        var act = () => s.Service.GradeAsync(AsUser(otherTeacher), created.Id, new GradeSubmissionRequest(10, null));

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
