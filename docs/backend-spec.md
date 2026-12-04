# Technical Specification: RuTeams (Back-end API)

## 1. General Information and Technology Stack

* **Project Name:** RuTeams
* **Purpose:** Back-end service for team and channel collaboration with post publishing, assignment distribution and grading, comments, and file attachments.
* **Platform and Stack:** .NET 10, ASP.NET Core Controller API, Clean Architecture.
* **Database and ORM:** PostgreSQL, Entity Framework Core (Code First + migrations).
* **Authentication and Authorization:** JWT Bearer (Access Token), password hashing.
* **Request Validation:** FluentValidation.
* **File Storage:** Files are saved in a separate directory on the host/server file system **outside the source code and application build directory** (e.g., `/var/lib/ruteams/uploads`).



## 2. Roles and Access Control

* **Global User Roles:** `User` and `Admin`.
* **Team Roles:** `Member` and `Owner`.
* **Permission Rules:**
* Any authenticated `User` can create a team and automatically receives the `Owner` role for that team.
* A global `Admin` has full access to managing users, teams, channels, and system content.
* Team members and a global `Admin` can create **posts** and **comments** (with attachments) in channels.
* A team's `Owner` and a global `Admin` can create **assignments** in a channel.
* **Assignment grading** (accepting with a grade and sending back for revision) is available to a team's `Owner` and a global `Admin`.





## 3. Functional Requirements

### 3.1. Registration and Sign-In

* New user registration and sign-in with credentials issuing a JWT Bearer token.
* Global user role management (`User` / `Admin`) for administrators.



### 3.2. Teams and Members

* Creating a team with generation of a unique invite code (and the ability to regenerate the code).
* Viewing a user's teams (or all teams for `Admin`).
* Joining a team using an invite code (`JoinByCode`).
* Direct adding and removing of team members by the team owner or a global `Admin`.



### 3.3. Channels

* Creating channels within a team and viewing the list of channels in a team.



### 3.4. Posts, Assignments, and Comments ("Posts Under Posts and Assignments")

* Creating **posts** within a channel with support for attached files.
* Creating **assignments** within a channel (title, description, optional deadline, attached files).
* Creating **comments** (posts and under assignments) with support for attached files.



### 3.5. File Management

* Uploading files to the server into the `Uploads/` directory while saving metadata (original filename, storage filename, MIME type, size, author).
* Attaching uploaded files to posts, assignments, assignment submissions, and comments.
* Downloading files by ID via the protected `GET /api/files/{id}` endpoint with access permission checks.



### 3.6. Assignment Submission and Grading (Status Lifecycle)

* Assignment state is stored individually for each member per assignment: `NotStarted`, `OnReview`, `NeedsRevision`, `Completed`.
* A member submits an assignment (files + comment) → status `OnReview`; if submitted by mistake, they can withdraw the submission back to `NotStarted` or `NeedsRevision`.
* Resubmission is available when in `NeedsRevision` and from `Completed` (transitioning to `OnReview`).
* The team owner or a global `Admin` reviews the work: accepts with a grade of `1–5` (and an optional comment) → `Completed`, or sends/returns it for revision with a comment → `NeedsRevision`.



## 4. Non-Functional Requirements and Architecture

* Adherence to **Clean Architecture** layers: `Domain`, `Application`, `Infrastructure`, `Api` (Controllers).
    * `Domain` does not depend on any other projects;
    * `Application` depends only on `Domain`;
    * `Infrastructure` implements the `Application` interfaces;
    * `Api` (Controllers) interacts only with `Application` and does not access `DbContext` directly.
* Unified error handling format:
    * expected business errors are returned via the Result pattern (without unnecessary exceptions in the normal flow), while unexpected failures and exceptions are caught centrally (`IExceptionHandler` / middleware) with appropriate HTTP status codes and without leaking internal details;
    * input DTOs are validated via FluentValidation.
* Support for EF Core migrations to deploy the database schema in PostgreSQL.