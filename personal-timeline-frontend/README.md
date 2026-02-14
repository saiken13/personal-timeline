Personal Timeline — Final Project

Full-Stack App (React + TypeScript + .NET 8 + EF Core + SQLite + Google OAuth + API Integrations)
This project is a full-stack personal timeline application that combines:
  1.User authentication (Google OAuth)
  2.Manual timeline entries
  3.Automatic timeline entries from external APIs: Spotify, Steam, Strava, GitHub
  4.Full CRUD operations
  5.React TypeScript frontend with protected routes
  6..NET 8 minimal-API backend with EF Core + SQLite

This README contains EVERYTHING required to clone + run the app on a machine with nothing installed except Git.
0. Quick Start (Clone → Install → Run)
Step 1 — Install Required Software
Your machine must have the following installed:
1. .NET 8 SDK
Download & install:
--> https://dotnet.microsoft.com/en-us/download/dotnet/8.0
Verify install:
dotnet --version
2. Node.js (LTS)
Required for React.
Download:
--> https://nodejs.org
Verify install:
node -v
npm -v
3. dotnet-ef (Optional but Recommended)
Used for EF Core migrations:
dotnet tool install --global dotnet-ef
Verify:
dotnet ef
4. SQLite
SQLite itself requires no server installation.
The EF Core provider automatically creates the database file (e.g., personal_timeline.db).
(Optional GUI viewer):
--> https://sqlitebrowser.org/
1. Run the Backend (.NET 8 + EF Core)
Navigate to the backend folder (example: /PersonalTimelineApi/):
Step 1 — Restore packages
dotnet restore
Step 2 — Build
dotnet build
Step 3 — Apply migrations (Optional)
The app automatically runs migrations on startup, but you can also apply manually:
dotnet ef database update
Step 4 — Configure Environment Variables
Create a file:
appsettings.Development.json
Paste:
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=personal_timeline.db"
  },
  "OAuth": {
    "Google": {
      "ClientId": "YOUR_GOOGLE_CLIENT_ID",
      "ClientSecret": "YOUR_GOOGLE_CLIENT_SECRET"
    },
    "Spotify": {
      "ClientId": "YOUR_SPOTIFY_CLIENT_ID",
      "ClientSecret": "YOUR_SPOTIFY_CLIENT_SECRET"
    },
    "GitHub": {
      "ClientId": "YOUR_GITHUB_CLIENT_ID",
      "ClientSecret": "YOUR_GITHUB_CLIENT_SECRET"
    },
    "Strava": {
      "ClientId": "YOUR_STRAVA_CLIENT_ID",
      "ClientSecret": "YOUR_STRAVA_CLIENT_SECRET"
    }
  },
  "Steam": {
    "ApiKey": "YOUR_STEAM_API_KEY",
    "SteamId": "YOUR_STEAM_ID64"
  },
  "Frontend": {
    "BaseUrl": "http://localhost:5173"
  }
}
Step 5 — Run Backend
dotnet run
Backend will start on:
http://localhost:5104
Step 6 — Open Swagger
Visit:
http://localhost:5104/swagger
You should now see all API documentation.
🌐 2. Run the Frontend (React + TypeScript + Vite)
Navigate to the frontend folder (example: /personal-timeline-frontend/):
✔️ Step 1 — Install packages
npm install
✔️ Step 2 — Create a .env file
Create:
.env
Paste:
VITE_API_BASE_URL=http://localhost:5104
✔️ Step 3 — Start frontend
npm run dev
Frontend will start on:
http://localhost:5173
🧱 3. Technologies Used
✔️ Backend
.NET 8
ASP.NET Core Minimal API
Entity Framework Core
EF Core SQLite Provider
EF Core Tools
IHttpClientFactory (Spotify, GitHub, Strava, Steam)
Swagger / OpenAPI
✔️ Frontend
React 18
TypeScript
Vite
React Router
Context API
Custom Hooks
Fetch API & Axios
🗄️ 4. Database Schema (Entities Required by Assignment)
User
OAuth provider info
Profile metadata
Navigation → TimelineEntries
Navigation → ApiConnections
TimelineEntry
Title, Description, EventDate
EntryType (Activity, Milestone, Achievement, Memory)
Category
Rich Content: images, links, metadata
Source API
CreatedAt / UpdatedAt timestamps
ApiConnection
Provider (spotify / github / strava / steam / google)
OAuth Access Tokens
Refresh Tokens
LastSyncAt
User linkage
🔑 5. Authentication (Google OAuth)
Flow:
User clicks “Continue with Google”
Browser goes to /auth/google/start
After login, backend:
Validates Google token
Creates/updates user DB row
Sets secure cookie pt_user_id
Frontend requests /auth/me
User is authenticated
Protected Routes
Frontend pages requiring auth:
/
/profile
/timeline
/connections
Accessible only if cookie session exists.
🔄 6. API Integrations
✔️ Spotify
OAuth user login
Syncs recently played track
Creates timeline entry:
Title: "Spotify: <Track>"
Category: Music
Metadata: Artist + More
✔️ Steam
Uses Steam Web API
Pulls most-recent OR most-played game
Creates entry with hours played
✔️ Strava
OAuth login
Fetches latest activity
Creates Fitness entry
✔️ GitHub
OAuth login
Uses API to fetch last activity / commit
Creates coding entry
All these timeline entries appear in the React UI automatically.
🎨 7. Frontend Pages & Features
1. Login Page
Google OAuth login
Redirects to dashboard
2. Dashboard
Total entries
From APIs
Manual entries
Recent entries list
3. Timeline Page
Add manual entry
Upload images
Edit inline
Delete
Rich content support
Search
Filter by:
Type
Source
Text
4. Connections Page
Shows all APIs
Connect / disconnect
Sync Now button
Auto-update of connection status
5. Profile Page
Avatar
Name
Bio
Phone
Update & Save
🔍 8. How to Demo (Video Guide for Professor)
Your 5-minute demo should include:
--> 1 — Login
Go to /login
Click Google login
--> 2 — Dashboard
Show total entries
Show recent entries
--> 3 — Manual Entry
Add entry
Show entry appears
--> 4 — Edit + Delete Entry
Change title or category
Delete entry
--> 5 — Connections
Show GitHub/Spotify/Steam/Strava cards
Sync one provider
Show new timeline entry
--> 6 — Profile
Update display name
Change avatar URL
--> 7 — Logout
📚 9. Why This Meets All Assignment Requirements
--> Entity Framework Core
Full schema
Relationships
Navigation properties
Migrations included
--> OAuth Authentication
Google login
Cookies
Protected routes
-->Third-Party API Integrations
Spotify
Steam
Strava
GitHub
(2 required; 4 implemented)
--> Full CRUD
Implemented for TimelineEntries.
--> React + TypeScript
Strong typing
Context
Hooks
Protected routing
--> Search + Filter
Timeline filters implemented.
--> Rich Content
Image uploads, metadata JSON, links.
--> Good Code Organization
/context
/components
/services
/types
--> README with setup instructions
🛠️ 10. Troubleshooting
❌ Backend won’t start
Run:
dotnet restore
dotnet build
dotnet run
❌ Frontend blank page
Check .env has correct backend URL.
❌ OAuth not working
Make sure redirect URLs match:
http://localhost:5104/auth/google/callback
http://localhost:5173/oauth/callback
