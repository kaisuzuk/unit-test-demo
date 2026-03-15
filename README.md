# UnitTestDemo

## Local Commands

### PostgreSQL start

```bash
pg_ctl -D .local/postgres/data -l .local/postgres/postgres.log -o "-p 5432 -k /Users/suzukikaito/Desktop/project/unit-test-demo/.local/postgres/run" start
```

### PostgreSQL stop

```bash
pg_ctl -D .local/postgres/data stop
```

### PostgreSQL status

```bash
pg_ctl -D .local/postgres/data status
```

### API start

```bash
dotnet run --no-launch-profile --project src/UnitTestDemo.Api -- --urls http://127.0.0.1:5160
```

### Frontend install

```bash
cd frontend
npm install
```

### Frontend start

```bash
cd frontend
npm run dev
```

### Frontend build

```bash
cd frontend
npm run build
```

### Build

```bash
dotnet build UnitTestDemo.sln
```

## First-time setup

The local PostgreSQL cluster has already been created under `.local/postgres/data`.
If you need to recreate it from scratch:

```bash
rm -rf .local/postgres/data
env LC_ALL=C LANG=C initdb -D .local/postgres/data -U postgres -A trust
pg_ctl -D .local/postgres/data -l .local/postgres/postgres.log -o "-p 5432 -k /Users/suzukikaito/Desktop/project/unit-test-demo/.local/postgres/run" start
psql -h localhost -p 5432 -U postgres -d postgres -c "CREATE DATABASE unit_test_demo;"
```

## Notes

- Connection string: `Host=localhost;Port=5432;Database=unit_test_demo;Username=postgres;Password=postgres`
- On application startup, the API runs the SQL initializer and seed logic automatically.
- Frontend dev server: `http://127.0.0.1:5173`
- Swagger UI: `http://127.0.0.1:5160/swagger`
