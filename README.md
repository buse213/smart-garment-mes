# Smart Garment MES

A manufacturing execution system for a fictional garment factory.
It tracks production from cutting to packing and works together with an ERP.

![Live line dashboard](docs/dashboard.png)

## Features
- Work orders with five production steps
- Bundle tracking with QR codes; scans at the wrong station are rejected
- Quality control with defect types and a live defect rate
- Machine downtime tracking with stop reasons
- Phone alerts when a station stays stopped for too long
- OEE (availability × performance × quality) at the slowest station
- Live dashboard with bottleneck detection
- Two-way ERP integration that survives ERP downtime
- Factory simulator that generates production data

## How it fits together

```mermaid
flowchart LR
    ERP[Tekstil ERP<br/>Laravel] -- open production orders --> API[MES API<br/>.NET]
    API -- finished quantity --> ERP
    SIM[Factory simulator<br/>.NET] -- scans, defects, stops --> API
    API <--> DB[(SQL Server)]
    API -- live status --> UI[Dashboard<br/>Angular]
    API -- downtime alerts --> PHONE[Phone<br/>ntfy]
```

## ERP integration
Production orders are opened in [Tekstil ERP](https://github.com/buse213/tekstil-erp). A background worker checks for them every 10 seconds, and reports the finished quantity back. The ERP then adds the products to stock and posts the accounting entry.

An order from the ERP, in production:

![ERP order in the MES](docs/erp-order-in-mes.png)

The same order, completed in the ERP with its stock document:

![Completed orders in the ERP](docs/erp-orders-completed.png)

- If the ERP is down, production goes on. The report is sent when the ERP is back.
- A repeated report does not increase the stock twice.
- Without an ERP token, the MES works on its own.

## Downtime alerts
When a station stays stopped for more than 5 minutes, the maintenance team gets a phone notification with the station and the reason. Each stop is sent only once, and a failed notification is retried while the station is still stopped.

In development the limit is 3 seconds, because the simulator runs much faster than a real factory.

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

### Connect the ERP (optional)
Set `MES_API_TOKEN` in the ERP's `.env` file and start the ERP on port 8001. Then save the same token for the API, from the `backend` folder:

```bash
dotnet user-secrets set "Erp:Token" "YOUR_TOKEN" --project Mes.Api
```

The simulator produces open ERP orders first. If there are none, it creates its own order.

### Get phone alerts (optional)
Install the [ntfy](https://ntfy.sh) app and subscribe to a topic name that is hard to guess. Then save the same name, from the `backend` folder:

```bash
dotnet user-secrets set "Alerts:Topic" "YOUR_TOPIC" --project Mes.Api
```

Anyone who knows the topic name can read the alerts, so keep it private.

## Project structure

```text
backend/
├── Mes.Api/             HTTP endpoints, the ERP worker and the alert worker
├── Mes.Core/            Entities and the OEE calculation
├── Mes.Infrastructure/  Database context and migrations
└── Mes.Simulator/       Simulated factory
frontend/                Angular dashboard
```

## Known limits
- There is no login, so it is meant for local use only
- Production data comes from a simulator, not from real machines
- Defective pieces are assumed to be repaired, so they count as finished