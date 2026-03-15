# 📚 EcoBuilder API — Documentação de Endpoints

Base URL:
- **Local:** `http://localhost:8080`
- **Produção:** `https://api.ecobuilder.shop`

---

## 🔐 Autenticação — `/api/auth`

### 1. Registrar usuário
**`POST /api/auth/register`**

Cria uma nova conta de usuário.

**Body (JSON):**
```json
{
  "name": "João Silva",
  "email": "joao@email.com",
  "password_hash": "suaSenha123",
  "empresa": "Minha Empresa Ltda"
}
```

> `empresa` é opcional. Se não enviado, salva como string vazia.

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | `"Usuário registrado com sucesso"` |
| `400` | `"Email já está em uso"` |
| `500` | Erro interno com mensagem |

**Exemplo (fetch):**
```js
await fetch('https://api.ecobuilder.shop/api/auth/register', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    name: 'João',
    email: 'joao@email.com',
    password_hash: 'senha123',
    empresa: 'Minha Empresa'
  })
})
```

---

### 2. Login
**`POST /api/auth/login`**

Autentica o usuário. Retorna o `userId` e define o cookie `ecobuilder_token` (HttpOnly).

**Body (JSON):**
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

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | Login OK — cookie `ecobuilder_token` definido automaticamente |
| `401` | `"Credenciais inválidas"` |

**Exemplo (fetch):**
```js
await fetch('https://api.ecobuilder.shop/api/auth/login', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  credentials: 'include',
  body: JSON.stringify({ email: 'joao@email.com', password: 'senha123' })
})
```

> ⚠️ O token é salvo como cookie `HttpOnly`. Use `credentials: 'include'` em todas as requisições subsequentes.

---

### 3. Logout
**`POST /api/auth/logout`**

Encerra a sessão do usuário. Remove o cookie e invalida o token no banco.

O token é lido automaticamente do cookie `ecobuilder_token`. Caso não haja cookie, pode ser enviado via header:

```
Authorization: Bearer <token>
```

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | `"Logout realizado com sucesso"` |
| `400` | `"Token não encontrado"` |
| `500` | Erro interno |

**Exemplo (fetch):**
```js
await fetch('https://api.ecobuilder.shop/api/auth/logout', {
  method: 'POST',
  credentials: 'include'
})
```

---

### 4. Verificar sessão
**`GET /api/auth/check`**

Verifica se o cookie de sessão é válido. Usado pelo frontend para saber se o usuário está logado.

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | Sessão válida — retorna `{ userId }` |
| `401` | Não autenticado ou sessão expirada |

**Resposta `200`:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Exemplo (fetch):**
```js
const res = await fetch('https://api.ecobuilder.shop/api/auth/check', {
  credentials: 'include'
})
if (res.ok) {
  const { userId } = await res.json()
}
```

---

### 5. Buscar usuário por ID
**`GET /api/auth/id/{userId}`**

Retorna os dados de um usuário pelo ID.

**Parâmetro de rota:**
- `userId` — UUID do usuário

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

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | Dados do usuário |
| `404` | `"Usuário não encontrado"` |

**Exemplo (fetch):**
```js
await fetch('https://api.ecobuilder.shop/api/auth/id/3fa85f64-5717-4562-b3fc-2c963f66afa6', {
  credentials: 'include'
})
```

---

## 💳 Assinatura — `/api/billing`

### 6. Criar sessão de checkout
**`POST /api/billing/create-checkout-session`**

Gera um link de pagamento da Stripe para o usuário assinar o plano premium.

**Body (JSON):**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "successUrl": "https://ecobuilder.shop/sucesso",
  "cancelUrl": "https://ecobuilder.shop/cancelado"
}
```

**Resposta `200`:**
```json
{
  "url": "https://checkout.stripe.com/pay/cs_test_..."
}
```

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | URL do checkout da Stripe |
| `404` | `"Usuário não encontrado"` |

**Exemplo (fetch):**
```js
const res = await fetch('https://api.ecobuilder.shop/api/billing/create-checkout-session', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  credentials: 'include',
  body: JSON.stringify({
    userId: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    successUrl: 'https://ecobuilder.shop/sucesso',
    cancelUrl: 'https://ecobuilder.shop/cancelado'
  })
})
const { url } = await res.json()
window.location.href = url
```

---

### 7. Portal do cliente (gerenciar assinatura)
**`POST /api/billing/portal`**

Gera um link do Customer Portal da Stripe, onde o usuário pode alterar ou cancelar a própria assinatura.

**Body (JSON):**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "returnUrl": "https://ecobuilder.shop/conta"
}
```

**Resposta `200`:**
```json
{
  "url": "https://billing.stripe.com/session/..."
}
```

**Respostas:**
| Status | Descrição |
|--------|-----------|
| `200` | URL do portal da Stripe |
| `404` | `"Assinatura não encontrada"` |

**Exemplo (fetch):**
```js
const res = await fetch('https://api.ecobuilder.shop/api/billing/portal', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  credentials: 'include',
  body: JSON.stringify({
    userId: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    returnUrl: 'https://ecobuilder.shop/conta'
  })
})
const { url } = await res.json()
window.location.href = url
```

---

### 8. Status da assinatura
**`GET /api/billing/status/{userId}`**

Retorna o status atual da assinatura do usuário.

**Parâmetro de rota:**
- `userId` — UUID do usuário

**Resposta `200` (com assinatura):**
```json
{
  "status": "active",
  "planType": "premium",
  "expiresAt": "2026-04-13T00:00:00Z",
  "isActive": true
}
```

**Resposta `200` (sem assinatura):**
```json
{
  "status": "inactive",
  "isActive": false
}
```

| `status` | Significado |
|----------|-------------|
| `inactive` | Nunca assinou ou pagamento incompleto |
| `active` | Assinatura ativa |
| `past_due` | Pagamento atrasado |
| `cancelled` | Assinatura cancelada |

**Exemplo (fetch):**
```js
const res = await fetch('https://api.ecobuilder.shop/api/billing/status/3fa85f64-5717-4562-b3fc-2c963f66afa6', {
  credentials: 'include'
})
const data = await res.json()
console.log(data.isActive) // true ou false
```

---

### 9. Webhook da Stripe
**`POST /api/billing/webhook`**

Endpoint exclusivo para uso da Stripe. **Não chamar manualmente.**

Eventos escutados:

| Evento | O que faz |
|--------|-----------|
| `invoice.payment_succeeded` | Ativa a assinatura no banco + `isSubscriber = true` |
| `invoice.payment_failed` | Marca como `past_due` + `isSubscriber = false` |
| `customer.subscription.created` | Upsert da assinatura com status mapeado |
| `customer.subscription.updated` | Atualiza status/expiração da assinatura |
| `customer.subscription.deleted` | Marca como `cancelled` + `isSubscriber = false` |

> Configure no Dashboard da Stripe → **Developers → Webhooks → Add endpoint**
> URL: `https://api.ecobuilder.shop/api/billing/webhook`

---

## 🛠️ Health Check

### 10. Verificar se a API está online
**`GET /listen`**

**Resposta `200`:**
```
Api escutando
```

---

## 🍪 Autenticação via Cookie

Após o login, o cookie `ecobuilder_token` é definido automaticamente. Em todas as requisições do frontend, inclua `credentials: 'include'`:

```js
fetch(url, {
  credentials: 'include'
})
```

No **Axios**, configure globalmente:
```js
axios.defaults.withCredentials = true
```
