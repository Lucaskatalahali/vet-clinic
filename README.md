# 🐾 **VetClinic – Veterinary Appointment and Patient Tracking System**

| Academic information | Details |
| --- | --- |
| Student number | B231210582 |
| Full name | Lucas I. C. Katalahali |
| Course group | 1A |
| GitHub repository | [lucaskatalahali/vet-clinic-mcp](https://github.com/lucaskatalahali/vet-clinic-mcp) |
| University | Sakarya University |
| Faculty | Faculty of Computer and Information Sciences |
| Department | Computer Engineering |
| Course | Web Programming |
| Academic term | Fall 2026–2027 |

## Table of Contents

- [1. Project Overview](#1-project-overview)
- [2. Project Objectives](#2-project-objectives)
- [3. Technologies and Tools](#3-technologies-and-tools)
- [4. System Architecture](#4-system-architecture)
- [5. Database Design](#5-database-design)
- [6. User Roles and Authorization](#6-user-roles-and-authorization)
- [7. Main Features](#7-main-features)
- [8. Appointment Management](#8-appointment-management)
- [9. Vaccination Management](#9-vaccination-management)
- [10. Business Rules and Validation](#10-business-rules-and-validation)
- [11. REST API Integration](#11-rest-api-integration)
- [12. Artificial Intelligence Integration with MCP](#12-artificial-intelligence-integration-with-mcp)
- [13. Authentication and Security](#13-authentication-and-security)
- [14. Project Structure](#14-project-structure)
- [15. Installation and Configuration](#15-installation-and-configuration)
- [16. MCP Inspector Configuration](#16-mcp-inspector-configuration)
- [17. Conclusion](#17-conclusion)

## 1. Project Overview

VetClinic manages appointments and clinical records for a single veterinary clinic. Owners can register several pets, find a veterinarian who offers a particular service and request a time that fits both schedules. Staff review each request. After the visit, the assigned veterinarian can record examination findings and any vaccination administered.

The same scheduling rules support two ways to request an appointment. An owner can use the web form or ask an MCP client to find a slot and submit a request. Both paths create a **Pending** appointment that still requires staff approval.

![Owner dashboard with pet management shortcuts and upcoming visits](./VetClinic/Screenshots/03_OwnerDashboard.png)

*Figure 1. Owner dashboard with pet management shortcuts and upcoming visits.*

## 2. Project Objectives

- Let owners manage several pets and follow their vaccination schedules.
- Match each request to a qualified veterinarian and a time that covers the full service duration.
- Give staff a shared workflow for reviewing requests and recording clinical findings.
- Apply the same booking rules to the web interface and authenticated MCP clients.

## 3. Technologies and Tools

| Layer | Technology and responsibility |
| --- | --- |
| Web interface | ASP.NET Core MVC on .NET 10, Razor views, Bootstrap 5, HTML, CSS, JavaScript and jQuery validation |
| Authentication | ASP.NET Core Identity, role checks and resource ownership checks |
| REST | ASP.NET Core API controllers, JSON DTOs and browser `fetch()` |
| MCP | `ModelContextProtocol.AspNetCore` with Streamable HTTP transport |
| Business services | C# services for scheduling, veterinarians, vaccinations and dashboard data |
| Persistence | Entity Framework Core, LINQ, Code First migrations and PostgreSQL |
| Database provider | Npgsql for PostgreSQL |
| Development | Visual Studio 2026, pgAdmin 4, Git and GitHub |
| Inspection | Browser Developer Tools and MCP Inspector |

## 4. System Architecture

VetClinic is an ASP.NET Core MVC application. Razor views use page-specific ViewModels for form fields, validation and display. Controllers coordinate requests, while application services handle shared scheduling and clinical rules. Data transfer objects (DTOs) describe the data exchanged with clients.

The booking form reads available times through the REST API. It submits the final request through an MVC form. MCP tools resolve the caller's inputs and delegate to the same application services.

```mermaid
flowchart TD
    Form[Owner booking form] -->|GET available slots| API[REST controller]
    Form -->|POST appointment| MVC[AppointmentsController]
    Client[MCP client] -->|Streamable HTTP| Tools[MCP tools]
    API -->|ListAvailableSlotsAsync| Service[AppointmentService]
    MVC -->|CreateAsync| Service
    Tools -->|Search or create| Service
    Tools -->|Vaccination schedule| Vaccines[Vaccination service]
    Service --> DB[AppDbContext]
    Vaccines --> DB
    DB --> PG[(PostgreSQL)]
```

## 5. Database Design

Entity Framework Core maps the domain to PostgreSQL. Code First migrations track changes to the database schema.

The diagram shows the main domain relationships. It omits Identity's internal account tables and represents many-to-many associations directly. Attribute names are logical names for the report.

```mermaid
erDiagram
    USER ||--o{ PET : owns
    USER ||--o| VETERINARIAN : has_profile
    SPECIES ||--o{ PET : classifies
    VETERINARIAN }o--o{ SPECIALTY : practices
    VETERINARIAN }o--o{ CLINIC_SERVICE : offers
    VETERINARIAN ||--o{ VETERINARIAN_AVAILABILITY : works
    PET ||--o{ APPOINTMENT : attends
    VETERINARIAN ||--o{ APPOINTMENT : handles
    CLINIC_SERVICE ||--o{ APPOINTMENT : defines
    APPOINTMENT ||--o{ VACCINATION_RECORD : documents
    VACCINE ||--o{ VACCINATION_RECORD : identifies

    USER {
        string Id PK
        string Name
        string Email
    }
    VETERINARIAN {
        string Id PK, FK
        string LicenseNumber
        bool IsActive
    }
    PET {
        int Id PK
        string OwnerId FK
        int SpeciesId FK
        string Name
        string Breed
        date BirthDate
        decimal WeightKg
        datetime ArchivedAt
    }
    SPECIES {
        int Id PK
        string Name
        bool IsActive
    }
    SPECIALTY {
        int Id PK
        string Name
    }
    CLINIC_SERVICE {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
        bool RequiresVaccinationRecord
    }
    CLINIC_OPENING_HOURS {
        int Id PK
        string DayOfWeek
        time StartTime
        time EndTime
    }
    VETERINARIAN_AVAILABILITY {
        int Id PK
        string VeterinarianId FK
        string DayOfWeek
        time StartTime
        time EndTime
    }
    APPOINTMENT {
        int Id PK
        int PetId FK
        string VeterinarianId FK
        int ClinicServiceId FK
        datetime ScheduledFor
        string ServiceNameAtBooking
        int DurationMinutes
        decimal PriceAtBooking
        string Status
        string OwnerNote
        string ExaminationNote
    }
    VACCINE {
        int Id PK
        string Name
        bool IsActive
    }
    VACCINATION_RECORD {
        int Id PK
        int AppointmentId FK
        int VaccineId FK
        date AdministeredOn
        date NextDoseDate
    }
```

### Entity relationships

- A veterinarian shares the primary key of the corresponding Identity user. An owner is an Identity user associated with pets through `OwnerId`.
- Clinic opening hours apply to the entire clinic. The scheduling service compares them with each veterinarian's intervals by weekday and time. There is no direct foreign key between the two schedules.
- A vaccination record identifies its pet through the appointment. The appointment also identifies which veterinarian handled the visit.

## 6. User Roles and Authorization

The public home page displays active services, prices, durations and weekly opening hours. Visitors can register an owner account or sign in. After authentication, the home page selects the dashboard for the user's role.

| Role | Scope | Main actions |
| --- | --- | --- |
| **Admin** | Entire clinic | Manage the service catalogue, opening hours, species, specialties, vaccines, veterinarian accounts and availability. Review requests and appointment history. |
| **Veterinarian** | Assigned appointments and personal profile | Approve or reject requests, view today's appointments, complete visits and correct vaccination records for assigned visits. |
| **Owner** | Pets and appointments belonging to the signed-in account | Register and edit pets, request or cancel eligible appointments, view visit details and check vaccination dates. |

### Clinic administration

The administrator defines weekly opening intervals and assigns services and specialties to each veterinarian. A day can have separate morning and afternoon intervals. The clinic can therefore close for lunch without making that time bookable. The administrator also manages each veterinarian's working intervals.

![Administrator dashboard with clinic activity and appointment statistics](./VetClinic/Screenshots/27_AdminDashboardCompleted.png)

*Figure 2. Administrator dashboard with clinic activity and appointment statistics.*

### Veterinary work

The veterinarian's home page shows approved visits scheduled for the current clinic day. The appointment details page gives the veterinarian access to the owner's note before the examination.

![Assigned appointments for the current clinic day](./VetClinic/Screenshots/05_VeterinarianDashboard.png)

*Figure 3. Assigned appointments for the current clinic day.*

### Pet owners

Owners register their own accounts, manage their pets and review their appointments. Only the owner of a pet can request a booking for that pet through the owner interface or MCP tools.

## 7. Main Features

### Clinic services

The administrator selects the duration, price and active status of each service. The vaccination requirement determines which fields the veterinarian must complete during a visit.

| Service | Duration | Price (TRY) |
| --- | ---: | ---: |
| General Consultation | 30 min | 850 |
| Vaccination | 15 min | 650 |
| Dental Cleaning | 60 min | 2,500 |
| Dermatology Consultation | 30 min | 1,200 |
| Cardiology Consultation | 45 min | 1,800 |
| Surgical Consultation | 45 min | 1,500 |
| Routine Health Check | 30 min | 1,000 |
| Nail Trimming | 15 min | 300 |
| Postoperative Follow-up | 20 min | Free |

### Opening hours and veterinarian availability

The demonstration clinic opens Monday through Friday from 09:00 to 13:00 and from 14:00 to 18:00. It closes on weekends. Each veterinarian has an individual schedule within those intervals.

### Pet profiles

Owners record a pet's name, species, optional breed, date of birth and weight in kilograms. The profile links to vaccination records and the underlying appointments.

## 8. Appointment Management

The owner selects a pet, service and date. The booking form loads available veterinarians and start times. The owner can include an optional note before submitting the request.

### Appointment lifecycle

| Current state | Action | Result |
| --- | --- | --- |
| New request | Owner submits a valid booking through MVC or MCP | Pending |
| Pending | Administrator or assigned veterinarian approves | Approved |
| Pending | Administrator or assigned veterinarian rejects | Rejected |
| Pending or Approved | Owner cancels an eligible booking | Cancelled |
| Approved | Assigned veterinarian completes the visit once its start time has been reached | Completed |

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Approved
    Pending --> Rejected
    Pending --> Cancelled
    Approved --> Completed
    Approved --> Cancelled
```

![Approved appointments available for staff review](./VetClinic/Screenshots/02_ApprovedAppointments.png)

*Figure 4. Approved appointments available for staff review.*

![Appointment details and the owner’s note](./VetClinic/Screenshots/06_AppointmentDetails.png)

*Figure 5. Appointment details and the owner’s note.*

### Completing a visit

The assigned veterinarian may add an examination note of up to 700 characters. Services marked as requiring a vaccination record also require an active vaccine. The status update and vaccination insert share a database transaction. The update checks that the appointment is still approved, protecting against two submissions completing the same appointment.

![Appointment completion form](./VetClinic/Screenshots/21_CompleteAppointment1.png)

*Figure 6. Appointment completion form.*

![Vaccination fields and completion controls](./VetClinic/Screenshots/21_CompleteAppointment2.png)

*Figure 7. Vaccination fields and completion controls.*

![Appointment details after completion](./VetClinic/Screenshots/22_CompletedAppointment1.png)

*Figure 8. Appointment details after completion.*

### Appointment history

Staff can filter appointment history by status. Administrators see clinic-wide results, while veterinarians see their own assigned visits.

![Staff appointment history](./VetClinic/Screenshots/25_AppointmentHistory.png)

*Figure 9. Staff appointment history.*

![Appointment history filtered by status](./VetClinic/Screenshots/26_FilteredHistory.png)

*Figure 10. Appointment history filtered by status.*

## 9. Vaccination Management

Each record identifies the vaccine, administration date, optional next dose date and associated appointment. Owners can review previous doses and open the visit during which each dose was administered.

The schedule uses **Overdue**, **Due today** and **Upcoming** to describe a recorded next dose. The administration date comes from the clinic's local date when the visit is completed. If a next dose is supplied, it must be later than the administration date.

![Vaccination information for a registered pet](./VetClinic/Screenshots/24_VaccinationRecords1.png)

*Figure 11. Vaccination information for a registered pet.*

## 10. Business Rules and Validation

### How the clinic finds a free slot

1. Verify that the selected pet belongs to the authenticated owner and has not been archived.
2. Load the active service and its duration. Find active veterinarians who offer it.
3. Read opening hours and veterinarian availability for the requested weekday.
4. Generate candidate start times at five-minute intervals. Keep only future times for which the **entire service** fits inside both schedules.
5. Exclude overlaps with blocking appointments for either the pet or the veterinarian.
6. Group the remaining times by veterinarian. Recheck availability when the owner submits the request.

For example, a 15-minute vaccination starting at 12:45 fits before a 13:00 lunch break. A start at 12:50 would extend to 13:05 and must be excluded. The five-minute interval controls how often a start time is suggested. The service duration determines how long the appointment occupies the calendar.

### Conflict detection

Two appointments overlap when both comparisons below are true.

```csharp
existingStart < requestedEnd && requestedStart < existingEnd
```

A visit can start when the previous one ends. The clinic and the veterinarian must remain available for the full duration.

### Validation

Form validation provides immediate feedback. The server checks business rules again before saving. Examples include rejecting a future birth date, an invalid next dose date or a working interval outside clinic hours.

![Validation feedback for a veterinarian’s working interval](./VetClinic/Screenshots/availabilityerror.png)

*Figure 12. Validation feedback for a veterinarian’s working interval.*

### Changes and record retention

| Record | Management behaviour |
| --- | --- |
| Clinic service | Edit price, duration, name or active status. Inactive services are excluded from new bookings. |
| Veterinarian | Edit the profile, deactivate or reactivate it. Outstanding pending or approved appointments must be resolved before deactivation. |
| Pet | Archive a pet with clinical history and cancel outstanding appointments. A pet without clinical history can be removed permanently with its associated appointments. |
| Vaccination record | The responsible veterinarian can correct or delete an incorrect record while retaining the appointment. |
| Specialty | An assigned specialty cannot be deleted. |
| Opening interval | Removal is blocked if it would leave a veterinarian's availability outside clinic hours. |
| Appointment | Cancellation and rejection preserve the booking and its status in the history. |

### Date and time management

The application interprets appointment input in **Europe/Istanbul** local time and stores appointment timestamps in UTC. It preserves the service name, duration and price at booking so that a later catalogue change does not rewrite the visit's history.

## 11. REST API Integration

### Search for available appointments

**GET** `/api/appointments/available-slots` · Authenticated owner · JSON response

On **Book appointment**, selecting a pet, service and date triggers a browser request. The server obtains the owner's identity from the signed-in session. The client supplies three query parameters.

| Parameter | Type | Example | Meaning |
| --- | --- | --- | --- |
| `petId` | Integer | `3` | Active pet belonging to the current owner |
| `clinicServiceId` | Integer | `2` | Active service that determines the required duration |
| `date` | ISO date | `2026-12-21` | Requested day in the clinic's local time zone |

**Example request**

```http
GET /api/appointments/available-slots?petId=3&clinicServiceId=2&date=2026-12-21 HTTP/1.1
Host: localhost:7092
Accept: application/json
```

**Illustrative 200 OK response**, shortened to one veterinarian and three times. The example uses demonstration data. Use a future working day and IDs from your own database when repeating the request.

```json
{
  "petId": 3,
  "petName": "Laica",
  "clinicServiceId": 2,
  "serviceName": "Vaccination",
  "durationMinutes": 15,
  "price": 650,
  "date": "2026-12-21",
  "veterinarians": [
    {
      "veterinarianId": "c5ac43dc-2cb9-47d7-9d44-651b4fecf46b",
      "veterinarianName": "James Wilson",
      "availableTimes": ["09:00", "09:05", "09:10"]
    }
  ]
}
```

### LINQ filtering and response DTOs

The service uses LINQ to filter pets by owner and archive status, services by activity, veterinarians by service and availability by weekday. It loads potentially conflicting bookings for the requested day before testing candidate times. The API returns an `AvailableSlotsDto` containing grouped `VeterinarianAvailableSlotsDto` items. Each veterinarian's identifier appears once. A valid search with no available times returns an empty `veterinarians` array.

The following query restricts the search to active veterinarians who provide the selected service.

```csharp
var veterinariansQuery = _dbContext.Veterinarians
    .Where(v => v.IsActive &&
                v.ClinicServices.Any(s => s.Id == clinicServiceId));
```

The pet query also checks ownership before returning any data.

```csharp
var pet = await _dbContext.Pets
    .Where(p => p.Id == petId &&
                p.OwnerId == ownerId &&
                p.ArchivedAt == null)
    .Select(p => new { p.Id, p.Name })
    .SingleOrDefaultAsync();
```

### Browser integration

This simplified example shows how the page sends the selected values to the API.

```javascript
const url = new URL("/api/appointments/available-slots", window.location.origin);
url.searchParams.set("petId", petId);
url.searchParams.set("clinicServiceId", clinicServiceId);
url.searchParams.set("date", selectedDate);

const response = await fetch(url, {
    headers: { "Accept": "application/json" }
});

if (!response.ok) {
    throw new Error("Could not load available appointments.");
}

const data = await response.json();
```

The booking form handles invalid requests (400), authentication failures (401 or a login redirect), forbidden access (403) and unavailable resources (404). Selecting a time and submitting the form sends an MVC **POST** to `/Appointments/Create`. The controller converts the selected local time to UTC and calls `AppointmentService.CreateAsync`.

![Availability request in the browser’s Network panel](./VetClinic/Screenshots/32_REST_API_Request.png)

*Figure 13. Availability request in the browser’s Network panel.*

![JSON response with available veterinarians and start times](./VetClinic/Screenshots/33_REST_API_Response.png)

*Figure 14. JSON response with available veterinarians and start times.*

## 12. Artificial Intelligence Integration with MCP

The application exposes an authenticated MCP server at `/mcp`. An MCP client can inspect tool schemas, read owner-specific data and submit a booking. The demonstration uses MCP Inspector and requires no paid AI subscription.

| Tool | Access | Inputs and result |
| --- | --- | --- |
| `get_available_slots` | Read | Finds times by pet name, service name and date. Accepts a preferred veterinarian and optional IDs to resolve ambiguous names. |
| `get_vaccination_schedule` | Read | Looks up the owner's pet by name and returns vaccination history and upcoming doses. |
| `create_appointment` | Write | Accepts a pet ID, service ID, veterinarian ID, date, local start time and optional owner note. Returns the new appointment ID and pending status on success. |

![VetClinic tools discovered through MCP Inspector](./VetClinic/Screenshots/34_MCP_Tools.png)

*Figure 15. VetClinic tools discovered through MCP Inspector.*

### get_available_slots

**1. Find available times.** Call `get_available_slots` with the following sample arguments.

```json
{
  "petName": "Laica",
  "serviceName": "Vaccination",
  "date": "2026-12-21",
  "veterinarianName": "James Wilson"
}
```

![Available times for Laica with James Wilson](./VetClinic/Screenshots/35_MCP_AvailableSlots.png)

*Figure 16. Available times for Laica with James Wilson.*

### get_vaccination_schedule

**2. Check the vaccination schedule.** Call `get_vaccination_schedule` with `{"petName":"Laica"}`. Inspect the `history.records` and `schedule.upcomingDoses` collections. The former lists administered vaccines. The latter shows the latest expected dose for each vaccine with a recorded next date.

For example, an assistant can use the returned dates to answer “When is Laica’s next vaccination?” The following response uses demonstration data.

```json
{
  "history": {
    "petId": 3,
    "petName": "Laica",
    "records": [{
      "id": 1,
      "appointmentId": 1,
      "vaccineId": 1,
      "vaccineName": "Rabies",
      "administeredOn": "2026-12-18",
      "nextDoseDate": "2027-12-18"
    }]
  },
  "schedule": {
    "petId": 3,
    "petName": "Laica",
    "upcomingDoses": [{
      "vaccineId": 1,
      "vaccineName": "Rabies",
      "lastDoseDate": "2026-12-18",
      "nextDoseDate": "2027-12-18",
      "status": "Upcoming"
    }]
  }
}
```

### create_appointment

**3. Request a confirmed selection.** The tool description instructs the client to ask the owner to confirm the pet, service, veterinarian, date and time before writing. Use the IDs and a time returned by the current availability search.

```json
{
  "petId": 3,
  "clinicServiceId": 2,
  "veterinarianId": "c5ac43dc-2cb9-47d7-9d44-651b4fecf46b",
  "date": "2026-12-21",
  "startTime": "10:30",
  "ownerNote": "Vaccination appointment for Laica."
}
```

Example response with an illustrative database-generated ID.

```json
{
  "appointmentId": 19,
  "date": "2026-12-21",
  "startTime": "10:30",
  "status": "Pending",
  "message": "Appointment requested successfully. Awaiting clinic approval."
}
```

![Appointment creation through MCP Inspector](./VetClinic/Screenshots/37_MCP_CreateAppointment.png)

*Figure 17. Appointment creation through MCP Inspector.*

The server derives the owner ID from the authenticated caller. It checks availability again because another booking may have taken the time since the search. On success, the owner can verify the pending request under **My appointments**. A scheduling conflict is reported to the client with a reason.

### Shared service layer

The REST endpoint and MCP search tool call `ListAvailableSlotsAsync`. Both the MVC booking action and the MCP write tool call `CreateAsync`. The MCP client can therefore use the same scheduling rules as the browser.

## 13. Authentication and Security

ASP.NET Core Identity handles sign-in, password hashing and role membership. MVC POST actions use anti-forgery validation. The application checks resource ownership separately from role membership.

For example, the administrator manages clinic settings, while both administrators and veterinarians can review requests.

```csharp
[Authorize(Roles = "Admin,Veterinarian")]
```

Veterinarians can act only on their assigned appointments. Changing an identifier in a URL does not grant an owner access to another account's pet or booking. The MCP endpoint uses bearer authentication and derives the owner's identity from the authenticated request.

![Access denied for a restricted application page](./VetClinic/Screenshots/access_denied.png)

*Figure 18. Access denied for a restricted application page.*

Keep database passwords, authentication tokens and private configuration values outside the repository.

## 14. Project Structure

The project is organised into separate directories according to their responsibilities, following the ASP.NET Core MVC architectural pattern.

```text
vet-clinic/
│
├── VetClinic/
│   │
│   ├── Areas/
│   │   └── Identity/
│   │       └── Pages/
│   │           └── Account/
│   │
│   ├── Controllers/
│   │   ├── Api/
│   │   │   └── AppointmentSlotsController.cs
│   │   ├── AppointmentsController.cs
│   │   ├── ClinicOpeningHoursController.cs
│   │   ├── ClinicServicesController.cs
│   │   ├── HomeController.cs
│   │   ├── McpAuthController.cs
│   │   ├── PetsController.cs
│   │   ├── SpeciesController.cs
│   │   ├── SpecialtiesController.cs
│   │   ├── VaccinationRecordsController.cs
│   │   ├── VaccinesController.cs
│   │   ├── VeterinarianAvailabilityController.cs
│   │   └── VeterinariansController.cs
│   │
│   ├── Data/
│   │   └── AppDbContext.cs
│   │
│   ├── Dtos/
│   │
│   ├── Mcp/
│   │   └── Tools/
│   │       ├── AppointmentTools.cs
│   │       └── VaccinationTools.cs
│   │
│   ├── Migrations/
│   │
│   ├── Models/
│   │   ├── Enums/
│   │   │   └── AppointmentStatus.cs
│   │   ├── Appointment.cs
│   │   ├── ClinicOpeningHours.cs
│   │   ├── ClinicService.cs
│   │   ├── ErrorViewModel.cs
│   │   ├── Pet.cs
│   │   ├── Species.cs
│   │   ├── Specialty.cs
│   │   ├── User.cs
│   │   ├── VaccinationRecord.cs
│   │   ├── Vaccine.cs
│   │   ├── Veterinarian.cs
│   │   └── VeterinarianAvailability.cs
│   │
│   ├── Properties/
│   │   └── launchSettings.json
│   │
│   ├── Screenshots/
│   │
│   ├── Services/
│   │   ├── AppointmentService.cs
│   │   ├── ClinicScheduleRules.cs
│   │   ├── DashboardService.cs
│   │   ├── VaccinationService.cs
│   │   └── VeterinarianService.cs
│   │
│   ├── ViewModels/
│   │
│   ├── Views/
│   │   ├── Appointments/
│   │   ├── ClinicOpeningHours/
│   │   ├── ClinicServices/
│   │   ├── Home/
│   │   │   ├── Index.cshtml
│   │   │   ├── _AdminDashboard.cshtml
│   │   │   ├── _AppointmentTable.cshtml
│   │   │   ├── _OwnerDashboard.cshtml
│   │   │   ├── _PublicHome.cshtml
│   │   │   └── _VeterinarianDashboard.cshtml
│   │   ├── Pets/
│   │   ├── Shared/
│   │   │   ├── _Layout.cshtml
│   │   │   ├── _LoginPartial.cshtml
│   │   │   └── _ValidationScriptsPartial.cshtml
│   │   ├── Species/
│   │   ├── Specialties/
│   │   ├── VaccinationRecords/
│   │   ├── Vaccines/
│   │   ├── VeterinarianAvailability/
│   │   ├── Veterinarians/
│   │   ├── _ViewImports.cshtml
│   │   └── _ViewStart.cshtml
│   │
│   ├── wwwroot/
│   │   ├── css/
│   │   ├── images/
│   │   ├── js/
│   │   └── lib/
│   │
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── Program.cs
│   └── VetClinic.csproj
│
├── .gitignore
└── README.md
```

The directory structure above highlights the main components of the application. Individual DTOs, ViewModels, migration files and additional Razor views have been omitted for readability.

The separation of responsibilities facilitates code maintenance, improves organisation and allows business logic to be reused across MVC controllers, REST API endpoints and MCP tools.
## 15. Installation and Configuration

Install the .NET 10 SDK, PostgreSQL, Git and the EF Core CLI. Node.js and npm are needed for MCP Inspector. If the EF CLI is missing, install it with `dotnet tool install --global dotnet-ef --version "10.*"`.

### Clone and configure

Replace the sample repository URL with your own. Run the remaining commands in the directory containing `VetClinic.csproj`.

```powershell
git clone https://github.com/example-student/vet-clinic-mcp.git
cd vet-clinic-mcp/VetClinic
dotnet restore
```

Use the connection name from `Program.cs` in place of the example `DefaultConnection`. If the project has no `UserSecretsId`, run `dotnet user-secrets init` once. Supply local credentials and any required signing or administrator settings through User Secrets.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetclinic;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD"
```

### Start the application

Trust the HTTPS development certificate, apply the existing migrations and launch the web project.

```powershell
dotnet dev-certs https --trust
dotnet ef database update
dotnet run --launch-profile https
```

Use the HTTPS profile from `Properties/launchSettings.json` and the URL printed by the application. The demonstration used `https://localhost:7092`.

## 16. MCP Inspector Configuration

Keep the web application running. In Development, sign in as an owner and select **My account → Generate MCP token**. Keep the token private. In a second PowerShell window, start Inspector using the same session for the certificate settings and the launch command.

```powershell
$env:NODE_USE_SYSTEM_CA = "1"
$cert = Join-Path $env:TEMP "vetclinic.pem"
dotnet dev-certs https --export-path $cert --format PEM
$env:NODE_EXTRA_CA_CERTS = $cert
npx.cmd @modelcontextprotocol/inspector
```

The export is for the public development certificate. Keep private keys out of the project. If a trusted, current export is already available at that path, reuse it. Restart Inspector after changing certificate settings.

| Inspector setting | Example |
| --- | --- |
| Transport | Streamable HTTP |
| Server URL | `https://localhost:7092/mcp` |
| Authentication | Bearer token generated for the owner |
| Tool discovery | Connect → Tools → List Tools |

If Inspector reports `fetch failed`, verify the HTTPS port, confirm that the application is running and check the certificate path with `Test-Path $cert`. A response from `curl.exe -i https://localhost:7092/mcp` such as 401 indicates that the server answered an unauthenticated request. Use the actual development port and a fresh owner token in Inspector.

Select a tool, enter the arguments shown in [Section 12](#12-artificial-intelligence-integration-with-mcp) and choose **Run Tool**. Use a future working day and the identifiers returned for the signed-in owner. After creating a request, open **My appointments** to confirm its pending status.

## 17. Conclusion

The booking workflow connects a pet's clinical history with the clinic's working calendar. Owners can find a time through the browser or an MCP client, staff can review that request, and the assigned veterinarian can document the visit. The appointment links these steps so that the owner can trace a vaccination back to the visit where it was recorded.
