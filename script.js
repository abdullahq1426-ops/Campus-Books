const bookButtons = document.querySelectorAll(".book-choice");
const searchBox = document.getElementById("book-search");
const courseFilter = document.getElementById("course-filter");
let selectedBook = null;

function showBook(button) {
  selectedBook = button;
  const row = button.closest("tr");
  const title = button.textContent.trim();
  const cover = document.getElementById("preview-cover");

  cover.src = button.dataset.cover;
  cover.alt = "Cover of " + title;
  document.getElementById("preview-title").textContent = title;
  document.getElementById("preview-description").textContent = button.dataset.summary;
  document.getElementById("preview-course").textContent = row.cells[1].textContent;
  document.getElementById("preview-condition").textContent = row.cells[2].textContent;
  document.getElementById("preview-price").textContent = row.cells[3].textContent;
  document.getElementById("book-preview").style.borderColor = button.dataset.accent;

  for (const book of bookButtons) {
    book.closest("tr").classList.toggle("selected-book", book === button);
  }
}

function filterBooks() {
  const search = searchBox.value.trim().toLowerCase();
  const course = courseFilter.value;
  let firstMatch = null;
  let count = 0;

  for (const button of bookButtons) {
    const row = button.closest("tr");
    const matchesSearch = row.textContent.toLowerCase().includes(search);
    const matchesCourse = course === "" || row.cells[1].textContent === course;
    row.hidden = !matchesSearch || !matchesCourse;

    if (!row.hidden) {
      count++;
      if (!firstMatch) firstMatch = button;
    }
  }

  document.getElementById("result-count").textContent =
    count === 0 ? "No books found." : count + (count === 1 ? " book found." : " books found.");
  document.getElementById("book-preview").hidden = count === 0;

  if (firstMatch && (!selectedBook || selectedBook.closest("tr").hidden)) {
    showBook(firstMatch);
  }
}

function addBook() {
  if (!selectedBook) return;

  const list = document.getElementById("reading-list");
  const title = selectedBook.textContent.trim();

  for (const item of list.children) {
    if (item.getAttribute("data-title") === title) return;
  }

  const item = document.createElement("li");
  item.setAttribute("data-title", title);
  item.dataset.price = parseFloat(selectedBook.closest("tr").cells[3].textContent);
  item.textContent = title + " - " + item.dataset.price + " SAR";

  const remove = document.createElement("button");
  remove.type = "button";
  remove.textContent = "Remove";
  remove.setAttribute("aria-label", "Remove " + title);
  remove.addEventListener("click", function () {
    item.remove();
    updateReadingList();
  });

  item.append(remove);
  list.append(item);
  updateReadingList();
}

function updateReadingList() {
  const list = document.getElementById("reading-list");
  const count = list.children.length;
  let total = 0;

  for (const item of list.children) {
    total += Number(item.dataset.price);
  }

  const label = count === 1 ? " book selected." : " books selected.";
  document.getElementById("reading-summary").textContent =
    count + label + " Total: " + total + " SAR.";
  document.getElementById("reading-empty").hidden = count > 0;
  document.getElementById("clear-reading-list").disabled = count === 0;
}

function clearReadingList() {
  document.getElementById("reading-list").textContent = "";
  updateReadingList();
}

function checkForm(event) {
  event.preventDefault();
  const form = event.target;
  const name = form.elements.namedItem("fullName");
  const email = form.elements.namedItem("email");
  const password = form.elements.namedItem("password");
  const confirm = form.elements.namedItem("confirmPassword");
  const feedback = form.querySelector(".form-status");
  let field = null;
  let message = "";

  for (const input of form.querySelectorAll("input")) {
    input.setAttribute("aria-invalid", "false");
  }

  if (name && !name.value.trim()) {
    field = name;
    message = "Enter your full name.";
  } else if (!email.value.trim() || email.validity.typeMismatch) {
    field = email;
    message = "Enter a valid email address.";
  } else if (password.value.length < 8) {
    field = password;
    message = "Use at least 8 characters for the password.";
  } else if (confirm && confirm.value !== password.value) {
    field = confirm;
    message = "The passwords do not match.";
  }

  if (field) {
    field.setAttribute("aria-invalid", "true");
    field.focus();
    feedback.className = "form-status error";
    feedback.textContent = message;
  } else {
    feedback.className = "form-status success";
    feedback.textContent = "The form passed validation.";
    form.reset();
  }
}

if (searchBox) {
  for (const button of bookButtons) {
    button.addEventListener("click", function () { showBook(button); });
  }
  searchBox.addEventListener("input", filterBooks);
  courseFilter.addEventListener("change", filterBooks);
  document.getElementById("catalog-filters").addEventListener("submit", function (event) {
    event.preventDefault();
    filterBooks();
  });
  document.getElementById("reset-filters").addEventListener("click", function () {
    searchBox.value = "";
    courseFilter.value = "";
    filterBooks();
  });
  document.getElementById("save-book").addEventListener("click", addBook);
  document.getElementById("clear-reading-list").addEventListener("click", clearReadingList);
  filterBooks();
  updateReadingList();
}

for (const form of document.querySelectorAll(".account-form")) {
  form.addEventListener("submit", checkForm);
}
