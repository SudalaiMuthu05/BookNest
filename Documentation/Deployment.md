# Deployment

Use a hosting target that can run a .NET 11 executable, connect to SQL Server and RabbitMQ, and keep the worker and API processes running. A Linux VM with a TLS reverse proxy and managed SQL Server and RabbitMQ is one deployment option.

1. Provision a new SQL Server database with network access from the API and worker. Establish trusted TLS. Provision RabbitMQ with a dedicated account, vhost, and TLS.
2. Publish each application. For a Linux x64 host without the .NET 11 runtime, use a self-contained publish.

   ```powershell
   dotnet publish BookNest.API -c Release -r linux-x64 --self-contained true -o publish/api
   dotnet publish BookNest.MVC -c Release -r linux-x64 --self-contained true -o publish/mvc
   dotnet publish BookNest.NotificationWorker -c Release -r linux-x64 --self-contained true -o publish/worker
   ```

3. Upload the three publish folders and create separate process services. Give them dedicated service identities. Terminate TLS for the web apps at your host and use HTTPS for the API URL. Set the process listening URLs and reverse-proxy forwarded headers for your hosting setup.
4. Provide production environment variables from the host's secret store.

   | Variable | Process | Purpose |
   | --- | --- | --- |
   | `ASPNETCORE_ENVIRONMENT=Production` | API, MVC | Production web settings |
   | `DOTNET_ENVIRONMENT=Production` | All | Production host settings |
   | `ConnectionStrings__BookNest` | API, worker | SQL Server connection string |
   | `Jwt__Key` | API | Persistent signing secret of at least 32 bytes |
   | `Setup__AdminUsername`, `Setup__AdminPassword` | API initializer | Initial librarian account |
   | `Api__BaseUrl` | MVC | Deployed HTTPS API URL with trailing slash |
   | `RabbitMq__Enabled=true` | API | Activates the outbox publisher |
   | `RabbitMq__Uri` | API, worker | Secure broker URI |
   | `Groq__ApiKey`, `Groq__Model` | API | Optional AI recommendations |
   | `Email__From`, `Email__Password` | API | Optional SMTP sender credentials |
   | `Email__Host`, `Email__Port` | API | Optional SMTP server; defaults to `smtp.gmail.com:587` |
   | `Razorpay__KeyId`, `Razorpay__KeySecret` | API | Optional fine-payment checkout credentials |
   | `Twilio__AccountSid`, `Twilio__AuthToken` | Worker | Provider credentials |
   | `Twilio__From` or `Twilio__MessagingServiceSid` | Worker | SMS sender |

5. With initializer credentials, run `./BookNest.API --init-db` from the API publish folder once. Clear the admin bootstrap password from the runtime environment after successful initialization.
6. Start the API and probe `/health/live` and `/health/ready`. Start MVC and the worker. Sign in via the website and test a full borrowing and return on your deployed database. Check broker queues, the SQL notification log and the Twilio console for acceptance and delivery.

The supplied MVC ticket store is in-process. Start with one MVC instance. For multiple replicas, install a shared server-side ticket store and share ASP.NET Core Data Protection keys. Persist those keys for a stable deployment. MVC sessions expire on process restart with the supplied ticket store. Run a single outbox publisher instance initially. SQL serializes notification handling per EventId, while RabbitMQ can redeliver messages.

No public URL or provider account is created by the source package.
