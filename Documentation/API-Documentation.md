# BookNest API

The local development base is `https://localhost:7140`. Explore all route schemas with `/swagger`. Other than login and health probes, routes require an `Authorization: Bearer <token>` header. MVC keeps this token on its server and forwards browser requests only to an allowlisted path.

| Workflow | Method and route | Role |
| --- | --- | --- |
| Sign in | POST /api/auth/login | Public |
| Catalogue | GET /api/books?q=sql&available=true&page=1 | Authenticated |
| Create borrowing request | POST /api/borrow/requests, body `{"bookId":1}` | Student or Teacher |
| Approve borrowing | POST /api/borrow/requests/{id}/approve | Admin |
| Reject borrowing | POST /api/borrow/requests/{id}/reject, body `{"reason":"Reason"}` | Admin |
| List personal loans | GET /api/borrow/active/me | Student or Teacher |
| Request return | POST /api/returns/requests, body `{"transactionId":1}` | Student or Teacher |
| Confirm physical return | POST /api/returns/requests/{id}/confirm | Admin |
| Recommendations | GET /api/recommendations/me | Student or Teacher |
| Defaulter report | GET /api/reports/defaulters?role=Student | Admin |

Borrow requests and loan IDs are distinct. Use the IDs from the applicable list endpoint. The defaulter report also accepts `department`, `userId`, `from` and `to`. Dates use ISO format, e.g. `2026-12-10`.

Successful creation returns HTTP 201. A reviewed request or a concurrent update can return 409. Unknown or inaccessible owned resources return 404. Missing authentication returns 401, and an inappropriate role returns 403. Validation and server failures use Problem Details responses.
