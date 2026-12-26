using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q01
{
    Console.WriteLine("Q01");
    var today = new DateTime(2026, 3, 15);
    var cutoff = today.AddDays(-30);

    // Method syntax
    var inactiveMethod = db.StudentList
        .Where(student => student.AdmissionDate.Year == 2025
            && (student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc < cutoff))
        .OrderBy(student => student.User.LastLoginAtUtc ?? DateTime.MinValue)
        .ThenBy(student => student.StudentNumber)
        .Select(student => $"{student.StudentNumber} {student.User.FirstName} {student.User.LastName} " +
            $"last login: {(student.User.LastLoginAtUtc.HasValue ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd") : "never")}")
        .ToList();

    // Query syntax
    var inactiveQuery =
        (from student in db.StudentList
         where student.AdmissionDate.Year == 2025
            && (student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc < cutoff)
         orderby student.User.LastLoginAtUtc ?? DateTime.MinValue, student.StudentNumber
         select $"{student.StudentNumber} {student.User.FirstName} {student.User.LastName} " +
            $"last login: {(student.User.LastLoginAtUtc.HasValue ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd") : "never")}")
        .ToList();

    Console.WriteLine("Method syntax:");
    foreach (var line in inactiveMethod) Console.WriteLine(line);
    Console.WriteLine("Query syntax:");
    foreach (var line in inactiveQuery) Console.WriteLine(line);
    Console.WriteLine($"Same result: {inactiveMethod.SequenceEqual(inactiveQuery)}");
}

// Q02
{
    Console.WriteLine("\nQ02");

    // Method syntax
    var lessonsMethod = db.CourseList
        .Where(course => course.Code == "CS101")
        .SelectMany(course => course.Modules)
        .Where(module => module.SortOrder == 1)
        .SelectMany(module => module.Lessons)
        .OrderBy(lesson => lesson.SortOrder)
        .ToList();
    var totalMethod = lessonsMethod.Sum(lesson => lesson.EstimatedMinutes ?? 0);

    // Query syntax
    var lessonsQuery =
        (from course in db.CourseList
         where course.Code == "CS101"
         from module in course.Modules
         where module.SortOrder == 1
         from lesson in module.Lessons
         orderby lesson.SortOrder
         select lesson).ToList();
    var totalQuery = lessonsQuery.Sum(lesson => lesson.EstimatedMinutes ?? 0);

    Console.WriteLine("Method syntax:");
    foreach (var line in lessonsMethod.Select((lesson, index) =>
                 $"{index + 1}. {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)"))
        Console.WriteLine(line);
    Console.WriteLine($"Total: {totalMethod} min");

    Console.WriteLine("Query syntax:");
    foreach (var line in lessonsQuery.Select((lesson, index) =>
                 $"{index + 1}. {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)"))
        Console.WriteLine(line);
    Console.WriteLine($"Total: {totalQuery} min");
}

// Q03
{
    Console.WriteLine("\nQ03");
    var emptySections = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .Where(section => !section.Enrollments.Any())
        .OrderBy(section => section.SectionCode)
        .ToList();

    foreach (var section in emptySections)
        Console.WriteLine($"{section.SectionCode} {section.Course.Title} (capacity {section.Capacity})");
}

// Q04
{
    Console.WriteLine("\nQ04");
    var seniorInstructors = db.InstructorList
        .Where(instructor => instructor.Department.Code == "SE")
        .OrderBy(instructor => instructor.HireDate)
        .Take(5)
        .Select(instructor => new
        {
            instructor.HireDate,
            FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
            instructor.AcademicTitle
        })
        .ToList();

    foreach (var item in seniorInstructors)
        Console.WriteLine($"{item.HireDate:yyyy-MM-dd} {item.FullName}, {item.AcademicTitle}");
}

// Q05
{
    Console.WriteLine("\nQ05");
    const string dayOrder = "SMTWRF";   // Sunday .. Friday

    var myWeek = db.StudentList
        .Where(student => student.StudentNumber == "S202500108")
        .SelectMany(student => student.Enrollments)
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
        .SelectMany(enrollment => enrollment.Section.MeetingSlots)
        .OrderBy(slot => dayOrder.IndexOf(slot.DayCode))
        .ThenBy(slot => slot.StartTime)
        .Select(slot =>
            $"{slot.DayCode} {slot.StartTime:HH\\:mm}-{slot.EndTime:HH\\:mm} " +
            $"{slot.Section.Course.Code} {slot.Section.Course.Title} @ {slot.Section.Location}")
        .ToList();

    foreach (var line in myWeek) Console.WriteLine(line);
}

// Q06
{
    Console.WriteLine("\nQ06");
    var today = new DateTime(2026, 3, 15);

    var dashboard = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .Where(section => section.Instructors
            .Any(assignment => assignment.Instructor.EmployeeNumber == "EMP-2015-1000"))
        .Select(section => new
        {
            section.SectionCode,
            section.Capacity,
            Enrolled = section.Enrollments
                .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),
            Waitlist = section.Enrollments
                .Count(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
        })
        .Select(row => new
        {
            row.SectionCode,
            row.Capacity,
            row.Enrolled,
            row.Waitlist,
            FillPercent = row.Capacity == 0
                ? 0
                : (int)Math.Round(row.Enrolled * 100.0 / row.Capacity)
        })
        .OrderByDescending(row => row.FillPercent)
        .ThenBy(row => row.SectionCode)
        .ToList();

    foreach (var row in dashboard)
        Console.WriteLine($"{row.SectionCode} {row.Enrolled}/{row.Capacity} ({row.FillPercent}%) waitlist {row.Waitlist}");
}

// Q07
{
    Console.WriteLine("\nQ07");
    var paymentReport = db.PaymentMethodList
        .Select(method => new
        {
            method.Name,
            Total = method.Payments.Sum(payment => payment.Amount),
            Largest = method.Payments.Max(payment => (decimal?)payment.Amount) ?? 0
        })
        .OrderByDescending(row => row.Total)
        .ToList();

    foreach (var row in paymentReport)
        Console.WriteLine($"{row.Name} {row.Total:N0} EGP largest {row.Largest:N0}");
}

// Q08
{
    Console.WriteLine("\nQ08");
    var freeInstructors = db.InstructorList
        .Where(instructor => !instructor.SectionAssignments
            .Any(assignment => assignment.Section.Term.TermCode == "2026-SPRING"))
        .ToList();

    foreach (var instructor in freeInstructors)
        Console.WriteLine($"{instructor.Department.Code} {instructor.User.FirstName} {instructor.User.LastName} ({instructor.AcademicTitle})");
}

// Q09
{
    Console.WriteLine("\nQ09");
    var courseResults = db.CourseList
        .Where(course => course.Title.Contains("data", StringComparison.OrdinalIgnoreCase))
        .OrderBy(course => course.Code)
        .ToList();

    var programCount = db.ProgramList
        .Count(program => program.Name.Contains("data", StringComparison.OrdinalIgnoreCase));
    var departmentCount = db.DepartmentList
        .Count(department => department.Name.Contains("data", StringComparison.OrdinalIgnoreCase));
    var totalResults = courseResults.Count + programCount + departmentCount;

    Console.WriteLine($"{totalResults} results; Courses tab:");
    foreach (var course in courseResults)
        Console.WriteLine($"{course.Code} {course.Title}");
}

// Q10
{
    Console.WriteLine("\nQ10");
    var promotions = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .Where(section => section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED") < section.Capacity)
        .Where(section => section.Enrollments
            .Any(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST"))
        .Select(section => new
        {
            section.SectionCode,
            Next = section.Enrollments
                .Where(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
                .OrderBy(enrollment => enrollment.WaitlistPosition)
                .First()
        })
        .ToList();

    foreach (var row in promotions)
        Console.WriteLine($"{row.SectionCode}: promote {row.Next.Student.StudentNumber} (waitlist #{row.Next.WaitlistPosition})");
}

// Q11
{
    Console.WriteLine("\nQ11");
    var pageNumber = 2;
    var pageSize = 10;

    var rosterPage = db.SectionList
        .Where(section => section.SectionCode == "CS101-T6-S1")
        .SelectMany(section => section.Enrollments)
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Select(enrollment => enrollment.Student.User)
        .OrderBy(user => user.LastName)
        .ThenBy(user => user.FirstName)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .Select(user => $"{user.LastName}, {user.FirstName}")
        .ToList();

    Console.WriteLine(string.Join(" | ", rosterPage));
}

// Q12
{
    Console.WriteLine("\nQ12");
    var invoiceSummary = db.InvoiceList
        .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
        .Select(invoice => new
        {
            Lines = invoice.Items
                .Select(item => $"{item.Description} {item.LineAmount}")
                .ToList(),
            invoice.TotalAmount,
            invoice.PaidAmount,
            Remaining = invoice.TotalAmount - invoice.PaidAmount
        })
        .FirstOrDefault();

    if (invoiceSummary is null)
    {
        Console.WriteLine("Invoice not found");
    }
    else
    {
        foreach (var line in invoiceSummary.Lines) Console.WriteLine(line);
        Console.WriteLine($"Total {invoiceSummary.TotalAmount} Paid {invoiceSummary.PaidAmount} Remaining {invoiceSummary.Remaining}");
    }
}

// Q13
{
    Console.WriteLine("\nQ13");
    var emails = db.InvoiceList
        .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
        .Select(invoice => invoice.Student.User.Email)
        .Distinct()
        .OrderBy(email => email)
        .ToList();

    foreach (var batch in emails.Chunk(100))
        Console.WriteLine($"batch of {batch.Length}: {batch.First()} .. {batch.Last()}");
}

// Q14
{
    Console.WriteLine("\nQ14");
    var student = db.StudentList
        .Single(candidate => candidate.StudentNumber == "S202400059");

    var program = student.Memberships
        .Where(membership => membership.IsActive && !membership.IsDeleted)
        .Select(membership => membership.Program)
        .First();

    var passedCourseIds = student.Enrollments
        .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
        .Select(enrollment => enrollment.Section.Course.Id)
        .Distinct()
        .ToList();

    var nextCourses = program.ProgramCourses
        .Select(programCourse => programCourse.Course)
        .Where(course => course.IsActive)
        .Where(course => !passedCourseIds.Contains(course.Id))
        .Where(course => course.Prerequisites.All(prerequisite =>
            student.Enrollments.Any(enrollment =>
                enrollment.Section.Course.Id == prerequisite.PrerequisiteCourseId
                && enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
        .OrderBy(course => course.Code)
        .Select(course => course.Code)
        .ToList();

    Console.WriteLine($"{program.Code}, passed {passedCourseIds.Count} courses");
    Console.WriteLine(string.Join(", ", nextCourses));
}

// Q15
{
    Console.WriteLine("\nQ15");
    var probationAbsences = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m)
        .SelectMany(
            student => student.Enrollments
                .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
                .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
                .Where(enrollment => enrollment.AttendanceRecords
                    .Any(record => record.AttendanceStatus.Code == "ABSENT")),
            (student, enrollment) => new
            {
                student.StudentNumber,
                student.CurrentGpa,
                CourseCode = enrollment.Section.Course.Code
            })
        .ToList();

    foreach (var row in probationAbsences)
        Console.WriteLine($"{row.StudentNumber} {row.CurrentGpa:F2} {row.CourseCode}");
}

// Q16
{
    Console.WriteLine("\nQ16");
    var perfectAttendance = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING")
        .Where(enrollment => enrollment.AttendanceRecords.Any())
        .Where(enrollment => enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count)
        .Where(enrollment => enrollment.AttendanceRecords.All(record =>
            (record.AttendanceStatus.Code == "PRESENT" || record.AttendanceStatus.Code == "REMOTE")
            && record.MinutesLate == 0))
        .Select(enrollment => new
        {
            enrollment.Student.StudentNumber,
            CourseCode = enrollment.Section.Course.Code,
            Sessions = enrollment.AttendanceRecords.Count
        })
        .ToList();

    foreach (var row in perfectAttendance)
        Console.WriteLine($"{row.StudentNumber} {row.CourseCode} ({row.Sessions} sessions)");
}

// Q17
{
    Console.WriteLine("\nQ17");
    var riskStudents = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m
            && student.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"))
        .Select(student => new
        {
            student.StudentNumber,
            student.CurrentGpa,
            Owes = student.Invoices.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        })
        .Where(row => row.Owes > 0)
        .OrderBy(row => row.CurrentGpa)
        .ThenByDescending(row => row.Owes)
        .ToList();

    foreach (var row in riskStudents)
        Console.WriteLine($"{row.StudentNumber} GPA {row.CurrentGpa:F2} owes {row.Owes}");
}

// Q18
{
    Console.WriteLine("\nQ18");
    var hardestCourses = db.CourseList
        .Select(course => new
        {
            course.Code,
            Scores = course.Sections
                .Where(section => section.Term.TermCode == "2025-SPRING")
                .SelectMany(section => section.Enrollments)
                .Where(enrollment => enrollment.FinalScore != null)
                .Select(enrollment => enrollment.FinalScore!.Value)
                .ToList()
        })
        .Where(row => row.Scores.Any())
        .Select(row => new
        {
            row.Code,
            Average = row.Scores.Average(),
            Min = row.Scores.Min(),
            Max = row.Scores.Max()
        })
        .OrderBy(row => row.Average)
        .Take(5)
        .ToList();

    foreach (var row in hardestCourses)
        Console.WriteLine($"{row.Code} avg {row.Average:F2} min {row.Min:F2} max {row.Max:F2}");
}

// Q19
{
    Console.WriteLine("\nQ19");
    var gradedEnrollments = db.EnrollmentList
        .Where(enrollment => enrollment.Student.StudentNumber == "S202300178")
        .Where(enrollment => enrollment.FinalGrade != null)
        .OrderBy(enrollment => enrollment.Section.Term.StartDate)
        .ThenBy(enrollment => enrollment.Section.Course.Code)
        .ToList();

    var creditsEarned = gradedEnrollments
        .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
        .Sum(enrollment => enrollment.Section.Course.CreditHours);

    var lastTerm = gradedEnrollments
        .Select(enrollment => enrollment.Section.Term)
        .OrderByDescending(term => term.StartDate)
        .Select(term => term.TermCode)
        .FirstOrDefault() ?? "none";

    foreach (var enrollment in gradedEnrollments)
        Console.WriteLine($"{enrollment.Section.Term.TermCode} {enrollment.Section.Course.Code} " +
            $"{enrollment.FinalGrade} {enrollment.Section.Course.CreditHours}h");

    Console.WriteLine($"Credits earned: {creditsEarned}");
    Console.WriteLine($"Last term: {lastTerm}");
}

// Q20
{
    Console.WriteLine("\nQ20");
    var extraSectionCourses = db.CourseList
        .Select(course => new
        {
            course.Code,
            SpringSections = course.Sections
                .Where(section => section.Term.TermCode == "2026-SPRING")
                .ToList()
        })
        .Where(row => row.SpringSections.Any())
        .Where(row => row.SpringSections.All(section =>
            section.Enrollments
                .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED") * 100
            >= section.Capacity * 80))
        .Where(row => row.SpringSections.Any(section =>
            section.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")))
        .Select(row => new
        {
            row.Code,
            SectionCount = row.SpringSections.Count
        })
        .ToList();

    foreach (var row in extraSectionCourses)
        Console.WriteLine($"{row.Code}: {row.SectionCount} sections");
}