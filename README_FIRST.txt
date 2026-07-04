StudentSaver - .NET 8 WPF + MySQL

How to open in Visual Studio 2022:
1. Extract this ZIP.
2. Open StudentSaver/StudentSaver.sln.
3. Make sure Visual Studio 2022 has .NET 8 SDK and .NET desktop development workload installed.
4. Right-click Solution > Restore NuGet Packages.
5. Run SQL/STUDENTSAVERDB_Setup.sql in MySQL Workbench.
6. Edit Helpers/DatabaseHelper.cs for your MySQL username/password.
7. Edit Services/EmailService.cs for SMTP host, port, email, and app password.
8. Press F5.

Default test admin from SQL script:
username: admin
password: admin123

Hidden admin login: press Ctrl + Shift + A on Starting or Login window.
