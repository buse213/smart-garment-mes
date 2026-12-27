# Smart Garment MES

A manufacturing execution system for a fictional garment factory.
It tracks production from cutting to packing.

**Status:** in development

## Tech stack
.NET 10, SQL Server, Angular (planned)

## Run the simulator
Start the API and the simulator in two terminals, from the `backend` folder:

```bash
dotnet run --project Mes.Api
dotnet run --project Mes.Simulator
```

## Roadmap
- [x] Project skeleton
- [x] Work orders and operations
- [x] QR bundle tracking
- [x] Factory simulator
- [ ] Live line dashboard