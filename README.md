# BankCore — Digital Banking & Payment System
Educational starter. INR-denominated simulated funds only. No real payments, deposits or banking connections.
## Structure
- Domain: Account, Customer, Journal, LedgerEntry, money invariants
- Application: CQRS records, DTOs, MediatR handlers, persistence/service boundary
- Infrastructure: SQL Server EF Core model, transactional banking service, password hashing and JWT
- API: Minimal API endpoints, JWT authorization and error handling
- Tests: xUnit balance and journal invariant tests
## Setup (Windows PowerShell)
Install .NET 10 SDK and SQL Server Developer/Express or LocalDB. Open a terminal in this directory.
```powershell
dotnet restore BankCore.slnx
dotnet build BankCore.slnx
dotnet test BankCore.slnx
$env:ConnectionStrings__BankCore = 'Server=(localdb)\MSSQLLocalDB;Database=BankCoreDemo;Trusted_Connection=True;TrustServerCertificate=True'
$env:Jwt__Key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run --project src/BankCore.API -- --init-db
dotnet run --project src/BankCore.API --urls http://localhost:5080
```
The init flag uses EF EnsureCreated for a fresh demo database. Do not combine EnsureCreated with migrations on the same database. For migrations instead, use a fresh database and install matching dotnet-ef 10.x, then run:
```
dotnet ef migrations add InitialCreate --project src/BankCore.Infrastructure --startup-project src/BankCore.API
dotnet ef database update --project src/BankCore.Infrastructure --startup-project src/BankCore.API
```
Use the same environment variables for the CLI. For production-like deployment use HTTPS and managed secrets; HTTP is localhost demo only.
## API workflow
1. POST /api/auth/register with {"name":"Alice","email":"alice@example.com","password":"DemoPassword123!"}
2. POST /api/auth/login with email/password. Copy accessToken.
3. Set Authorization: Bearer TOKEN for each remaining request.
4. POST /api/accounts twice (no request body); save both account IDs.
5. POST /api/accounts/{firstId}/topups with {"amount":5000} and header Idempotency-Key: topup-001.
6. POST /api/transfers with {"sender":"FIRST_GUID","receiver":"SECOND_GUID","amount":1000} and Idempotency-Key: transfer-001.
7. GET /api/accounts; expected balances 4000 and 1000.
8. Repeat step 6 with same key/body: same receipt and unchanged balances. Change amount with same key: rejected.
9. GET /api/accounts/{id}/transactions (latest 100), GET /api/customers/me.
## Ledger and reliability
A journal contains two equal debit/credit entries. In this demo, a null account on the debit entry denotes the simulated funding clearing account; debit denotes source/outflow and credit destination/inflow (operational wallet convention, not a complete bank general ledger). Account balances and journal entries are saved in one database transaction. SQL Server rowversion prevents lost updates. A unique customer/key index prevents duplicate commits; concurrent conflicts return HTTP 409 and should be retried with the same key. Keys are scoped to the authenticated customer. No client-supplied customer IDs are trusted.
## Manual integration checks
Attempt insufficient funds, a self-transfer, a transfer from another customer's account, a negative amount, and 20 concurrent identical requests. Verify no double debit, no negative balances, and equal journal debit/credit totals. Retry any 409 using the same key. These are manual checks, not included automated integration tests.
## Limitations
Starter only: no real payment gateway, MFA, email verification, rate limiting, refresh tokens, KYC, regulated banking functionality, full chart of accounts, or production audit/monitoring. Top-up is intentionally unrestricted simulated money per request up to 1,000,000. Never use actual banking data. The included xUnit tests cover domain rules; SQL integration and concurrency tests are next steps. Build/test execution was not available in the authoring environment because .NET SDK was absent.

# CI/CD
GitHub Actions restores, builds and tests on main pushes and pull requests. Successful main builds publish a deployable API artifact. CI also builds a Docker image and smoke-tests the public root endpoint. That smoke test does not exercise SQL Server.

## Render deployment
Create a Git-backed Docker web service from this repository, branch main, root directory repository root, Dockerfile ./Dockerfile. Configure the health check path / (process liveness only), and disable automatic deploys so CI controls deployment.
- Render environment: ASPNETCORE_ENVIRONMENT=Production; ASPNETCORE_HTTP_PORTS=8080.
- Render secret: Jwt__Key (a random key at least 32 bytes in UTF-8).
- Render secret: ConnectionStrings__BankCore (reachable SQL Server connection string; use encrypted transport and certificate validation). Render PostgreSQL is not compatible with the existing SQL Server provider.
- Optional Jwt__Issuer=BankCore and Jwt__Audience=BankCore.Client.
- Initialize a new demo database once using the existing --init-db command from a trusted machine with the same SQL connection and JWT configuration. Do not run this on every deploy; do not mix EnsureCreated and migrations.
- In GitHub Settings > Secrets and variables > Actions add RENDER_DEPLOY_HOOK using the private URL from Render service settings. Without it CI warns and skips deployment. With it only successful main builds request deployment of the tested commit.
- Check the Render Events page for successful deployment and then test database-backed API endpoints. A successful hook response or root health check does not prove database connectivity or deployment completion.
- Educational simulated-money API only; never store actual banking data or commit secret values.

Local Docker test:
```powershell
docker build -t bankcore-api .
docker run --rm -p 8080:8080 -e Jwt__Key -e ConnectionStrings__BankCore bankcore-api
```
Set both environment variables before running the container; localhost inside Docker is the container, not the host SQL Server.

