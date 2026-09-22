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
