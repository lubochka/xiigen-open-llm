﻿# DNA Patterns Reference — All 9 Patterns

## Luba Why / Loophole Repair-First Rule

When Luba asks "why", "почему", challenges an answer, or says a failure came
from a loophole in plans, guides, skills, agent files, prompts, or governance
rules, this is an answer-first repair trigger, not a normal status question and
not permission to continue product work first.

Required order:
1. Answer Luba's why/loophole question directly.
2. Classify the previous behavior or claim as verified, overclaim, false,
   misread, or governance gap.
3. Identify the exact missing, weak, stale, or contradictory rule that allowed
   the failure.
4. Repair the governing plan, guide, skill, agent file, or start prompt first.
5. Verify the repair with direct readback, marker search, diff check, or another
   evidence-bound check.
6. Only after the repair is verified, resume the nearest already-authorized
   product task.

Do not substitute apology, status, a plan-quality note, or "I will continue" for
this repair. If no file repair is needed, state the exact evidence proving that
before continuing.

## Luba Global Plan-Quality / Skill-Stack Rule

This file inherits the global project rule: when Luba asks which plan is better,
judge by Luba's criteria: human clarity, readable architecture, architectural
reliability, evidence honesty, requirement fidelity, execution-control quality,
and low overclaim risk. Newer status tables, file counts, ledgers, count
freshness, or claimed pass counts are delta evidence only; use valid deltas to
patch the stronger plan instead of treating bookkeeping freshness as plan
superiority.

No executor session may speak as the active product executor until SK-INTENT,
SK-PLAN, SK-REVIEW, and SK-ARCH when applicable are loaded for the current task.
If the stack is not loaded, say "not loaded yet" and load it before plan
comparison, plan choice, status, executor work order, or implementation.

## The Non-Negotiable Rule

> If you are generating, writing, or reviewing code for XIIGen, EVERY file must pass ALL 9 DNA checks. A single violation = reject the file.

---

## coding rule 1 (no typed model classes): ParseDocument (No Typed Models)

**Rule:** ALL business data uses `Record<string, unknown>`. Never create typed models like `class Product`, `interface Order`, etc.

**Why:** Schema lives in config documents, not in code. Adding a new field to an entity should never require a code change.

```typescript
// ❌ VIOLATION
class Product {
  name: string;
  price: number;
}

// ✅ CORRECT
const product: Record<string, unknown> = {
  name: 'Widget',
  price: 29.99,
  // admin added this field later — no code change needed
  discount_eligible: true,
};
```

**Note:** Internal engine types (FactoryRegistryEntry, EngineContract, etc.) ARE typed — they are MACHINE code, not FREEDOM data.

---

## coding rule 2 (no hardcoded selectors): BuildSearchFilter (Auto-Skip Empty Fields)

**Rule:** All searches use dynamic filter builder. Empty/null/undefined fields are automatically excluded from the query.

```typescript
// ❌ VIOLATION — hardcoded filter
const query = { must: [{ term: { status: 'active' } }] };

// ✅ CORRECT — dynamic filter, empty fields skipped
const filters = {
  status: 'active',
  category: undefined,  // automatically skipped
  tenantId: scope.tenantId,
};
const result = await db.searchDocuments('products', filters);
```

---

## coding rule 3 (DataProcessResult pattern): DataProcessResult<T> (Never Throw for Business Logic)

**Rule:** Every service method returns `DataProcessResult<T>`. Exceptions are for infrastructure failures only, never for business logic.

```typescript
// ❌ VIOLATION
if (!found) throw new NotFoundException('Not found');

// ✅ CORRECT
if (!found) return DataProcessResult.failure('NOT_FOUND', 'Document not found');

// Success case:
return DataProcessResult.success(document);
```

**API:**
- `DataProcessResult.success(data)` — successful result with data
- `DataProcessResult.failure(errorCode, message)` — business failure
- `.isSuccess` — boolean check
- `.data` — the payload (when success)
- `.errorCode` — error code (when failure)
- `.message` — human-readable message

---

## coding rule 4 (extends MicroserviceBase): MicroserviceBase (19 Components)

**Rule:** ALL services extend MicroserviceBase. The base provides 19 architectural component slots.

```typescript
// ❌ VIOLATION — standalone service
@Injectable()
class MyService {
  constructor(private db: IDatabaseService) {}
}

// ✅ CORRECT — extends MicroserviceBase
@Injectable()
class MyService extends MicroserviceBase {
  // Inherits: db, queue, cache, auth, health, config, permissions,
  // logging, metrics, tracing, events, notifications, files,
  // scheduler, rateLimiter, circuitBreaker, retry, scope, objectProcessor
}
```

---

## coding rule 5 (tenantId from context): Scope Isolation (Tenant on Every Query)

**Rule:** Every database query, queue message, and cache key is scoped to the current tenant. In v4, this is automatic via AsyncLocalStorage — fabric providers read TenantContext internally.

```typescript
// In v4, tenant scoping is AUTOMATIC. The provider does it for you.
// You do NOT pass tenantId — it's read from AsyncLocalStorage.
const result = await db.searchDocuments('products', { status: 'active' });
// ↑ Provider automatically adds tenant filter

// ❌ VIOLATION — bypassing tenant scope
const result = await rawElasticsearch.search({ index: 'products', ... });
```

---

## coding rule 6 (DynamicController): DynamicController (No Entity-Specific Controllers)

**Rule:** One controller for all CRUD. Never create ProductsController, OrdersController, etc.

```typescript
// ❌ VIOLATION
@Controller('products')
class ProductsController { ... }

// ✅ CORRECT — DynamicController handles all entity types
// Routes: POST /api/dynamic/:indexName, GET /api/dynamic/:indexName/search, etc.
```

---

## coding rule 7 (setIfAbsent idempotency): Idempotency Guard

**Rule:** All queue consumers must deduplicate messages using idempotency keys.

```typescript
// When enqueuing — provide deduplication ID
await queue.enqueue('order.created', orderData, `order-${orderId}-${Date.now()}`);

// When consuming — check if already processed before executing
```

---

## coding rule 8 (store before enqueue): Outbox Pattern

**Rule:** `storeDocument()` MUST happen BEFORE `enqueue()`. This ensures the database record exists before any downstream event processing begins.

```typescript
// ❌ VIOLATION — enqueue before store
await queue.enqueue('order.created', data);
await db.storeDocument('orders', data);

// ✅ CORRECT — store first, then enqueue
const stored = await db.storeDocument('orders', data);
if (stored.isSuccess) {
  await queue.enqueue('order.created', data);
}
```

---

## coding rule 9 (CloudEvents wrapper): CloudEvents Envelope

**Rule:** All inter-service events must use CloudEvents envelope format.

```typescript
import { createCloudEvent } from '../kernel/cloud-events';

const event = createCloudEvent({
  type: 'order.created',
  source: '/services/order-processor',
  data: orderData,
});
await queue.enqueue('order.created', event);
```

---

## Quick Audit Command

Search the codebase for violations:

```bash
# DNA-1: Typed models (look for class declarations that aren't engine internals)
grep -rn "class [A-Z].*{" --include="*.ts" | grep -v "spec\|test\|Module\|Controller\|Guard\|Middleware\|Interceptor\|Provider\|Factory\|Registry\|Engine\|Station\|Pipeline\|Validator\|Ladder\|Store\|Scorer"

# DNA-3: Thrown exceptions in business logic
grep -rn "throw new" --include="*.ts" | grep -v "spec\|test"

# DNA-6: Entity-specific controllers
grep -rn "@Controller(" --include="*.ts" | grep -v "Dynamic\|Health\|Engine\|Tenant\|Docs\|Learning\|spec\|test"
```
