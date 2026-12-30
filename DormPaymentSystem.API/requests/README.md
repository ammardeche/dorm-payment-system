# HTTP requests (httpyac)

## First time (2 minutes)
1. Copy `.httpyac.example.json` to `.httpyac.json` (same folder). This file is NOT committed.
2. Replace every `CHANGE_ME` with your real local passwords.
   `adminPassword` must be the same password the API seeds for `adminEmail` (see `AdminSeeder`).
3. Start the API (`http://localhost:5001`), then run the `setup/` files in order.

Never write a password or a token into a `.http` file. Tokens are saved by the login scripts.

## Folders
| Folder | What is inside |
|---|---|
| `setup/` | Run once, in number order, after every database drop. Logins, staff, seed data. |
| `Admin/` | The staff API (`/api/admin/*`). One folder per feature. |
| `app/` | The student mobile app API (`/api/app/*`). No `X-Building-Id` header. |
| `tests/` | Scenarios that check a rule. The expected result is written above each request. |

Rule: the folder name follows the URL. `/api/admin/guest` -> `Admin/guests/`.
Rule: file names are lower-case with dashes, one feature per folder, `###` between requests.

## Order on an empty database
| Step | File | Saves |
|---|---|---|
| 1 | `setup/01-login-admin.http` | `adminToken` |
| 2 | `setup/02-staff.http` | `managerToken`, `managerId`, `receptionistToken`, `receptionistId` |
| 3 | `setup/03-seed-minimal.http` | settings, 2 rooms, students Anna + Bob, 2 reservations |
| 4 | `setup/04-login-students.http` | `annaToken`, `bobToken` |
| 5 | `setup/05-seed-20-students.http` (optional) | 20 students |
| 6 | `setup/06-seed-managers-receptionists.http` (optional) | `mgr1Token` ... `mgr5Token`, `mgr1Id` ... `mgr5Id`, `rec1Token` |
| 7 | `setup/07-seed-rooms-building1.http` (optional) | 8 rooms in building 1 |

After that, any file in `Admin/`, `app/` or `tests/` works. Tokens expire: if you get 401, run the login file again
(`Admin/auth/login-admin.http`, `Admin/auth/login-manager.http`, `app/auth/student-login.http`).

## Variables
| Name | Where it comes from |
|---|---|
| `baseUrl`, `buildingId` | `.httpyac.json` |
| `adminEmail`, `adminPassword`, `managerPassword`, `receptionistPassword`, `studentPassword`, `studentNewPassword` | `.httpyac.json` |
| `*Token`, `*Id` | saved by scripts in `setup/` (see the table above). Use them as `{{$global.adminToken}}`: `exports.x` only works inside one file, `$global.x` works in all files |

## Who is who
- `adminEmail`: **Admin** (all buildings, the only role for `register-staff` and `admin/user/*`)
- Marek, `manager.a@dorm.local`: **Manager** (`managerToken`, only the buildings he was given)
- `manager1..5@dorm.local`: managers of buildings 1 to 5 (`mgr1Token` ...)
- Anna `s098001`, Bob `s098002`, Carla `s098003`: **students** (mobile app). They all use `studentPassword`.
