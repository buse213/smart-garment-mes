# Smart Garment MES

A manufacturing execution system for a fictional garment factory.
It tracks production from cutting to packing.

![Live line dashboard](docs/dashboard.png)

**Status:** in development

## Features
- Work orders with five production steps
- Bundle tracking with QR codes; scans at the wrong station are rejected
- Quality control with defect types and a live defect rate
- Machine downtime tracking with stop reasons
- OEE (availability × performance × quality) at the slowest station
- Live dashboard with bottleneck detection
- Factory simulator that generates production data

## Tech stack
.NET 10, Entity Framework Core, SQL Server, Angular 21

## Getting started
You need the .NET 10 SDK, SQL Server LocalDB, Node.js 22 and the `dotnet-ef` tool.

Create the database and start the API, from the `backend` folder:

```bash
dotnet ef database update --project Mes.Infrastructure --startup-project Mes.Api
dotnet run --project Mes.Api
```

Start the dashboard, from the `frontend` folder:

```bash
npx npm@11 install
npm start
```

Start the simulator, from the `backend` folder:

```bash
dotnet run --project Mes.Simulator
```

Then open http://localhost:4200.

## Roadmap
- [x] Project skeleton
- [x] Work orders and operations
- [x] QR bundle tracking
- [x] Factory simulator
- [x] Live line dashboard
- [x] Quality defects
- [x] Machine downtime and OEE
- [ ] ERP integration