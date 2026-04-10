# Cloud WMS Starter

This repository is a starter implementation for the warehouse management system described in `WMS software requirements.docx`.

## Current stack

- Backend: ASP.NET Core (`net10.0`) with a modular in-memory service layer ready to be swapped for EF Core and SQL Server or PostgreSQL.
- Frontend: React + TypeScript + Vite starter focused on warehouse-floor scanning and supervisor visibility.

## What is implemented

- Multi-location inventory model with warehouses, zones, and bins.
- FIFO pick suggestion service that always allocates oldest active stock in pickable bins first.
- Blind receiving flow with automatic LPN generation.
- Bin-to-bin transfer endpoint.
- Damaged and quarantined inventory handling.
- Immutable-style audit trail feed.
- Mobile-first UI shell with:
  - high-contrast controls
  - persistent scan input focus
  - offline scan queue shape in local storage
  - audible success and error feedback

## Solution layout

- `backend/CloudWms.Domain`: core entities and enums.
- `backend/CloudWms.Application`: WMS service contracts and FIFO business logic.
- `backend/CloudWms.Api`: minimal API endpoints for dashboard, inventory, receiving, transfers, status updates, and pick suggestions.
- `frontend`: React application starter for warehouse operators and supervisors.

## Recommended next steps

1. Replace the in-memory service with EF Core and a SQL database schema based on the FRD tables.
2. Add authentication and role separation for admins, receivers, pickers, and QA users.
3. Implement outbound shipping workflows and carrier label integrations.
4. Add a real background sync engine for offline events.
5. Wrap the React app for Zebra Android so DataWedge intents can feed scan data directly into the UI.

## Running locally

### Backend

```powershell
dotnet restore .\CloudWms.slnx
dotnet run --project .\backend\CloudWms.Api
```

### Frontend

```powershell
cd .\frontend
npm install
npm run dev
```

The frontend expects the API at `http://localhost:5000/api`.
