# IskoNect

**A Student Networking and Freelance Collaboration Platform**

IskoNect is a web app where PUP students offer services to each other, such as graphic design, video editing, programming and writing. Freelancers post service listings, clients send commission requests, and both sides track each request from Pending to Completed.

- **Live site:** https://iskonect.azurewebsites.net
- **Course:** COMP 019 - Applications Development and Emerging Technologies, BSCS 2-4, Group 3, Polytechnic University of the Philippines

IskoNect is a class project. It is not an official PUP website.

## Features

| Feature | What it does |
|---|---|
| Registration and login | Students sign up with their PUP email (`@iskolarngbayan.pup.edu.ph`). Pages depend on the role, Student or Administrator. Guests can browse without an account. |
| Student profiles | Program, year level, bio, skills, portfolio link and a profile photo. Anyone can view a freelancer's public profile. |
| Service listings | Freelancers create, edit and delete listings with a title, description, category, starting price and turnaround time. |
| Browse and search | Filter listings by keyword, category, delivery time and budget. |
| Commission requests | Clients send a request with a scope, budget and deadline. The freelancer accepts or declines it, and the client can edit or cancel it while it is Pending. |
| Status tracking | Every change from Pending to Accepted, In Progress and Completed is saved in a status log that both sides can see. |
| Ratings and reviews | After a commission is completed, the client rates the freelancer from 1 to 5 stars. |
| Messaging | Direct messages between students, with an inbox and unread counts. New messages appear without refreshing the page. |
| Reports | Users report listings or accounts that break the rules. |
| Admin panel | The administrator suspends accounts, manages categories, hides listings and resolves reports. |

## Built with

- ASP.NET Core MVC on .NET 11 (C#)
- Entity Framework Core, Code-First with migrations
- SQL Server (LocalDB on a PC, Azure SQL for the live site)
- ASP.NET Core Identity for accounts and roles
- Bootstrap 5
- NUnit for unit tests

## Project structure

```
StudentCommissionsHub.slnx          Solution
StudentCommissionsHub/              The web app
  Controllers/                      Handle requests and apply the business rules
  Models/                           Entities, view models and rule helpers (CommissionWorkflow, AccountRules)
  Views/                            Razor pages for each controller
  Data/                             ApplicationDbContext, migrations and the admin seeder
  Areas/Identity/                   Login, registration and account pages
  wwwroot/                          CSS, JavaScript, fonts and uploaded profile photos
StudentCommissionsHub.Tests/        NUnit tests (Arrange-Act-Assert)
```

## Run it on your computer

You need Visual Studio 2026 with the **ASP.NET and web development** workload and the .NET 11 SDK. If SQL Server LocalDB is missing, add **SQL Server Express LocalDB** under **Individual components** in the Visual Studio Installer.

1. Clone the repository and open `StudentCommissionsHub.slnx` in Visual Studio.
2. Set the administrator account in User Secrets. In the `StudentCommissionsHub` project folder, run:
   ```
   dotnet user-secrets set "AdminAccount:Email" "admin@example.com"
   dotnet user-secrets set "AdminAccount:Password" "<choose a strong password>"
   ```
   The admin account is created the first time the app starts. Without these two settings the app still runs, but there is no admin account.
3. Press **F5**. The app creates the `StudentCommissionsHub` database in LocalDB and applies the migrations on startup, so there is no need to run `Update-Database` first.
4. Register a student account with an email ending in `@iskolarngbayan.pup.edu.ph`.

To look at the data, open SQL Server Management Studio and connect to `(localdb)\mssqllocaldb`.

## Run the tests

In Visual Studio, open **Test > Test Explorer** and choose **Run All**. Or, from the repository folder:

```
dotnet test
```

The tests run against an in-memory database, so they don't need SQL Server.

## How we worked

Each module was built on its own `feature/...` or `fix/...` branch and merged into `main` through a pull request after review. The merged branches were deleted afterwards, and every one of them is still listed in the [closed pull requests](https://github.com/ralphrodite/StudentCommissionsHub/pulls?q=is%3Apr+is%3Aclosed).

## Team

| Member | Role |
|---|---|
| Loreign Seth Tribaco | Scrum Master |
| James Ralph Recopuerto | Developer, Documentation |
| Ericka Rhian Lapido | Developer, QA Tester |
| Andrew Buduan | QA Tester, Business Analyst |
| Jasmin Tubiera | Business Analyst, Documentation |
