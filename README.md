# Student Grade Management System

A .NET MAUI Blazor Hybrid app for managing a local student directory.

## Project Overview

### Purpose

The Student Grade Management System is a desktop workspace for teachers to organise student records and follow academic progress in one place. It aims to reduce scattered spreadsheets and manual calculations while keeping the teacher in control of access to the gradebook.

### Scope

The planned system includes teacher sign-in and recovery, student profiles, programmes and classes, subjects and assessment components, mark entry, automatic totals and grades, semester history, performance dashboards, report previews and PDF export, and light/dark appearance settings. The first milestone focuses on protected access, student management and appearance preferences.

This build is a UI prototype for the wider academic workflow. Student profiles are saved locally as JSON and credentials use platform secure storage; the academic records, marks, grading rules and reports use demo data held in memory. SQLite is not connected yet, and demo academic changes are cleared when the app closes.

### Objectives

- Protect the teacher workspace with a password or quick PIN and a recovery flow.
- Keep student profiles searchable, editable and organised by programme and class.
- Make assessment marks, grade outcomes and semester results easier to review.
- Present class performance clearly and provide a print-to-PDF report preview.
- Offer theme and security preferences suited to a local desktop workflow.

## Milestone 1

- **Authentication:** Set up a teacher username, password and 4–8 digit quick PIN; lock the workspace or reset credentials with the one-time recovery code.
- **Student management:** Add and edit student profiles, search and filter the directory, activate or deactivate students, permanently delete profiles, and attach PNG, JPG or WebP profile pictures (up to 2 MB).
- **Themes and preferences:** Switch between light and dark appearance, choose an accent color, and choose whether permanent deletion requires confirmation.

Save the recovery code somewhere separate and secure; it is shown only immediately after workspace setup.

## Build

Install the Node.js dependencies once from the project directory:

```powershell
cd StudentGradeManagement
npm ci
cd ..
```

Then build the Windows target with the .NET 10 SDK and the MAUI workload. The build automatically regenerates the bundled Tailwind stylesheet from the Razor components and component stylesheet. Global resets and theme tokens live in `wwwroot\app.css`; the existing page-specific styles are in `wwwroot\components.css` while the UI is migrated to Tailwind utilities:

```powershell
dotnet build StudentGradeManagement\StudentGradeManagement.csproj -f net10.0-windows10.0.19041.0
```

To rebuild the stylesheet manually while developing, run `npm run build:css` from the `StudentGradeManagement` directory. Use `npm run watch:css` to rebuild it when component markup changes.
