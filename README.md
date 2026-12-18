# LutzPath

A job application tracker for college students and recent graduates. Browse jobs by company, track application progress, prepare for interviews, and manage follow-up reminders.

Built with C#/.NET 10, ASP.NET Core Web APIs, EF Core, SQLite, Docker Compose, and a plain HTML/CSS/JavaScript frontend.

## Features

- Search 17 configured employer boards from Greenhouse, Lever, Ashby and SmartRecruiters.

- Jobs ordered by Date Found, with search, filters, and pagination.
- Company directories and individual job detail pages.
- Application statuses, interview dates, priority, notes, and preparation information.
- Follow-up and interview reminders.
- Master Word resume uploads, tailoring profiles, AI drafts, and versioned Word exports. See [resume setup](docs/resumes.md).
- Optional Google Sheets sync with permanent source IDs and protected application fields.

## Quick start

Install Docker Desktop and use Linux containers. From the repository root:

~~~powershell
docker compose up --build --detach
~~~

Open [LutzPath](http://localhost:3000). Create a student account with a password of 12–128 characters or sign in. A fresh checkout has no accounts.

### Upgrading existing profiles

Back up the data volumes before upgrading. Profiles created before login was introduced are preserved. A local operator must activate them before sign-in. Public registration cannot claim an existing email.
Run these commands from the repository root with the updated containers running. First identify the intended profile on your machine.

~~~powershell
docker compose exec userservice dotnet LutzPath.UserService.dll list-profiles
~~~

Replace 1 with that profile ID. Use activation only for an existing passwordless profile. Enter the password at the hidden prompt.

~~~powershell
docker compose exec userservice dotnet LutzPath.UserService.dll activate 1
~~~

To give a trusted account employer management access, verify its profile ID first, then run this separate command and sign in again.

~~~powershell
docker compose exec userservice dotnet LutzPath.UserService.dll grant-admin 1
~~~

The profile ID appears in Manage profile. Previously shared job postings are read-only for their linked profiles. Unlinked legacy jobs remain stored but are hidden. Sheets access requires the administrator role and the configured profile ID.

To run your configured Google Sheets integration, use both Compose files:

~~~powershell
docker compose -f docker-compose.yml -f docker-compose.sheets.yml up --build --detach
~~~

See [Google Sheets setup](docs/google-sheets.md) before enabling it. The base Compose file runs without Google credentials.

## Dashboard

Open **Dashboard** for application counts, open jobs by company and employer boards.
Interview and offer percentages use current statuses divided by submissions. Saved and Not Applied do not count as submissions.
The app does not track past status changes.

Employer boards are shared. Only administrators can manage them.
Choose a provider, enter a name and a public board token, then select **Add board** and **Sync now**.
The admin Integrations page supports standard provider-hosted job links. Greenhouse boards that use a custom careers hostname need a configuration entry before their first import.
Disable hides a board from discovery and recommendations and skips future automatic imports. Saved jobs stay in the tracker.
Each board shows its last successful sync. Failed imports keep the last successful listings.

## Getting recommendations

Open **Find jobs → For you** and choose **Edit preferences**. Enter comma-separated skills, interests and preferred locations, or select a job type. For example, try `Software, Data` under interests and `Chicago, Remote` under locations.

Each filled category counts once. The interface explains matched and unmatched preferences. Skills match titles or descriptions. Interests match titles. Location checks the listing location or its remote flag. Job type checks the internship or entry-level label. Graduation date is optional and does not affect the score.

The page shows up to 25 matching open postings from enabled boards. Saving a posting removes its exact link from that profile's recommendations. The score measures preference overlap.

## Using the workspace

Home shows priorities and first steps. In Find jobs, save a role directly or review its details first. Save up to five searches per account on this browser. Opening Explore checks for listings first imported since you last selected **Mark seen**. These alerts stay in the app. The first import date can differ from the employer posting date.

In Tracker, switch between List and Board. Use **Mark applied** after submitting the application on the employer site. Open a role to review status changes, tailor a resume or create a reminder. Archived groups rejected and withdrawn applications. A closed posting leaves your application intact.

To add an outside role, choose **Save a job**, paste the link and select **Import details**. LutzPath checks its imported catalog only. For an unknown link, enter the company and title manually. The service never visits the pasted URL.

## How discovery works

Docker Compose enables discovery. For a standalone Job Application Service, set `Discovery__Enabled=true`.
The first download starts with the service. Refresh Find jobs after a few seconds if it is empty.
The worker checks each employer hourly. If a feed fails or returns no valid listings, the worker keeps that employer's previous results and continues with the next company.
Use Find jobs to filter by employer, location, career level and remote work. Search applies all filters together.
Internship and entry-level labels use employer data and title keywords. Remote uses workplace type where available and location text for Greenhouse.
These labels are estimates. Check the employer link before applying.

Open jobs are shown by default. A missing posting closes after two consecutive successful, nonempty board refreshes omit it.
A returning posting reopens. Saved tracker entries remain unchanged. Repeated partial feeds can still cause incorrect closures.
Discovery shows one result per posting URL after ignoring tracking parameters such as `utm_source` and `gh_src`.
Different URLs for the same role can still appear separately.

To follow the code, start in `src/LutzPath.JobApplicationService/Discovery`.
The worker schedules imports. JobProviderRouter selects a provider to read JSON. The logging decorator counts results.
The importer updates one employer's listings per transaction and keeps closed listings for reference.
`GET /api/jobs/discover?q=engineer&page=1` returns up to 25 listings.

### Adding an employer

Edit `Companies` in `src/LutzPath.JobApplicationService/appsettings.json`.
Copy an entry for the same provider and set the employer's `Name`.
For `Greenhouse`, use the board token and the hostname from the posting's `absolute_url`.
For `Lever`, use the public US board URL. For example, `https://jobs.lever.co/zoox` uses `BoardToken` of `zoox` and `JobHost` of `jobs.lever.co`.
For `Ashby`, use the exact board name from the public URL. For example, `https://jobs.ashbyhq.com/ramp` uses `BoardToken` of `ramp` and `JobHost` of `jobs.ashbyhq.com`.
For `SmartRecruiters`, use the company identifier from its careers URL. This provider imports US postings only.
Keep each combination of `Provider` and `BoardToken` unique.
Set `Enabled` for the initial import. Rebuild with `docker compose up --build --detach` after editing.
Startup adds new boards to SQLite. It does not overwrite or remove existing boards. Use Integrations to enable or disable them.

## Services and data

| Service | Responsibility | Swagger |
| --- | --- | --- |
| User Service | Profiles | [localhost:5001/swagger](http://localhost:5001/swagger) |
| Job Application Service | Jobs, applications, and sheet sync | [localhost:5002/swagger](http://localhost:5002/swagger) |
| Reminder Service | Follow-ups, interviews, and deadlines | [localhost:5003/swagger](http://localhost:5003/swagger) |
| Resume Service | Master resumes, tailoring profiles, drafts, and Word exports | [health](http://localhost:5004/health) |

Each API owns a separate SQLite database. Services validate cross-service references through HTTP, using Docker service names inside containers. Nginx serves the frontend and proxies browser API requests.

| Database | Named volume | Container path |
| --- | --- | --- |
| Users | users-data | /data/users.db |
| Jobs and applications | applications-data | /data/jobapplications.db |
| Reminders | reminders-data | /data/reminders.db |
| Resumes and Word files | resumes-data | /data/resumes.db and /data/documents/ |

Docker prefixes volume names with the Compose project name. Reuse the same project to retain data. Containers apply checked-in EF Core migrations at startup.

~~~powershell
docker compose down
~~~

This preserves database volumes. Adding --volumes deletes their data.

## Repository layout

~~~text
frontend/       Static UI, Nginx configuration, and browser tests
src/            Four ASP.NET Core API projects and their migrations
tests/          Backend service, SQLite, HTTP client, and sync tests
scripts/        API, container, browser, and workbook-import utilities
docs/           Development, spreadsheet mapping, and sync guides
~~~

## Development and tests

Install the .NET 10 SDK for backend development:

~~~powershell
dotnet tool restore
dotnet restore LutzPath.sln
dotnet test LutzPath.sln --configuration Release
~~~

Browser tests also require Node.js and Microsoft Edge:

~~~powershell
npm.cmd ci --prefix frontend
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Frontend.ps1
~~~

Tests use isolated databases and test containers, not your saved workspace data.

## Documentation

- [Development and verification](docs/development.md): local APIs, REST behavior, migrations, and test scripts.
- [Frontend guide](frontend/README.md): navigation, source files, and browser behavior.
- [Spreadsheet field mapping](docs/spreadsheet-fields.md).
- [Google Sheets setup and automatic syncing](docs/google-sheets.md).

## Configuration and limits

Copy .env.example to .env only for a new setup; preserve your existing .env when updating. Host ports can be overridden there. Container-to-container traffic continues to use port 8080.

Credentials, databases, dependencies, build output, and private recovery artifacts are excluded from Git. Personal data in an existing Docker volume is not part of a GitHub push.

This setup is for local use. The APIs share ASP.NET Core cookie keys in the session-keys volume. Protect that volume like a credential. Browser sessions expire after eight hours. Sign out clears the browser cookie. Write requests require the X-LutzPath header set to 1. Use HTTPS before deploying beyond localhost. Reminders stay in the app. Keep one replica per API while using SQLite.
