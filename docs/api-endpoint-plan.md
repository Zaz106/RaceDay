# RaceDay - API Endpoint Plan

Role legend: **None** = public, **Any** = any authenticated user, **Organiser** / **Participant** = role-restricted.

## Authentication

| HTTP Method | Route | Description | Role Required | Request Body | Expected Response |
|---|---|---|---|---|---|
| POST | /api/auth/register | Creates a new user account as either Organiser or Participant | None | `{ firstName, lastName, email, password, role, phoneNumber }` | 201 Created - user summary (no password) / 400 Bad Request - validation error / 409 Conflict - email already registered |
| POST | /api/auth/login | Authenticates a user and starts a session | None | `{ email, password }` | 200 OK - user info + role, session cookie set / 401 Unauthorised - invalid credentials |
| POST | /api/auth/logout | Ends the current session | Any | None | 200 OK - logged out / 401 Unauthorised - no active session |

## User Profile

| HTTP Method | Route | Description | Role Required | Request Body | Expected Response |
|---|---|---|---|---|---|
| GET | /api/users/me | Returns the logged-in user's own profile | Any | None | 200 OK - profile object / 401 Unauthorised |
| PUT | /api/users/me | Updates the logged-in user's own profile details | Any | `{ firstName, lastName, phoneNumber }` | 200 OK - updated profile / 400 Bad Request - validation error / 401 Unauthorised |

## Events

| HTTP Method | Route | Description | Role Required | Request Body | Expected Response |
|---|---|---|---|---|---|
| GET | /api/events | Lists all events, with optional filtering (date, type, location) | None | None | 200 OK - array of events |
| GET | /api/events/{id} | Returns full details for one event | None | None | 200 OK - event object / 404 Not Found |
| POST | /api/events | Creates a new event | Organiser | `{ name, description, eventDate, location, distanceKm, eventTypeId }` | 201 Created - event object / 400 Bad Request - validation error / 401 Unauthorised |
| PUT | /api/events/{id} | Updates an event owned by the logged-in organiser | Organiser | `{ name, description, eventDate, location, distanceKm, eventTypeId }` | 200 OK - updated event / 403 Forbidden - not the owner / 404 Not Found |
| DELETE | /api/events/{id} | Deletes an event owned by the logged-in organiser | Organiser | None | 204 No Content / 403 Forbidden - not the owner / 404 Not Found |

## Categories

| HTTP Method | Route | Description | Role Required | Request Body | Expected Response |
|---|---|---|---|---|---|
| GET | /api/events/{eventId}/categories | Lists all categories for an event | None | None | 200 OK - array of categories / 404 Not Found - event does not exist |
| POST | /api/events/{eventId}/categories | Adds a category to an event | Organiser | `{ name, minAge, maxAge, distanceKm }` | 201 Created - category object / 403 Forbidden - not event owner / 404 Not Found |
| PUT | /api/categories/{id} | Updates a category | Organiser | `{ name, minAge, maxAge, distanceKm }` | 200 OK - updated category / 403 Forbidden / 404 Not Found |
| DELETE | /api/categories/{id} | Removes a category | Organiser | None | 204 No Content / 403 Forbidden / 404 Not Found |
