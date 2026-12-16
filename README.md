# ANDtr Medical Device Safety

This is our ASP.NET Core MVC project for reviewing medical device safety and recall notices. Employees can create risk reviews, add their analysis, save findings, and share them with customers. Customers can read shared findings and employee comments, then leave feedback. Administrators manage user accounts and roles.

## Run the application

You will need the .NET 10 SDK and SQL Server LocalDB on Windows.

From the solution folder, run:

~~~powershell
dotnet restore
dotnet run --project ANDtrMedicalSafety
~~~

The app opens at http://localhost:5141 (or https://localhost:7273). On startup, it applies the database migrations and adds the initial roles, accounts, and safety notices.

The default database uses LocalDB. If you use another SQL Server instance, update the DefaultConnection value in ANDtrMedicalSafety/appsettings.json.

## Local test accounts

When the database is first created, it adds three local test accounts: the administrator can sign in with admin@andtr.com and Admin@123, the employee with employee@andtr.com and Employee@123, and the customer with customer@andtr.com and Customer@123. These accounts are for local testing only.

## Run the tests

~~~powershell
dotnet test ANDtrMedicalSafety.slnx
~~~

## Project folders

- ANDtrMedicalSafety/Controllers: request handling and application workflows
- ANDtrMedicalSafety/Data: database context and seed data
- ANDtrMedicalSafety/Models: database entities
- ANDtrMedicalSafety/ViewModels: data used by the views
- ANDtrMedicalSafety/Views: Razor pages
- ANDtrMedicalSafety/Migrations: database schema changes
- ANDtrMedicalSafety.Tests: automated tests
