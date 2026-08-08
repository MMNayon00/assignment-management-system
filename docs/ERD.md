# Entity Relationship Diagram

```mermaid
erDiagram
    Class ||--o{ Subject : "has"
    Class ||--o{ User : "enrolls (students)"
    Class ||--o{ TeacherAssignment : "covered by"
    Subject ||--o{ TeacherAssignment : "taught in"
    User ||--o{ TeacherAssignment : "teaches (teacher)"
    Class ||--o{ Assignment : "for"
    Subject ||--o{ Assignment : "in"
    User ||--o{ Assignment : "created by (teacher)"
    Assignment ||--o{ Submission : "receives"
    User ||--o{ Submission : "submits (student)"

    Class {
        guid Id PK
        string Name
        string Code UK
    }
    Subject {
        guid Id PK
        string Name
        string Code
        guid ClassId FK
    }
    User {
        guid Id PK
        string FullName
        string Email UK
        string PasswordHash
        int Role
        bool IsActive
        guid ClassId FK "nullable, students only"
    }
    TeacherAssignment {
        guid Id PK
        guid TeacherId FK
        guid SubjectId FK
        guid ClassId FK
    }
    Assignment {
        guid Id PK
        string Title
        string Description
        datetime Deadline
        int MaxMarks
        int Status
        guid ClassId FK
        guid SubjectId FK
        guid CreatedByTeacherId FK
    }
    Submission {
        guid Id PK
        guid AssignmentId FK
        guid StudentId FK
        string AnswerText
        string FileUrl "nullable"
        datetime SubmittedAt
        bool IsLate
        int Status
        int Marks "nullable"
        string Feedback "nullable"
    }
    AppSetting {
        guid Id PK
        string Key UK
        string Value
    }
```

Unique constraints worth noting:

- `Subject (ClassId, Code)` — subject codes are unique **within** a class.
- `TeacherAssignment (TeacherId, SubjectId, ClassId)` — an allocation is recorded once.
- `Submission (AssignmentId, StudentId)` — enforces one submission per student per assignment.
