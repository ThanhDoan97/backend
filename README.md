# WebShop Backend

Backend API cho hệ thống webshop — .NET 8, Clean Architecture + CQRS (MediatR).

## Kiến trúc

```
Presentation ──► Infrastructure ──► Application ──► Domain
   (API)          (EF, JWT, Email,     (CQRS,          (Entities,
Worker ──────►     Redis, RabbitMQ,     Behaviours,     Events,
 (Hangfire jobs)   Hangfire, Export)    Interfaces)     Constants)
```

| Project | Vai trò |
|---|---|
| `Domain` | Entity, domain event, hằng số Roles/Permissions. Không phụ thuộc gì. |
| `Application` | Command/Query (MediatR), pipeline behaviours (validation, logging, transaction), interface cho hạ tầng. |
| `Infrastructure` | EF Core (SQL Server), Identity + JWT, Redis cache, MassTransit (RabbitMQ), Hangfire, MailKit, Export (Excel/PDF/CSV/Word). |
| `Presentation` | Web API: controllers, Swagger, Serilog, CORS, rate-limit, exception → `ApiResponse`. Chỉ **enqueue** job. |
| `Worker` | Tiến trình **chạy** job Hangfire (gửi email, export nặng) — tách khỏi API để job không ăn tài nguyên phục vụ request. |

## Chạy dev

```bash
# 1. Dựng hạ tầng: SQL Server, Redis, RabbitMQ, Elasticsearch, Kibana, Mailpit
docker compose up -d

# 2. Tạo database (lần đầu, hoặc sau khi thêm migration)
dotnet ef database update -p Infrastructure -s Presentation

# 3. Chạy API (migrate + seed role/admin tự động ở Development)
dotnet run --project Presentation

# 4. Chạy Worker (cửa sổ khác — nếu cần job email/export chạy thật)
dotnet run --project Worker
```

- Swagger: http://localhost:5037/swagger
- RabbitMQ UI: http://localhost:15672 (guest/guest)
- Kibana (log): http://localhost:5601
- Mailpit (mail dev): http://localhost:8025
- Hangfire dashboard: `/hangfire` (chỉ role Admin)
- Health check: `/health/live` (tiến trình sống), `/health/ready` (DB + Redis)

Tài khoản admin seed sẵn ở Development: `admin@webshop.local` / `Admin@123456`
(đổi qua `Seed:AdminEmail` và `Seed:AdminPassword` trong appsettings).

## Phân quyền: shop và admin

Hệ thống phục vụ hai phía qua **hai cửa đăng nhập riêng**:

| Endpoint | Dành cho | Ghi chú |
|---|---|---|
| `POST /api/auth/login` | Shop (khách hàng) | Ai đăng nhập cũng được |
| `POST /api/auth/google` | Shop | User tạo ra luôn là `Customer` |
| `POST /api/auth/admin/login` | Admin | Không thuộc `Admin`/`Manager` → **từ chối, không cấp token** |
| `GET /api/auth/me` | Cả hai | Trả `roles` + `permissions` để frontend dựng UI |

Ba role và quyền tương ứng khai ở [Permissions.cs](Domain/Constants/Permissions.cs):

| | Admin | Manager | Customer |
|---|:---:|:---:|:---:|
| `products.read` | ✓ | ✓ | ✓ |
| `products.create` / `update` | ✓ | ✓ | |
| `products.delete` | ✓ | | |
| `users.read` | ✓ | ✓ | |
| `users.manage` | ✓ | | |

Bảo vệ endpoint bằng `[HasPermission(Permissions.ProductsCreate)]` —
xem [ProductsController.cs](Presentation/Controllers/ProductsController.cs) làm mẫu.

### Google login

Điền `GoogleAuth:ClientId` (lấy từ Google Cloud Console → OAuth 2.0 Client ID)
vào appsettings. Frontend gửi `idToken` lên `POST /api/auth/google`; server verify
với Google rồi cấp JWT của hệ thống. Email đã đăng ký bằng mật khẩu trước đó sẽ
được **liên kết vào cùng một tài khoản**, không tạo tài khoản thứ hai.

## Thêm migration

```bash
dotnet ef migrations add TenMigration -p Infrastructure -s Presentation
```

## Secrets

`appsettings.json` để trống secret có chủ đích. Dev dùng `appsettings.Development.json`;
production dùng biến môi trường hoặc user-secrets — **không commit secret thật**.
