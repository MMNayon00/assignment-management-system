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

/// <summary>
/// The largest test class, covering the submission rules: one submission per
/// student, the late flag, when an edit is permitted, and the grading bounds.
/// </summary>
public sealed class SubmissionServiceTests
{
    private static CurrentUser AsUser(User u) => new(u.Id, u.Email, u.Role, u.ClassId);

    /// <summary>
    /// The cast of characters most tests need, bundled so each test can grab them in
    /// one line instead of repeating six lines of setup.
    /// </summary>
    private sealed record Scenario(TestHarness H, User Teacher, User Student, Assignment Assignment, SubmissionService Service)
    {
        public CurrentUser StudentUser => AsUser(Student);
        public CurrentUser TeacherUser => AsUser(Teacher);
    }

    /// <summary>
    /// Builds a complete, valid world: a class with a subject, an allocated teacher, an
    /// enrolled student, and a published assignment with the given deadline.
    /// </summary>
    /// <param name="deadline">Placed before or after the harness clock to control lateness.</param>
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
    // The happy path.
    public async Task First_submission_succeeds()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));

        var result = await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("My answer", null));

        result.Id.Should().NotBeEmpty();
        result.Status.Should().Be("Submitted");
    }

    [Fact]
    // One submission per student per assignment; the second attempt must be refused.
    public async Task Second_submission_to_the_same_assignment_is_rejected()
    {
        using var h = new TestHarness();
        var s = Arrange(h, h.Clock.UtcNow.AddDays(2));
        await s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("First", null));

        var act = () => s.Service.SubmitAsync(s.StudentUser, s.Assignment.Id, new CreateSubmissionRequest("Second", null));

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*already submitted*");
    }

    [Fact]
    // The two halves of the late check, driven purely by where the deadline sits.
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
    // Editing rules. An ordinary edit needs BOTH the admin toggle on AND an unexpired
    // deadline — the next three tests take away one condition at a time.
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
    // The exception to the rule: once a teacher sends work back, the student may
    // resubmit even though the deadline has passed.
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
    // Grading: the happy path, then the bounds, then the permission check.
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
    // The allocation rule applies to grading just as it does to authoring.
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
