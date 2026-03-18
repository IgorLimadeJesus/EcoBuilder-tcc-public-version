# EcoBuilder API

> Projeto desenvolvido como parte de um **Trabalho de Conclusão de Curso (TCC)**.

EcoBuilder é um **SaaS (Software as a Service)** de **calculadora de emissão de carbono** voltado para empresas. A plataforma permite que organizações meçam, monitorem e gerenciem sua pegada de carbono de forma simples e centralizada.

Esta API é o **backend completo da plataforma**, sendo responsável por toda a lógica de negócio, incluindo autenticação de usuários, controle de sessões, gerenciamento de assinaturas via Stripe e futuramente os cálculos de emissão de carbono.

> ⚠️ **Em desenvolvimento** — o projeto está em fase ativa de desenvolvimento como parte de um TCC. Novos módulos e funcionalidades serão adicionados ao longo do tempo.
>
> 🏗️ **Refatoração planejada** — a arquitetura atual passará por melhorias para seguir boas práticas de desenvolvimento, como separação de responsabilidades, padronização de respostas da API, validação de dados com FluentValidation, tratamento global de erros e possível adoção de padrões como Clean Architecture ou Result Pattern.

### Stack
- **Runtime:** .NET 8 (ASP.NET Core)
- **Banco de dados:** PostgreSQL + Entity Framework Core
- **Pagamentos:** Stripe (Checkout, Customer Portal e Webhooks)
- **Autenticação:** JWT + sessões via cookie HttpOnly
- **Infraestrutura:** Docker + Nginx (proxy reverso) + VPS

### URLs
- **Local:** `http://localhost:8080`
- **Produção:** `https://api.ecobuilder.shop`

---

## 🚀 Deploy

### Pré-requisitos
- Docker e Docker Compose instalados na VPS
- Nginx configurado como proxy reverso
- Arquivo `appsettings.json` configurado na VPS (não está no repositório)

### Subir a aplicação
```bash
docker compose up -d --build
```

### Ver logs
```bash
docker compose logs -f
```

### Parar
```bash
docker compose down
```

---

## ⚙️ Nginx

### Instalar
```bash
sudo apt update && sudo apt install nginx -y
sudo systemctl enable nginx && sudo systemctl start nginx
```

### Configurar
```bash
sudo nano /etc/nginx/sites-available/ecobuilder-api
```

Cole o conteúdo do arquivo `nginx-config.conf` da raiz do projeto. Troque o domínio se necessário.

```bash
sudo ln -s /etc/nginx/sites-available/ecobuilder-api /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx
```

### HTTPS (Let's Encrypt)
```bash
sudo apt install certbot python3-certbot-nginx -y
sudo certbot --nginx -d api.ecobuilder.shop
```

### Comandos úteis
```bash
sudo systemctl status nginx
sudo systemctl reload nginx
sudo tail -f /var/log/nginx/error.log
```

---

## 📚 Endpoints

### 🔐 Auth — `/api/auth`

#### `POST /api/auth/register`
Cria uma nova conta.

**Body:**
```json
{
  "name": "João Silva",
  "email": "joao@email.com",
  "password_hash": "suaSenha123",
  "empresa": "Minha Empresa Ltda"
}
```

| Status | Descrição |
|--------|-----------|
| `200` | Usuário registrado com sucesso |
| `400` | Email já está em uso |
| `500` | Erro interno |

---

#### `POST /api/auth/login`
Autentica o usuário. Define o cookie `ecobuilder_token` (HttpOnly).

**Body:**
```json
{
  "email": "joao@email.com",
  "password": "suaSenha123"
}
```

**Resposta `200`:**
```json
{
  "message": "Login realizado com sucesso",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Status | Descrição |
|--------|-----------|
| `200` | Login OK — cookie definido |
| `401` | Credenciais inválidas |

> Use `credentials: 'include'` em todas as requisições subsequentes.

---

#### `POST /api/auth/logout`
Encerra a sessão. Remove o cookie e invalida o token no banco.

| Status | Descrição |
|--------|-----------|
| `200` | Logout realizado com sucesso |
| `400` | Token não encontrado |

---

#### `GET /api/auth/check`
Verifica se a sessão é válida.

**Resposta `200`:**
```json
{ "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6" }
```

| Status | Descrição |
|--------|-----------|
| `200` | Sessão válida |
| `401` | Não autenticado ou sessão expirada |

---

#### `GET /api/auth/id/{userId}`
Retorna os dados de um usuário pelo ID.

**Resposta `200`:**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "João Silva",
  "email": "joao@email.com",
  "isSubscriber": false,
  "empresa": "Minha Empresa Ltda"
}
```

| Status | Descrição |
|--------|-----------|
| `200` | Dados do usuário |
| `404` | Usuário não encontrado |

---

### 💳 Billing — `/api/billing`

#### `POST /api/billing/create-checkout-session`
Gera link de pagamento da Stripe.

**Body:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "successUrl": "https://ecobuilder.shop/sucesso",
  "cancelUrl": "https://ecobuilder.shop/cancelado"
}
```

**Resposta `200`:**
```json
{ "url": "https://checkout.stripe.com/pay/cs_test_..." }
```

---

#### `POST /api/billing/portal`
Gera link do Customer Portal da Stripe para o usuário gerenciar a assinatura.

**Body:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "returnUrl": "https://ecobuilder.shop/conta"
}
```

**Resposta `200`:**
```json
{ "url": "https://billing.stripe.com/session/..." }
```

---

#### `GET /api/billing/status/{userId}`
Retorna o status da assinatura.

**Resposta `200`:**
```json
{
  "status": "active",
  "planType": "premium",
  "expiresAt": "2026-04-13T00:00:00Z",
  "isActive": true
}
```

| `status` | Significado |
|----------|-------------|
| `inactive` | Nunca assinou ou pagamento incompleto |
| `active` | Assinatura ativa |
| `past_due` | Pagamento atrasado |
| `cancelled` | Assinatura cancelada |

---

#### `POST /api/billing/webhook`
Endpoint exclusivo da Stripe. **Não chamar manualmente.**

Configure no Dashboard → **Developers → Webhooks → Add endpoint**
URL: `https://api.ecobuilder.shop/api/billing/webhook`

| Evento | Ação |
|--------|------|
| `invoice.payment_succeeded` | Ativa assinatura + `isSubscriber = true` |
| `invoice.payment_failed` | Marca `past_due` + `isSubscriber = false` |
| `customer.subscription.created` | Upsert da assinatura |
| `customer.subscription.updated` | Atualiza status e expiração |
| `customer.subscription.deleted` | Marca `cancelled` + `isSubscriber = false` |

---

### 📁 Projects — `/api/project`

#### `GET /api/project/projects`
Retorna todos os projetos cadastrados.

**Resposta `200`:**
```json
[
  {
    "id": 1,
    "name": "Obra Centro",
    "description": "Construção de edifício comercial",
    "construction_area": 1200.50,
    "location": "São Paulo, SP",
    "createdAt": "2026-03-18T00:00:00Z",
    "updatedAt": "2026-03-18T00:00:00Z",
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  }
]
```

| Status | Descrição |
|--------|-----------|
| `200` | Lista de projetos |

---

#### `GET /api/project/projects/{id}`
Retorna um projeto pelo ID.

| Status | Descrição |
|--------|-----------|
| `200` | Dados do projeto |
| `404` | Projeto não encontrado |

---

#### `GET /api/project/projects/{userId}/users`
Retorna todos os projetos de um usuário específico.

| Status | Descrição |
|--------|-----------|
| `200` | Lista de projetos do usuário |

---

#### `POST /api/project/projects`
Cria um novo projeto.

**Body:**
```json
{
  "name": "Obra Centro",
  "description": "Construção de edifício comercial",
  "construction_area": 1200.50,
  "location": "São Paulo, SP",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Resposta `201`:** Retorna o projeto criado.

| Status | Descrição |
|--------|-----------|
| `201` | Projeto criado com sucesso |
| `400` | Body inválido |

---

#### `PATCH /api/project/projects/update/{id}`
Atualiza os dados de um projeto.

**Body:** (mesmos campos do `POST`)

| Status | Descrição |
|--------|-----------|
| `200` | Projeto atualizado |
| `400` | Body inválido |
| `404` | Projeto não encontrado |

---

#### `DELETE /api/project/projects/delete/{id}`
Remove um projeto pelo ID.

| Status | Descrição |
|--------|-----------|
| `204` | Projeto removido com sucesso |
| `404` | Projeto não encontrado |

---

### 🛠️ Health Check

#### `GET /listen`
Verifica se a API está online.

**Resposta:** `Api escutando`

---

## 🍪 Autenticação via Cookie

Após o login, o cookie `ecobuilder_token` é definido automaticamente. Em todas as requisições do frontend inclua `credentials: 'include'`:

```js
fetch(url, { credentials: 'include' })
```

No **Axios**, configure globalmente:
```js
axios.defaults.withCredentials = true
```

