let questions = [];
let currentQuestionIndex = 0;
let selectedAnswers = [];
let quizId = "";
let studentName = "";
let timerInterval;
let timeLeft = 30;

// Load categories from C# backend
async function loadCategories() {
    try {
        const response = await fetch("/api/categories");

        if (!response.ok) {
            throw new Error("Could not load categories.");
        }

        const categories = await response.json();
        const categorySelect = document.getElementById("category");

        categories.forEach(category => {
            const option = document.createElement("option");
            option.value = category;
            option.textContent = category;
            categorySelect.appendChild(option);
        });

    } catch (error) {
        console.error(error);
    }
}

// Start the quiz
async function startQuiz() {
    studentName = document.getElementById("studentName").value.trim();

    const category = document.getElementById("category").value;

    if (studentName === "" || category === "") {
        alert("Please enter your name and select a category.");
        return;
    }

    try {
        const response = await fetch("/api/quiz/start", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                studentName: studentName,
                category: category
            })
        });

        if (!response.ok) {
            throw new Error("Could not start the quiz.");
        }

        const data = await response.json();

        quizId = data.quizId;
        questions = data.questions;
        currentQuestionIndex = 0;
        selectedAnswers = [];

        document.getElementById("welcome").classList.add("hidden");
        document.getElementById("quiz").classList.remove("hidden");

        showQuestion();

    } catch (error) {
        alert("Unable to connect to the quiz server. Please try again.");
        console.error(error);
    }
}

// Display the current question
function showQuestion() {
    clearInterval(timerInterval);

    const question = questions[currentQuestionIndex];

    document.getElementById("questionNumber").textContent =
        `Question ${currentQuestionIndex + 1} of ${questions.length}`;

    document.getElementById("questionText").textContent = question.text;

    const optionsContainer = document.getElementById("options");
    optionsContainer.innerHTML = "";

    question.options.forEach((option, index) => {
        const button = document.createElement("button");

        button.textContent = option;
        button.onclick = () => chooseOption(index, button);

        optionsContainer.appendChild(button);
    });

    const progress =
        ((currentQuestionIndex + 1) / questions.length) * 100;

    document.getElementById("progressBar").style.width =
        progress + "%";

    document.getElementById("nextBtn").disabled = true;
    document.getElementById("nextBtn").textContent =
        currentQuestionIndex === questions.length - 1
            ? "Finish Quiz"
            : "Next Question";

    timeLeft = 30;
    updateTimer();

    timerInterval = setInterval(() => {
        timeLeft--;
        updateTimer();

        if (timeLeft <= 0) {
            clearInterval(timerInterval);
            nextQuestion();
        }
    }, 1000);
}

// Select an answer
function chooseOption(index, selectedButton) {
    if (selectedAnswers[currentQuestionIndex] !== undefined) {
        return;
    }

    selectedAnswers[currentQuestionIndex] = index;

    const buttons = document.querySelectorAll("#options button");

    buttons.forEach(button => {
        button.disabled = true;
    });

    selectedButton.style.border = "2px solid #e6bd63";

    document.getElementById("nextBtn").disabled = false;
}

// Update timer display
function updateTimer() {
    document.getElementById("timer").textContent =
        timeLeft + " seconds";
}

// Move to the next question
function nextQuestion() {
    clearInterval(timerInterval);

    if (currentQuestionIndex < questions.length - 1) {
        currentQuestionIndex++;
        showQuestion();
    } else {
        submitQuiz();
    }
}

// Send answers to C# backend
async function submitQuiz() {
    clearInterval(timerInterval);

    document.getElementById("nextBtn").disabled = true;

    const answers = questions.map((question, index) => ({
        questionId: question.id,
        selectedOption: selectedAnswers[index] ?? -1
    }));

    try {
        const response = await fetch("/api/quiz/submit", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                quizId: quizId,
                answers: answers
            })
        });

        if (!response.ok) {
            throw new Error("Could not submit quiz.");
        }

        const result = await response.json();
        showResult(result);

    } catch (error) {
        alert("Unable to submit your quiz. Please try again.");
        console.error(error);
        document.getElementById("nextBtn").disabled = false;
    }
}

// Display final result
function showResult(data) {
    document.getElementById("quiz").classList.add("hidden");
    document.getElementById("result").classList.remove("hidden");

    document.getElementById("resultName").textContent =
        "Student: " + studentName;

    document.getElementById("score").textContent =
        "Score: " + data.score;

    document.getElementById("percentage").textContent =
        "Percentage: " + data.percentage + "%";
}

// Restart the application
function resetApp() {
    clearInterval(timerInterval);

    questions = [];
    selectedAnswers = [];
    currentQuestionIndex = 0;
    quizId = "";

    document.getElementById("result").classList.add("hidden");
    document.getElementById("quiz").classList.add("hidden");
    document.getElementById("welcome").classList.remove("hidden");

    document.getElementById("studentName").value = "";
    document.getElementById("category").selectedIndex = 0;
}

// Load categories when website opens
document.addEventListener("DOMContentLoaded", loadCategories);