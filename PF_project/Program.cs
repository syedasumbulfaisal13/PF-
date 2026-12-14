using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Allow the browser to open index.html and other website files.
app.UseDefaultFiles();
app.UseStaticFiles();

// Store questions.
var questions = new List<QuizQuestion>
{
    // COMPUTER
    new(1, "Computer", "What does CPU stand for?",
        new[] { "Central Processing Unit", "Computer Personal Unit", "Central Program Utility", "Control Processing User" }, 0),

    new(2, "Computer", "Which device is used to type text?",
        new[] { "Monitor", "Keyboard", "Mouse", "Printer" }, 1),

    new(3, "Computer", "Which one is an input device?",
        new[] { "Monitor", "Speaker", "Mouse", "Projector" }, 2),

    new(4, "Computer", "What does RAM stand for?",
        new[] { "Read Access Memory", "Random Access Memory", "Run Access Machine", "Random Active Machine" }, 1),

    new(5, "Computer", "Which part displays information?",
        new[] { "Monitor", "Keyboard", "CPU fan", "Mouse" }, 0),

    // GENERAL KNOWLEDGE
    new(6, "General Knowledge", "What is the capital of Pakistan?",
        new[] { "Lahore", "Karachi", "Islamabad", "Quetta" }, 2),

    new(7, "General Knowledge", "How many days are in a week?",
        new[] { "5", "6", "7", "8" }, 2),

    new(8, "General Knowledge", "Which is the largest ocean?",
        new[] { "Atlantic", "Indian", "Arctic", "Pacific" }, 3),

    new(9, "General Knowledge", "Which planet is known as the Red Planet?",
        new[] { "Venus", "Mars", "Jupiter", "Mercury" }, 1),

    new(10, "General Knowledge", "How many months are in a year?",
        new[] { "10", "11", "12", "13" }, 2),

    // MATHEMATICS
    new(11, "Mathematics", "What is 5 + 7?",
        new[] { "10", "11", "12", "13" }, 2),

    new(12, "Mathematics", "What is 9 x 3?",
        new[] { "18", "21", "27", "30" }, 2),

    new(13, "Mathematics", "What is 100 divided by 10?",
        new[] { "5", "10", "20", "50" }, 1),

    new(14, "Mathematics", "What is the square of 6?",
        new[] { "12", "24", "36", "42" }, 2),

    new(15, "Mathematics", "What is 15 - 8?",
        new[] { "5", "6", "7", "8" }, 2),

    // SCIENCE
    new(16, "Science", "Which gas do humans need to breathe?",
        new[] { "Oxygen", "Carbon dioxide", "Nitrogen", "Hydrogen" }, 0),

    new(17, "Science", "What is the center of an atom called?",
        new[] { "Electron", "Nucleus", "Cell", "Molecule" }, 1),

    new(18, "Science", "Which organ pumps blood?",
        new[] { "Lungs", "Brain", "Heart", "Kidney" }, 2),

    new(19, "Science", "What is the chemical formula of water?",
        new[] { "CO2", "O2", "H2O", "NaCl" }, 2),

    new(20, "Science", "Which star is closest to Earth?",
        new[] { "Sirius", "The Sun", "Polaris", "Vega" }, 1),

    // ENGLISH
    new(21, "English", "What is the opposite of 'Hot'?",
        new[] { "Warm", "Cold", "Heat", "Boiling" }, 1),

    new(22, "English", "Choose the correct spelling.",
        new[] { "Beautifull", "Beutiful", "Beautiful", "Beautifal" }, 2),

    new(23, "English", "What is the plural of 'Child'?",
        new[] { "Childs", "Children", "Childes", "Childrens" }, 1),

    new(24, "English", "Which word is a noun?",
        new[] { "Run", "Beautiful", "Happiness", "Quickly" }, 2),

    new(25, "English", "What is the past tense of 'Go'?",
        new[] { "Goed", "Going", "Gone", "Went" }, 3)
};

// Store active quiz sessions in memory.
var quizSessions = new ConcurrentDictionary<string, QuizSession>();

// Get available categories.
app.MapGet("/api/categories", () =>
{
    var categories = questions
        .Select(q => q.Category)
        .Distinct()
        .ToList();

    return Results.Ok(categories);
});

// Start a quiz.
app.MapPost("/api/quiz/start", (StartQuizRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentName))
    {
        return Results.BadRequest("Student name is required.");
    }

    var selectedQuestions = questions
        .Where(q => q.Category == request.Category)
        .OrderBy(q => Random.Shared.Next())
        .Take(5)
        .ToList();

    if (selectedQuestions.Count == 0)
    {
        return Results.BadRequest("Invalid category.");
    }

    var quizId = Guid.NewGuid().ToString();

    quizSessions[quizId] = new QuizSession(
        request.StudentName,
        selectedQuestions
    );

    var publicQuestions = selectedQuestions.Select(q => new
    {
        id = q.Id,
        text = q.Text,
        options = q.Options
    });

    return Results.Ok(new
    {
        quizId = quizId,
        questions = publicQuestions
    });
});

// Submit answers and calculate the score.
app.MapPost("/api/quiz/submit", (SubmitQuizRequest request) =>
{
    if (!quizSessions.TryGetValue(request.QuizId, out var session))
    {
        return Results.BadRequest("Invalid or expired quiz.");
    }

    if (request.Answers == null ||
        request.Answers.Count != session.Questions.Count)
    {
        return Results.BadRequest("Invalid answers.");
    }

    int correctAnswers = 0;

    foreach (var question in session.Questions)
    {
        var answer = request.Answers.FirstOrDefault(
            a => a.QuestionId == question.Id
        );

        if (answer != null &&
            answer.SelectedOption == question.CorrectOption)
        {
            correctAnswers++;
        }
    }

    int score = correctAnswers * 10;

    double percentage =
        (double)correctAnswers / session.Questions.Count * 100;

    quizSessions.TryRemove(request.QuizId, out _);

    return Results.Ok(new
    {
        score = score,
        correctAnswers = correctAnswers,
        totalQuestions = session.Questions.Count,
        percentage = Math.Round(percentage, 2)
    });
});

// Check whether the server is running.
app.MapGet("/api/health", () =>
{
    return Results.Ok("QuizMaster server is running!");
});

app.Run();

// Data structures used by the backend.
record QuizQuestion(
    int Id,
    string Category,
    string Text,
    string[] Options,
    int CorrectOption
);

record StartQuizRequest(
    string StudentName,
    string Category
);

record SubmittedAnswer(
    int QuestionId,
    int SelectedOption
);

record SubmitQuizRequest(
    string QuizId,
    List<SubmittedAnswer> Answers
);

record QuizSession(
    string StudentName,
    List<QuizQuestion> Questions
);