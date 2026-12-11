# BookNest
## Run on Windows with Visual Studio

1. Extract the entire ZIP to a writable folder such as `C:\Projects\BookNest`.
2. Install the .NET 11 SDK and use a Visual Studio version that supports it. The solution targets `net11.0`. To check your machine, open PowerShell and run `dotnet --list-sdks`. For an RC SDK, use Visual Studio Insiders or enable preview SDKs in Visual Studio where applicable. Install the **ASP.NET and web development** workload.
3. Install **SQL Server Express LocalDB** from Visual Studio Installer → **Individual components**. To check it, run `sqllocaldb info`. If the standard instance is missing, run `sqllocaldb create MSSQLLocalDB` and then `sqllocaldb start MSSQLLocalDB`. SSMS is optional.
4. From PowerShell run `dotnet dev-certs https --trust` and accept the Windows prompt.
5. Open **BookNest.sln**. Wait for NuGet restore, then choose **Build → Build Solution**.
6. Select **BookNest (API + MVC)** in the toolbar and press **F5**. If the profile does not appear, right-click the solution → **Configure Startup Projects** → **Multiple startup projects**. Set `BookNest.API` and `BookNest.MVC` to **Start** and the other projects to **None**. The first API start applies migrations and seeds the development database. Wait for the API to start before signing in.
7. Open **https://localhost:7240** for the website or **https://localhost:7140/swagger** for the API.

### Demo sign-ins

| Role | Username | Password |
| --- | --- | --- |
| Admin | `admin` | `BookNest!2026` |
| Teacher | `teacher01` through `teacher05` | `BookNest!2026` |
| Student | `student01` through `student10` | `BookNest!2026` |

Development seeding runs on an empty database. The demo password must never be used in production. The seeded data deliberately has no real phone numbers. The first four student profiles include representative punctual, rewarded, and late-return history.

### Show the project to an SME

1. Sign in as a student and request an available book. You can use a second browser profile for the admin session.
2. Sign in as admin and approve the request under **Borrow requests**. Check the student's active borrowings and the book's inventory.
3. As the student, open **My borrowings**, click **Request return**, then confirm it as admin in **Return requests**.
4. Use `student02` for an eligible punctual return. This account starts with five prior punctual returns. An early or on-time return credits ₹100. The existing overdue loan for this account appears in **Defaulter reports** with an estimated fine. To see an assessed fine, request and confirm that overdue return.
5. Repeat the borrow and return workflow as `teacher01` and inspect **Teachers**. The counters are stored in the Teachers table. A pending teacher return is also seeded.
6. Open **Recommendations** as a student or teacher. With no Groq settings, the source reads **Catalogue matching**. See below to use Groq.
7. Open **Notification logs**. Events await the publisher until RabbitMQ is configured.

### Using a different SQL Server instance

With LocalDB the API creates `BookNestDB` automatically. If you use SQL Server Express or another instance, set only the connection string to the instance you use. Run commands below from the extracted solution directory.

```powershell
dotnet user-secrets set "ConnectionStrings:BookNest" "Server=localhost\SQLEXPRESS;Database=BookNestDB;Trusted_Connection=True;TrustServerCertificate=True" --project BookNest.API
```

For SQL authentication store the connection string in User Secrets. In production use a valid SQL TLS certificate and avoid `TrustServerCertificate=True`. The initializer needs migration permissions. The regular API and worker accounts can use narrower permissions. If you want a different demo database, give it a new name in the connection string. An existing database from an unrelated project should use another name.

### Groq setup (optional)

Create a Groq API key in its console and pick a supported chat model with JSON mode from your account. Restart the API after setting both values.

```powershell
dotnet user-secrets set "Groq:ApiKey" "<YOUR_GROQ_KEY>" --project BookNest.API
dotnet user-secrets set "Groq:Model" "<SUPPORTED_MODEL_ID>" --project BookNest.API
```

The API ranks available catalogue entries using the member's department and borrowing history. It sends no login credentials, account identifiers, emails or phone numbers. The API rechecks model-selected IDs against current inventory. Provider errors trigger catalogue matching.

### RabbitMQ and simulated SMS (optional)

Install Docker Desktop or use an existing RabbitMQ broker. With Docker Desktop running, copy `.env.example` to `.env`, choose a local password, and run `docker compose up -d rabbitmq`. The management UI is at `http://localhost:15672`. URL-encode special characters in the broker URI. Use the same URI in the API and worker, and configure the worker connection string too if you changed the API database.

```powershell
dotnet user-secrets set "RabbitMq:Enabled" "true" --project BookNest.API
dotnet user-secrets set "RabbitMq:Uri" "amqp://booknest:YOUR_PASSWORD@localhost:5672/" --project BookNest.API
dotnet user-secrets set "RabbitMq:Uri" "amqp://booknest:YOUR_PASSWORD@localhost:5672/" --project BookNest.NotificationWorker
```

Restart using **BookNest with notifications**. In Development, the worker simulates SMS by default. Approve a borrow or confirm a return, then refresh **Notification logs**. Previously queued outbox records will also be published. The durable dead-letter queue is `booknest.notifications.dead`. Inspect it in RabbitMQ management after permanent failures.

### Real Twilio SMS (optional)

Create a Twilio account, configure an SMS-capable sender, add an eligible E.164 recipient in BookNest and check your account's destination and trial restrictions with Twilio. Use only a recipient who agrees to receive the test.

```powershell
dotnet user-secrets set "Twilio:Simulate" "false" --project BookNest.NotificationWorker
dotnet user-secrets set "Twilio:AccountSid" "<ACCOUNT_SID>" --project BookNest.NotificationWorker
dotnet user-secrets set "Twilio:AuthToken" "<AUTH_TOKEN>" --project BookNest.NotificationWorker
dotnet user-secrets set "Twilio:From" "<E164_SENDER>" --project BookNest.NotificationWorker
```

You may configure `Twilio:MessagingServiceSid` instead of `Twilio:From`. Restart the worker. **Accepted by Twilio** records acceptance and the provider SID. Use Twilio's logs to verify handset delivery. If a worker loses its SQL connection after Twilio accepts a request but before the acceptance is saved, a retry can send another SMS.

### Email and fine payments (optional)

For local development, store SMTP and Razorpay credentials in API User Secrets, not in `appsettings*.json`, `.env` files, or source code:

```powershell
dotnet user-secrets set "Email:From" "<SENDER_EMAIL>" --project BookNest.API
dotnet user-secrets set "Email:Password" "<SMTP_PASSWORD>" --project BookNest.API
dotnet user-secrets set "Razorpay:KeyId" "<RAZORPAY_KEY_ID>" --project BookNest.API
dotnet user-secrets set "Razorpay:KeySecret" "<RAZORPAY_KEY_SECRET>" --project BookNest.API
```

Email host and port default to `smtp.gmail.com` and `587`. Email is skipped when SMTP credentials are absent; payment checkout remains unavailable until Razorpay credentials are configured. Use test-mode Razorpay credentials for local testing.

### Swagger and tests

In Swagger, expand `POST /api/auth/login` → **Try it out** and send `{"username":"admin","password":"BookNest!2026"}`. Copy the response's `token` into the **Authorize** dialog. Enter the token alone. Try `GET /api/admin/dashboard` and then repeat with a student token to see authorization enforcement.

```powershell
dotnet build
dotnet test
```

Set `BOOKNEST_TEST_SQL` to the connection string for a seeded **test** database before running the SQL tests. With the variable unset those checks are skipped. See [validation results](Documentation/Validation.md) for the checks performed on this ZIP.

### How it fits together

| Project | Responsibility |
| --- | --- |
| BookNest.MVC | Razor layout, HTML/CSS, ES modules, cookie session and authorized same-origin API endpoints |
| BookNest.API | Identity, JWT, SQL Server persistence, borrowing policy, reporting, Groq, and the outbox publisher |
| BookNest.Contracts | Typed request, response and event records |
| BookNest.NotificationWorker | RabbitMQ consumer, notification audit, simulation and Twilio integration |
| BookNest.Tests | Fine rules and opt-in SQL Server checks |
| Database | Migration-generated schema plus the return UDF and defaulter procedure |
| Documentation | API usage, deployment guidance and editable diagrams |

Borrow and return changes use a SQL Server transaction and EF Core concurrency tokens. The SQL function and C# calculate the same fine and credit before return updates commit. Default student policy is four active books and 14 days. Teacher policy is eight active books and 30 days. Update the API's `Library` configuration for your college. Days are compared as calendar dates in Asia/Kolkata by default.

### Common startup problems

| Symptom | Check |
| --- | --- |
| SDK or `NETSDK1045` error | Confirm .NET 11 appears in `dotnet --list-sdks` and use a Visual Studio build that supports the installed SDK. |
| API window closes or reports a SQL connection failure | Check the SQL Server service or run `sqllocaldb start MSSQLLocalDB`. Check `ConnectionStrings:BookNest`. |
| Login says API unreachable | Confirm Swagger opens on port 7140, trust the HTTPS certificate and verify the MVC `Api:BaseUrl`. |
| Port is already in use | Adjust the relevant launch profile. If you change the API port, change MVC's API URL too. |
| All events show awaiting publisher | Enable RabbitMQ in the API, start the broker, and confirm the broker URI. |
| Events show queued | Start the worker and confirm it uses the same broker and SQL database. |
| Recommendation source is catalogue matching | Set both Groq values and check the API logs for provider errors. |

See [deployment](Documentation/Deployment.md) for hosting and [API usage](Documentation/API-Documentation.md) for route examples.
