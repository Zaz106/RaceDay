# Part 3 API additions

Part 3 adds three operations to the 22 planned in [api-endpoint-plan.md](api-endpoint-plan.md), plus one optional query parameter on an existing route. The Part 1 plan is left unchanged. Both documents are checked against Swagger by `SwaggerTests`.

The MVC application never talks to Azure. Images are posted to these API routes as `multipart/form-data` (field name `file`), validated by the API (JPG, PNG or WEBP by file signature, 5 MB maximum), stored in Azure Blob Storage, and the resulting URL is saved in SQL Server.

| HTTP Method | Route | Description | Role Required | Request Body | Expected Response |
|---|---|---|---|---|---|
| POST | /api/events/{id}/banner | Uploads or replaces the banner image of an event the Organiser owns | Organiser | `multipart/form-data` with `file` | 200 OK - event with `bannerImageUrl` / 400 Bad Request - missing, oversized or wrong-type file / 401 Unauthorised / 403 Forbidden - another Organiser's event / 404 Not Found / 503 Service Unavailable - storage not configured or unreachable |
| POST | /api/users/me/picture | Uploads or replaces the logged-in user's profile picture | Any | `multipart/form-data` with `file` | 200 OK - profile with `profilePictureUrl` / 400 Bad Request - missing, oversized or wrong-type file / 401 Unauthorised / 503 Service Unavailable |
| GET | /api/events/mine | Lists only the Organiser's own events with enrolment, pending, category and result counts for the dashboard | Organiser | None | 200 OK - list of event summaries / 401 Unauthorised / 403 Forbidden |

## Added query parameter

`GET /api/events` accepts `upcoming=true` to return only events that have not started yet. It combines with the existing `date`, `type` and `location` filters and is used by the Participant home page.

## Added column

`Users.ProfilePictureUrl NVARCHAR(500) NULL` (EF Core migration `AddProfilePicture`).
